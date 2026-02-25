using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConejoRag.Core.Models;
using ConejoRag.Core.Services;

namespace ConejoRag.ViewModels;

// ViewModel de la pantalla de ajustes
public partial class SettingsViewModel : ObservableObject
{
    private readonly IAnythingLlmService _service;
    private readonly AppSettings _settings;

    // Claves usadas en Preferences (configuración no sensible)
    private const string PrefUrl          = "anythingllm_url";
    private const string PrefSystemPrompt = "anythingllm_systemprompt";
    private const string PrefApiKeyFallback = "anythingllm_apikey_fallback";

    // ── Campos del formulario ───────────────────────────────────────────────

    [ObservableProperty]
    private string anythingLlmUrl = "http://localhost:3001";

    // IsPassword=True en la View — no se muestra en claro
    [ObservableProperty]
    private string apiKey = "";

    // System prompt que se aplica al workspace activo en AnythingLLM
    [ObservableProperty]
    private string systemPrompt = "Eres un asistente útil.";

    // Lista de workspaces disponibles para el Picker
    [ObservableProperty]
    private List<Workspace> availableWorkspaces = new();

    // Workspace activo seleccionado por el usuario
    [ObservableProperty]
    private Workspace? activeWorkspace;

    // ── Estado de la UI ─────────────────────────────────────────────────────

    [ObservableProperty]
    private bool isLoading;

    // Indica que el test de conexión está en curso (deshabilita botones)
    [ObservableProperty]
    private bool isTesting;

    // Texto de estado del último test de conexión
    [ObservableProperty]
    private string connectionStatus = "";

    // True si la conexión se verificó correctamente
    [ObservableProperty]
    private bool connectionOk;

    // True mientras hay cualquier operación en curso
    public bool IsBusy            => IsLoading || IsTesting;

    // Muestra el label de estado solo cuando hay texto
    public bool HasConnectionStatus => !string.IsNullOrEmpty(ConnectionStatus);

    public SettingsViewModel(IAnythingLlmService service, AppSettings settings)
    {
        _service  = service;
        _settings = settings;
    }

    // Propagaciones necesarias para propiedades calculadas
    partial void OnIsLoadingChanged(bool value)       => OnPropertyChanged(nameof(IsBusy));
    partial void OnIsTestingChanged(bool value)       => OnPropertyChanged(nameof(IsBusy));
    partial void OnConnectionStatusChanged(string value) => OnPropertyChanged(nameof(HasConnectionStatus));

    // ── Cargar ajustes ──────────────────────────────────────────────────────

    // Llamado en OnAppearing de SettingsPage
    [RelayCommand]
    private async Task LoadSettingsAsync()
    {
        IsLoading = true;
        try
        {
            // Configuración no sensible → Preferences
            AnythingLlmUrl = Preferences.Get(PrefUrl, "http://localhost:3001");
            SystemPrompt   = Preferences.Get(PrefSystemPrompt, "Eres un asistente útil.");

            ApiKey = await ReadApiKeyAsync();

            // Sincronizar AppSettings con los valores persistidos para que los servicios
            // tengan la configuración correcta aunque el usuario no haya pulsado Guardar
            _settings.AnythingLlmUrl    = AnythingLlmUrl;
            _settings.AnythingLlmApiKey = ApiKey;
            _settings.SystemPrompt      = SystemPrompt;

            // Cargar workspaces para el Picker del workspace activo
            AvailableWorkspaces = await _service.GetWorkspacesAsync();

            // Pre-seleccionar el workspace activo si hay uno guardado
            ActiveWorkspace = AvailableWorkspaces
                .FirstOrDefault(w => w.Slug == _settings.ActiveWorkspaceSlug);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Settings] LoadSettings: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Guardar ajustes ─────────────────────────────────────────────────────

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        // Validación básica de la URL
        if (!Uri.TryCreate(AnythingLlmUrl, UriKind.Absolute, out _))
        {
            await Shell.Current.DisplayAlert("URL inválida",
                "La URL debe tener formato http://... o https://...", "OK");
            return;
        }

        IsLoading = true;
        try
        {
            // ① Guardar URL y system prompt en Preferences
            Preferences.Set(PrefUrl,          AnythingLlmUrl);
            Preferences.Set(PrefSystemPrompt, SystemPrompt);

            // ② Actualizar el singleton AppSettings para que todos los servicios
            //    vean los nuevos valores de inmediato (sin reiniciar la app)
            _settings.AnythingLlmUrl    = AnythingLlmUrl;
            _settings.AnythingLlmApiKey = ApiKey;
            _settings.SystemPrompt      = SystemPrompt;

            // ③ Persistir API key. Si SecureStorage falla en iOS Simulator
            // (MissingEntitlement), guardar en Preferences como fallback.
            await WriteApiKeyAsync(ApiKey);

            if (ActiveWorkspace != null)
                _settings.ActiveWorkspaceSlug = ActiveWorkspace.Slug;

            // ④ Propagar el system prompt al workspace activo en AnythingLLM
            if (!string.IsNullOrEmpty(_settings.ActiveWorkspaceSlug))
            {
                await _service.UpdateWorkspaceAsync(
                    _settings.ActiveWorkspaceSlug,
                    systemPrompt: SystemPrompt);
            }

            await Shell.Current.DisplayAlert("Guardado", "Ajustes guardados correctamente.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"No se pudo guardar:\n{ex.Message}", "OK");
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Test de conexión ────────────────────────────────────────────────────

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        IsTesting        = true;
        ConnectionStatus = "Probando conexión…";
        ConnectionOk     = false;

        // Guardar valores actuales de AppSettings para restaurarlos después si el
        // usuario decide no guardar los cambios del formulario
        var urlOriginal    = _settings.AnythingLlmUrl;
        var apiKeyOriginal = _settings.AnythingLlmApiKey;

        try
        {
            // Aplicar temporalmente los valores del formulario para el test
            _settings.AnythingLlmUrl    = AnythingLlmUrl;
            _settings.AnythingLlmApiKey = ApiKey;

            bool ok = await _service.TestConnectionAsync();

            ConnectionOk     = ok;
            ConnectionStatus = ok
                ? "✅ Conectado — AnythingLLM responde correctamente"
                : "❌ Sin conexión — verifica la URL y la API key";
        }
        catch (Exception ex)
        {
            ConnectionOk     = false;
            ConnectionStatus = $"❌ Error: {ex.Message}";
        }
        finally
        {
            // Restaurar valores originales (el test no guarda permanentemente)
            _settings.AnythingLlmUrl    = urlOriginal;
            _settings.AnythingLlmApiKey = apiKeyOriginal;

            IsTesting = false;
        }
    }

    private static async Task<string> ReadApiKeyAsync()
    {
        try
        {
            var key = await SecureStorage.GetAsync("anythingllm_apikey");
            if (!string.IsNullOrEmpty(key))
                return key;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Settings] SecureStorage.GetAsync: {ex.Message}");
        }

        var fallback = Preferences.Get(PrefApiKeyFallback, "");
        return string.IsNullOrEmpty(fallback) ? AppSettings.DefaultApiKey : fallback;
    }

    private static async Task WriteApiKeyAsync(string apiKey)
    {
        try
        {
            await SecureStorage.SetAsync("anythingllm_apikey", apiKey);
            Preferences.Remove(PrefApiKeyFallback);
            return;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Settings] SecureStorage.SetAsync: {ex.Message}");
        }

        Preferences.Set(PrefApiKeyFallback, apiKey);
    }
}
