using ConejoRag.Core.Models;
using ConejoRag.Core.Services;
using ConejoRag.ViewModels;
using ConejoRag.Views;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;

namespace ConejoRag;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Activar soporte Blazor Hybrid
        builder.Services.AddMauiBlazorWebView();

        // MudBlazor: snackbar, dialogs, popups
        builder.Services.AddMudServices();

        // ── Configuración de la aplicación ─────────────────────────────────
        // AppSettings como singleton: una única instancia compartida por toda la app
        builder.Services.AddSingleton<AppSettings>();

        // ── Servicio AnythingLLM con HttpClient tipado ──────────────────────
        // La URL base se configura desde AppSettings en el momento de creación.
        // La API key se añade por request en AnythingLlmService.BuildRequest()
        // para reflejar cambios sin recrear el HttpClient.
        builder.Services.AddHttpClient<IAnythingLlmService, AnythingLlmService>((sp, client) =>
        {
            // NOTE:
            // - The BaseAddress is only a fallback.
            // - AnythingLlmService builds absolute RequestUri per request using the *current* AppSettings,
            //   so changing the URL in Settings takes effect without needing to recreate HttpClient.
            var settings = sp.GetRequiredService<AppSettings>();

            if (Uri.TryCreate(settings.AnythingLlmUrl, UriKind.Absolute, out var baseUri))
                client.BaseAddress = baseUri;
            else
                client.BaseAddress = new Uri("http://localhost:3001");

            client.Timeout = TimeSpan.FromSeconds(60);
        });

        // ── ViewModels (transitorio: nueva instancia por página) ────────────
        builder.Services.AddTransient<WorkspacesViewModel>();
        builder.Services.AddTransient<DocumentsViewModel>();
        builder.Services.AddTransient<ChatViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        // ── Vistas / páginas (transitorio) ─────────────────────────────────
        builder.Services.AddTransient<WorkspacesPage>();
        builder.Services.AddTransient<DocumentsPage>();
        builder.Services.AddTransient<ChatPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<MainPage>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
