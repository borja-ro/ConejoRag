using ConejoRag.Core.Models;

namespace ConejoRag.Core.Services;

// Contrato del servicio que habla con la API de AnythingLLM
public interface IAnythingLlmService
{
    // ── Conectividad ──────────────────────────────────────────────────────

    // Comprueba la conexión. Si se pasan url/apiKey se usan esos valores
    // (para probar el formulario de Ajustes sin tocar la configuración global).
    Task<bool> TestConnectionAsync(string? url = null, string? apiKey = null, CancellationToken ct = default);

    // ── Workspaces ────────────────────────────────────────────────────────

    Task<List<Workspace>> GetWorkspacesAsync(CancellationToken ct = default);

    // Devuelve el workspace y sus documentos en una sola petición
    Task<(Workspace? Workspace, List<RagDocument> Documents)> GetWorkspaceWithDocumentsAsync(
        string slug, CancellationToken ct = default);

    Task<Workspace?> CreateWorkspaceAsync(string name, CancellationToken ct = default);

    Task<bool> DeleteWorkspaceAsync(string slug, CancellationToken ct = default);

    Task<bool> UpdateWorkspaceAsync(string slug, string? newName = null, string? systemPrompt = null,
        CancellationToken ct = default);

    // ── Documentos ────────────────────────────────────────────────────────

    // Lanza HttpRequestException con el motivo del servidor si falla
    Task<RagDocument?> UploadDocumentAsync(string filePath, CancellationToken ct = default);

    Task<List<RagDocument>> GetDocumentsInWorkspaceAsync(string slug, CancellationToken ct = default);

    Task<bool> AddDocumentToWorkspaceAsync(string slug, string docLocation, CancellationToken ct = default);

    Task<bool> RemoveDocumentFromWorkspaceAsync(string slug, string docLocation, CancellationToken ct = default);

    Task<bool> RemoveDocumentsFromWorkspaceAsync(string slug, List<string> docLocations, CancellationToken ct = default);

    // Re-indexa los documentos: los quita y los vuelve a añadir en la misma
    // petición para no duplicar vectores en la base de datos.
    Task<bool> UpdateEmbeddingsAsync(string slug, List<string> docLocations, CancellationToken ct = default);

    // ── Chat ──────────────────────────────────────────────────────────────

    Task<(string Response, List<ChunkResult> Sources)> ChatAsync(
        string slug,
        string message,
        ChatMode mode,
        string? sessionId = null,
        string? imageBase64 = null,
        string? imageMimeType = null,
        CancellationToken ct = default);
}
