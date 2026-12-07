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
        // AnythingLlmService construye la URL absoluta y la cabecera de auth en
        // cada petición a partir de AppSettings, así los cambios en Ajustes se
        // aplican sin recrear el HttpClient.
        // Sin timeout global: el servicio aplica uno por petición (30 s normal,
        // 5 min para chat/subida/embeddings, que con un LLM local tardan más).
        builder.Services.AddHttpClient<IAnythingLlmService, AnythingLlmService>(client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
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
