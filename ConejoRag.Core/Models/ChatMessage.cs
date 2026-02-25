namespace ConejoRag.Core.Models;

// Mensaje individual de la conversación (usuario o asistente)
public class ChatMessage
{
    // Identificador único del mensaje
    public string Id { get; set; } = Guid.NewGuid().ToString();

    // Rol del emisor: "user" o "assistant"
    public string Role { get; set; } = "user";

    // Contenido textual del mensaje
    public string Content { get; set; } = "";

    // Momento en que se creó el mensaje
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Chunks del RAG devueltos por AnythingLLM con este mensaje
    public List<ChunkResult> Sources { get; set; } = new();

    // Indica si el mensaje tiene fuentes RAG asociadas para mostrar
    public bool HasSources => Sources.Any();

    // Imagen adjunta en base64 (para el modo visión con Qwen3-VL)
    public string? AttachedImageBase64 { get; set; }

    // Propiedades calculadas para el data-binding en ChatPage
    public bool IsUserMessage      => Role == "user";
    public bool IsAssistantMessage => Role == "assistant";
}
