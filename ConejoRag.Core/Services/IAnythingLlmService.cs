using ConejoRag.Core.Models;

namespace ConejoRag.Core.Services;

// Contrato del servicio que abstrae la comunicación con la API de AnythingLLM
public interface IAnythingLlmService
{
    // ── Conectividad ───────────────────────────────────────────────────────

    // GET /api/v1/auth → verifica que la URL y API key son correctos
    Task<bool> TestConnectionAsync();

    // ── Workspaces ─────────────────────────────────────────────────────────

    // Obtiene la lista de todos los workspaces disponibles
    Task<List<Workspace>> GetWorkspacesAsync();

    // Crea un nuevo workspace con el nombre indicado
    Task<Workspace?> CreateWorkspaceAsync(string name);

    // Elimina el workspace identificado por slug
    Task<bool> DeleteWorkspaceAsync(string slug);

    // Actualiza nombre y/o system prompt del workspace
    Task<bool> UpdateWorkspaceAsync(string slug, string? newName = null, string? systemPrompt = null);

    // ── Documentos ─────────────────────────────────────────────────────────

    // Sube un archivo al almacenamiento de AnythingLLM (sin añadir al workspace todavía)
    Task<RagDocument?> UploadDocumentAsync(string filePath);

    // Lista los documentos actualmente en el workspace
    Task<List<RagDocument>> GetDocumentsInWorkspaceAsync(string slug);

    // Añade un documento al workspace por su location ("custom-documents/...")
    Task<bool> AddDocumentToWorkspaceAsync(string slug, string docLocation);

    // Elimina un documento del workspace (no lo borra del almacenamiento)
    Task<bool> RemoveDocumentFromWorkspaceAsync(string slug, string docLocation);

    // Elimina varios documentos del workspace (no los borra del almacenamiento)
    Task<bool> RemoveDocumentsFromWorkspaceAsync(string slug, List<string> docLocations);

    // Actualiza los embeddings del workspace para la lista de documentos indicada
    Task<bool> UpdateEmbeddingsAsync(string slug, List<string> docLocations);

    // ── Chat ───────────────────────────────────────────────────────────────

    // Envía un mensaje al workspace y devuelve la respuesta + chunks del RAG
    // sessionId solo en modo Chat (nulo en modo Query)
    // imageBase64/imageMimeType para el modo visión (modelo multimodal)
    Task<(string Response, List<ChunkResult> Sources)> ChatAsync(
        string slug,
        string message,
        ChatMode mode,
        string? sessionId = null,
        string? imageBase64 = null,
        string? imageMimeType = null);
}
