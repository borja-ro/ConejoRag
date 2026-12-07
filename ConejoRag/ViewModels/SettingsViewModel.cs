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

    // ── Campos del formulario ───────────────────────────────────────────────

    [ObservableProperty]
    private string anythingLlmUrl = AppSettings.DefaultUrl;

    // IsPassword=True en la View — no se muestra en claro
    [ObservableProperty]
    private string apiKey = "";

    // System prompt que se aplica al workspace activo en AnythingLLM
    [ObservableProperty]
    private string systemPrompt = AppSettings.DefaultSystemPrompt;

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
            AnythingLlmUrl = Preferences.Get(SettingsKeys.Url, AppSettings.DefaultUrl);
            SystemPrompt   = Preferences.Get(SettingsKeys.SystemPrompt, AppSettings.DefaultSystemPrompt);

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
            await Shell.Current.DisplayAlertAsync("URL inválida",
                "La URL debe tener formato http://... o https://...", "OK");
            return;
        }

        IsLoading = true;
        try
        {
            // ① Guardar URL y system prompt en Preferences
            var promptChanged = SystemPrompt != _settings.SystemPrompt;
            Preferences.Set(SettingsKeys.Url,          AnythingLlmUrl);
            Preferences.Set(SettingsKeys.SystemPrompt, SystemPrompt);

            // ② Actualizar el singleton AppSettings para que todos los servicios
            //    vean los nuevos valores de inmediato (sin reiniciar la app)
            _settings.AnythingLlmUrl    = AnythingLlmUrl;
            _settings.AnythingLlmApiKey = ApiKey;
            _settings.SystemPrompt      = SystemPrompt;

            // ③ Persistir API key. Si SecureStorage falla en iOS Simulator
            // (MissingEntitlement), guardar en Preferences como fallback.
            await WriteApiKeyAsync(ApiKey);

            var workspaceChanged = false;
            if (ActiveWorkspace != null && ActiveWorkspace.Slug != _settings.ActiveWorkspaceSlug)
            {
                _settings.ActiveWorkspaceSlug = ActiveWorkspace.Slug;
                Preferences.Set(SettingsKeys.ActiveWorkspace, ActiveWorkspace.Slug);
                workspaceChanged = true;
            }

            // ④ Propagar el system prompt al workspace activo en AnythingLLM,
            //    solo si cambió el prompt o el workspace (evita escrituras inútiles)
            var promptOk = true;
            if ((promptChanged || workspaceChanged) && !string.IsNullOrEmpty(_settings.ActiveWorkspaceSlug))
            {
                promptOk = await _service.UpdateWorkspaceAsync(
                    _settings.ActiveWorkspaceSlug,
                    systemPrompt: SystemPrompt);
            }

            await Shell.Current.DisplayAlertAsync("Guardado",
                promptOk
                    ? "Ajustes guardados correctamente."
                    : "Ajustes guardados, pero no se pudo aplicar el system prompt al workspace en AnythingLLM.",
                "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"No se pudo guardar:\n{ex.Message}", "OK");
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

        try
        {
            // Probar los valores del formulario sin modificar AppSettings:
            // así otras peticiones en curso siguen usando la configuración guardada
            bool ok = await _service.TestConnectionAsync(AnythingLlmUrl, ApiKey);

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
            IsTesting = false;
        }
    }

    private static async Task<string> ReadApiKeyAsync()
    {
        try
        {
            var key = await SecureStorage.GetAsync(SettingsKeys.ApiKey);
            if (!string.IsNullOrEmpty(key))
                return key;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Settings] SecureStorage.GetAsync: {ex.Message}");
        }

        return Preferences.Get(SettingsKeys.ApiKeyFallback, "");
    }

    private static async Task WriteApiKeyAsync(string apiKey)
    {
        try
        {
            await SecureStorage.SetAsync(SettingsKeys.ApiKey, apiKey);
            Preferences.Remove(SettingsKeys.ApiKeyFallback);
            return;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Settings] SecureStorage.SetAsync: {ex.Message}");
        }

        Preferences.Set(SettingsKeys.ApiKeyFallback, apiKey);
    }
}
