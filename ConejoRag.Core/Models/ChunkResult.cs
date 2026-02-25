namespace ConejoRag.Core.Models;

// Fragmento recuperado del RAG — representa un chunk del índice vectorial
public class ChunkResult
{
    // Título del documento del que proviene este chunk
    public string DocumentTitle { get; set; } = "";

    // Ruta o URL del documento en AnythingLLM
    public string DocumentLocation { get; set; } = "";

    // Texto literal del fragmento recuperado
    public string ChunkText { get; set; } = "";

    // Puntuación de relevancia semántica (0.0 – 1.0)
    public double Score { get; set; }

    // Número de página (solo para PDFs, si el título contiene "page-X")
    public int? PageNumber { get; set; }

    // Marca de tiempo en vídeo (para transcripciones con timestamps)
    public string? VideoTimestamp { get; set; }
}
