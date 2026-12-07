namespace ConejoRag.Core.Models;

// Configuración de la aplicación — se guarda/carga en ajustes
public class AppSettings
{
    public const string DefaultUrl          = "http://localhost:3001";
    public const string DefaultSystemPrompt = "Eres un asistente útil.";

    // URL base de la API de AnythingLLM (configurable por el usuario)
    public string AnythingLlmUrl { get; set; } = DefaultUrl;

    // API Key de AnythingLLM (se persiste con SecureStorage).
    // Nunca se incluye una clave por defecto en el código: cada usuario
    // genera la suya en AnythingLLM → Settings → Developer API.
    public string AnythingLlmApiKey { get; set; } = "";

    // Slug del workspace activo seleccionado por el usuario (se persiste en Preferences)
    public string ActiveWorkspaceSlug { get; set; } = "";

    // System prompt aplicado al workspace activo
    public string SystemPrompt { get; set; } = DefaultSystemPrompt;
}

// Claves de almacenamiento persistente (Preferences / SecureStorage)
public static class SettingsKeys
{
    public const string Url             = "anythingllm_url";
    public const string SystemPrompt    = "anythingllm_systemprompt";
    public const string ActiveWorkspace = "anythingllm_active_workspace";
    public const string ApiKey          = "anythingllm_apikey";
    public const string ApiKeyFallback  = "anythingllm_apikey_fallback";
}

// Modos disponibles de chat con AnythingLLM
public enum ChatMode
{
    Chat,   // Mantiene historial de conversación
    Query   // Sin contexto previo, búsqueda directa en RAG
}
