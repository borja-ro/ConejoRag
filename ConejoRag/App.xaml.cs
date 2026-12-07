using ConejoRag.Converters;
using ConejoRag.Core.Models;

namespace ConejoRag;

public partial class App : Application
{
    private readonly AppSettings _settings;

    public App(AppSettings settings)
    {
        _settings = settings;
        Resources = new ResourceDictionary
        {
            { "InverseBool", new InverseBoolConverter() }
        };

        // Cargar ajustes no sensibles de Preferences de forma síncrona
        _settings.AnythingLlmUrl      = Preferences.Get(SettingsKeys.Url, AppSettings.DefaultUrl);
        _settings.SystemPrompt        = Preferences.Get(SettingsKeys.SystemPrompt, AppSettings.DefaultSystemPrompt);
        _settings.ActiveWorkspaceSlug = Preferences.Get(SettingsKeys.ActiveWorkspace, "");
    }

    // .NET 9+: la página raíz se asigna a la ventana (Application.MainPage está obsoleto).
    // Se muestra la pantalla de carga mientras se termina de cargar SecureStorage.
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new StartupPage());
        _ = InitializeAsync(window);
        return window;
    }

    private async Task InitializeAsync(Window window)
    {
        try
        {
            // Entrar en cuanto la API key esté cargada, sin esperas artificiales.
            // Si SecureStorage se cuelga, no bloquear más de 8 s.
            var loadTask = LoadSecureSettingsAsync();
            await Task.WhenAny(loadTask, Task.Delay(TimeSpan.FromSeconds(8)));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[App] InitializeAsync: {ex.Message}");
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => window.Page = new AppShell());
        }
    }

    // Carga la API key de SecureStorage antes de entrar en la Shell principal
    private async Task LoadSecureSettingsAsync()
    {
        try
        {
            var apiKey = await SecureStorage.GetAsync(SettingsKeys.ApiKey);
            if (!string.IsNullOrEmpty(apiKey))
            {
                _settings.AnythingLlmApiKey = apiKey;
                return;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[App] Startup SecureStorage: {ex.Message}");
        }

        // iOS Simulator puede fallar con MissingEntitlement en SecureStorage:
        // usar fallback en Preferences. Sin clave, el usuario la configura en Ajustes.
        _settings.AnythingLlmApiKey = Preferences.Get(SettingsKeys.ApiKeyFallback, "");
    }
}
