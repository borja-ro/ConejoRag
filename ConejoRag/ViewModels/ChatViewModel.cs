using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConejoRag.Core.Models;
using ConejoRag.Core.Services;
using ConejoRag.Views;

namespace ConejoRag.ViewModels;

// ViewModel de la pantalla de chat
public partial class ChatViewModel : ObservableObject
{
    // Tamaño máximo de imagen adjunta. En base64 ocupa ~33 % más en la petición.
    private const long MaxImageBytes = 5 * 1024 * 1024;

    private readonly IAnythingLlmService _service;
    private readonly AppSettings _settings;

    // ── Estado de la conversación ───────────────────────────────────────────

    // Historial de mensajes de la sesión actual
    [ObservableProperty]
    private ObservableCollection<ChatMessage> messages = new();

    // Texto que el usuario está escribiendo
    [ObservableProperty]
    private string currentInput = "";

    // Modo activo: Chat (con historial) o Query (sin contexto)
    [ObservableProperty]
    private ChatMode mode = ChatMode.Chat;

    // Esperando respuesta del LLM
    [ObservableProperty]
    private bool isLoading;

    // Mensaje seleccionado para ver sus chunks (usado por ChunksPage)
    [ObservableProperty]
    private ChatMessage? selectedMessage;

    // UUID de sesión: se mantiene hasta que el usuario limpia el chat
    [ObservableProperty]
    private string sessionId = Guid.NewGuid().ToString();

    // ── Adjunto de imagen ───────────────────────────────────────────────────

    [ObservableProperty]
    private string? pendingImageBase64;

    [ObservableProperty]
    private string? pendingImageMimeType;

    [ObservableProperty]
    private string? pendingImageName;

    // ── Propiedades calculadas ──────────────────────────────────────────────

    // Hay imagen adjunta pendiente de enviar
    public bool HasPendingImage => PendingImageBase64 != null;

    // Para el toggle visual del modo en la barra de cabecera
    public bool IsChatMode  => Mode == ChatMode.Chat;
    public bool IsQueryMode => Mode == ChatMode.Query;

    // Slug del workspace activo (mostrado en el header)
    public string WorkspaceSlug => string.IsNullOrEmpty(_settings.ActiveWorkspaceSlug)
        ? "Sin workspace" : _settings.ActiveWorkspaceSlug;

    public ChatViewModel(IAnythingLlmService service, AppSettings settings)
    {
        _service  = service;
        _settings = settings;
    }

    // Llamado desde ChatPage.OnAppearing: el workspace activo puede haber
    // cambiado en otra pestaña mientras esta página seguía viva
    public void RefreshWorkspace() => OnPropertyChanged(nameof(WorkspaceSlug));

    // Propagaciones de cambio para propiedades calculadas
    partial void OnPendingImageBase64Changed(string? value) => OnPropertyChanged(nameof(HasPendingImage));
    partial void OnModeChanged(ChatMode value)
    {
        OnPropertyChanged(nameof(IsChatMode));
        OnPropertyChanged(nameof(IsQueryMode));
    }

    // ── Enviar mensaje ──────────────────────────────────────────────────────

    // IncludeCancelCommand genera SendMessageCancelCommand (botón «Cancelar»)
    [RelayCommand(IncludeCancelCommand = true)]
    private async Task SendMessageAsync(CancellationToken ct)
    {
        var input = CurrentInput.Trim();
        if (string.IsNullOrEmpty(input) && PendingImageBase64 == null) return;

        var slug = _settings.ActiveWorkspaceSlug;
        if (string.IsNullOrEmpty(slug))
        {
            await Shell.Current.DisplayAlertAsync(
                "Sin workspace", "Selecciona un workspace en la pestaña Workspaces.", "OK");
            return;
        }

        // Capturar adjunto antes de limpiar para incluirlo en la llamada
        var imageBase64    = PendingImageBase64;
        var imageMimeType  = PendingImageMimeType;
        var displayContent = string.IsNullOrEmpty(input) ? "[Imagen adjunta]" : input;

        // Añadir mensaje del usuario al historial visual.
        // No se guarda el base64 de la imagen en el historial: solo se envía una vez
        // y mantenerlo en memoria por cada mensaje hace crecer el consumo sin uso.
        Messages.Add(new ChatMessage
        {
            Role    = "user",
            Content = imageBase64 != null && !string.IsNullOrEmpty(input)
                ? $"{displayContent}\n[Imagen adjunta]"
                : displayContent
        });

        // Limpiar campo de texto e imagen adjunta
        CurrentInput = "";
        RemoveAttachment();

        IsLoading = true;
        try
        {
            var (response, sources) = await _service.ChatAsync(
                slug,
                input,
                Mode,
                sessionId:     Mode == ChatMode.Chat ? SessionId : null,
                imageBase64:   imageBase64,
                imageMimeType: imageMimeType,
                ct:            ct);

            Messages.Add(new ChatMessage
            {
                Role    = "assistant",
                Content = response,
                Sources = sources
            });
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            Messages.Add(new ChatMessage
            {
                Role    = "assistant",
                Content = "⏹ Respuesta cancelada."
            });
        }
        catch (Exception ex)
        {
            // Mostrar el error como burbuja del asistente — UX más fluida que un alert
            Messages.Add(new ChatMessage
            {
                Role    = "assistant",
                Content = $"⚠️ {ex.Message}"
            });
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Limpiar chat ────────────────────────────────────────────────────────

    [RelayCommand]
    private void ClearChat()
    {
        Messages.Clear();
        // Nuevo sessionId para iniciar una conversación fresca
        SessionId = Guid.NewGuid().ToString();
    }

    // ── Adjuntar imagen ─────────────────────────────────────────────────────

    [RelayCommand]
    private async Task AttachImageAsync()
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                FileTypes    = FilePickerFileType.Images,
                PickerTitle  = "Selecciona una imagen"
            });

            if (result == null) return;

            using var stream = await result.OpenReadAsync();
            if (stream.CanSeek && stream.Length > MaxImageBytes)
            {
                await Shell.Current.DisplayAlertAsync("Imagen demasiado grande",
                    $"El máximo es {MaxImageBytes / (1024 * 1024)} MB.", "OK");
                return;
            }

            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            if (ms.Length > MaxImageBytes)
            {
                await Shell.Current.DisplayAlertAsync("Imagen demasiado grande",
                    $"El máximo es {MaxImageBytes / (1024 * 1024)} MB.", "OK");
                return;
            }

            PendingImageBase64    = Convert.ToBase64String(ms.ToArray());
            PendingImageMimeType  = result.ContentType ?? "image/jpeg";
            PendingImageName      = result.FileName;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"No se pudo adjuntar la imagen:\n{ex.Message}", "OK");
        }
    }

    // ── Quitar imagen adjunta ───────────────────────────────────────────────

    [RelayCommand]
    private void RemoveAttachment()
    {
        PendingImageBase64   = null;
        PendingImageMimeType = null;
        PendingImageName     = null;
    }

    // ── Ver chunks del RAG ──────────────────────────────────────────────────

    [RelayCommand]
    private async Task ViewChunksAsync(ChatMessage? message)
    {
        if (message == null) return;
        if (!message.HasSources) return;
        SelectedMessage = message;
        // En iOS una modal "plana" puede no mostrar ToolbarItems visibles.
        // Envolver en NavigationPage garantiza barra superior y botón Cerrar.
        var modal = new NavigationPage(new ChunksPage(message.Sources));
        await Shell.Current.Navigation.PushModalAsync(modal);
    }

    // ── Toggle / set modo ───────────────────────────────────────────────────

    // Llamado desde los botones del segmented-control del header
    // "chat" → modo Chat (con historial), "query" → modo Query (sin contexto)
    [RelayCommand]
    private void SetMode(string? modeStr)
    {
        if (string.IsNullOrWhiteSpace(modeStr)) return;

        var nuevoModo = modeStr.Equals("query", StringComparison.OrdinalIgnoreCase)
            ? ChatMode.Query : ChatMode.Chat;

        if (nuevoModo == Mode) return;  // ya está en ese modo

        Mode = nuevoModo;

        if (Mode == ChatMode.Query)
        {
            // Query no mantiene contexto → limpiar historial visual
            Messages.Clear();
        }
        else
        {
            // Al volver a Chat, iniciar sesión nueva para evitar contaminación
            SessionId = Guid.NewGuid().ToString();
        }
    }
}
