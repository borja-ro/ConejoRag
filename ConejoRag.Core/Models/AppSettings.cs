namespace ConejoRag.Core.Models;

// Configuración de la aplicación — se guarda/carga en ajustes
public class AppSettings
{
    public const string DefaultApiKey = "3QJZRQZ-P604FHQ-GCDBEDZ-XC3VJSK";

    // URL base de la API de AnythingLLM (configurable por el usuario)
    public string AnythingLlmUrl { get; set; } = "http://localhost:3001";

    // API Key de AnythingLLM (se persiste con SecureStorage)
    public string AnythingLlmApiKey { get; set; } = DefaultApiKey;

    // Slug del workspace activo seleccionado por el usuario
    public string ActiveWorkspaceSlug { get; set; } = "";

    // System prompt aplicado al workspace activo
    public string SystemPrompt { get; set; } = "Eres un asistente útil.";

    // Modo de conversación: chat (con historial) o query (sin contexto)
    public ChatMode Mode { get; set; } = ChatMode.Chat;
}

// Modos disponibles de chat con AnythingLLM
public enum ChatMode
{
    Chat,   // Mantiene historial de conversación
    Query   // Sin contexto previo, búsqueda directa en RAG
}
