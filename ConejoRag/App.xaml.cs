using ConejoRag.Converters;
using ConejoRag.Core.Models;

namespace ConejoRag;

public partial class App : Application
{
    private readonly AppSettings _settings;
    private const string PrefApiKeyFallback = "anythingllm_apikey_fallback";

    public App(AppSettings settings)
    {
        _settings = settings;
        Resources = new ResourceDictionary
        {
            { "InverseBool", new InverseBoolConverter() }
        };

        // Cargar ajustes no sensibles de Preferences de forma síncrona
        _settings.AnythingLlmUrl = Preferences.Get("anythingllm_url", "http://localhost:3001");
        _settings.SystemPrompt   = Preferences.Get("anythingllm_systemprompt", "Eres un asistente útil.");

        // Mostrar pantalla de carga mientras se termina de cargar SecureStorage
        MainPage = new StartupPage();
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            // Mostrar el splash alrededor de 2s y no bloquear indefinidamente.
            var loadTask = LoadSecureSettingsAsync();
            var minSplashTask = Task.Delay(TimeSpan.FromSeconds(2));
            var maxWaitTask = Task.Delay(TimeSpan.FromSeconds(8));

            await Task.WhenAll(
                minSplashTask,
                Task.WhenAny(loadTask, maxWaitTask));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[App] InitializeAsync: {ex.Message}");
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => MainPage = new AppShell());
        }
    }

    // Carga la API key de SecureStorage antes de entrar en la Shell principal
    private async Task LoadSecureSettingsAsync()
    {
        try
        {
            var apiKey = await SecureStorage.GetAsync("anythingllm_apikey");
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
        // usar fallback en Preferences y, si tampoco existe, la clave por defecto.
        var fallbackKey = Preferences.Get(PrefApiKeyFallback, "");
        _settings.AnythingLlmApiKey = string.IsNullOrEmpty(fallbackKey)
            ? AppSettings.DefaultApiKey
            : fallbackKey;
    }
}
