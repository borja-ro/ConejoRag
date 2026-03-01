using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ConejoRag.Core.Models;

namespace ConejoRag.Core.Services;

// Implementación del servicio de comunicación con AnythingLLM
public class AnythingLlmService : IAnythingLlmService
{
    private readonly HttpClient _httpClient;
    private readonly AppSettings _settings;

    // Opciones de deserialización: insensible a mayúsculas en nombres de propiedad
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AnythingLlmService(HttpClient httpClient, AppSettings settings)
    {
        _httpClient = httpClient;
        _settings = settings;
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    // Construye una request HTTP con URL absoluta y cabecera de autorización.
    // Se lee AnythingLlmUrl y AnythingLlmApiKey desde AppSettings en cada llamada,
    // de modo que los cambios guardados en Ajustes se aplican inmediatamente
    // sin necesidad de reiniciar la app.
    private HttpRequestMessage BuildRequest(HttpMethod method, string path)
    {
        var baseUrl = _settings.AnythingLlmUrl.TrimEnd('/');
        var req     = new HttpRequestMessage(method, $"{baseUrl}{path}");
        if (!string.IsNullOrEmpty(_settings.AnythingLlmApiKey))
            req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {_settings.AnythingLlmApiKey}");
        return req;
    }

    // Construye un POST con cuerpo JSON serializado
    private HttpRequestMessage BuildJsonPost(string path, object body)
    {
        var req = BuildRequest(HttpMethod.Post, path);
        req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return req;
    }

    // Devuelve el MIME type a partir de la extensión del fichero
    private static string GetMimeType(string filePath) =>
        Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".pdf"  => "application/pdf",
            ".txt"  => "text/plain",
            ".md"   => "text/markdown",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".doc"  => "application/msword",
            ".csv"  => "text/csv",
            ".html" => "text/html",
            _       => "application/octet-stream"
        };

    // ── Conectividad ───────────────────────────────────────────────────────────

    // GET /api/v1/auth → devuelve { "authenticated": true } si la clave es válida
    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            using var request = BuildRequest(HttpMethod.Get, "/api/v1/auth");
            using var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode) return false;

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<AuthResponse>(json, JsonOpts);
            return result?.Authenticated == true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] TestConnection: {ex.Message}");
            return false;
        }
    }

    // ── Workspaces ─────────────────────────────────────────────────────────────

    // GET /api/v1/workspaces → lista todos los workspaces
    public async Task<List<Workspace>> GetWorkspacesAsync()
    {
        using var request = BuildRequest(HttpMethod.Get, "/api/v1/workspaces");
        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<WorkspacesResponse>(json, JsonOpts);
        return result?.Workspaces?.Select(MapWorkspace).ToList() ?? new();
    }

    // POST /api/v1/workspace/new → crea un nuevo workspace
    public async Task<Workspace?> CreateWorkspaceAsync(string name)
    {
        using var request = BuildJsonPost("/api/v1/workspace/new", new { name });
        using var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"HTTP {(int)response.StatusCode}: {body}");
        }
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<WorkspaceWrapper>(json, JsonOpts);
        return result?.Workspace != null ? MapWorkspace(result.Workspace) : null;
    }

    // DELETE /api/v1/workspace/{slug} → elimina el workspace
    public async Task<bool> DeleteWorkspaceAsync(string slug)
    {
        try
        {
            using var request = BuildRequest(HttpMethod.Delete, $"/api/v1/workspace/{slug}");
            using var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] DeleteWorkspace: {ex.Message}");
            return false;
        }
    }

    // POST /api/v1/workspace/{slug}/update → cambia nombre y/o system prompt
    public async Task<bool> UpdateWorkspaceAsync(string slug, string? newName = null, string? systemPrompt = null)
    {
        try
        {
            var body = new Dictionary<string, string>();
            if (newName != null)      body["name"]          = newName;
            if (systemPrompt != null) body["openAiPrompt"]  = systemPrompt;

            using var request = BuildJsonPost($"/api/v1/workspace/{slug}/update", body);
            using var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] UpdateWorkspace: {ex.Message}");
            return false;
        }
    }

    // ── Documentos ─────────────────────────────────────────────────────────────

    // POST /api/v1/document/upload — sube el archivo al almacenamiento de AnythingLLM
    // Devuelve el documento con su `location`, que se usa en update-embeddings
    public async Task<RagDocument?> UploadDocumentAsync(string filePath)
    {
        try
        {
            using var form = new MultipartFormDataContent();
            await using var fileStream = File.OpenRead(filePath);

            var fileContent = new StreamContent(fileStream);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(GetMimeType(filePath));
            form.Add(fileContent, "file", Path.GetFileName(filePath));

            // Añadir auth header manualmente al request multipart
            using var request = BuildRequest(HttpMethod.Post, "/api/v1/document/upload");
            request.Content = form;

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<UploadResponse>(json, JsonOpts);

            var dto = result?.Documents?.FirstOrDefault();
            return dto != null ? MapUploadedDocument(dto) : null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] UploadDocument: {ex.Message}");
            return null;
        }
    }

    // GET /api/v1/workspace/{slug} → devuelve los documentos vinculados al workspace
    // AnythingLLM incluye los documentos dentro del objeto workspace
    public async Task<List<RagDocument>> GetDocumentsInWorkspaceAsync(string slug)
    {
        // Endpoint principal: en varias versiones de AnythingLLM los documentos
        // vienen en /workspace/{slug} (anidados o en forma variable).
        using var request = BuildRequest(HttpMethod.Get, $"/api/v1/workspace/{slug}");
        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var docs = ParseDocumentsFromJson(json);
        if (docs.Count > 0) return docs;

        // Fallback: algunas instalaciones exponen los documentos en endpoint dedicado.
        using var fallbackRequest = BuildRequest(HttpMethod.Get, $"/api/v1/workspace/{slug}/documents");
        using var fallbackResponse = await _httpClient.SendAsync(fallbackRequest);
        if (!fallbackResponse.IsSuccessStatusCode)
            return docs;

        var fallbackJson = await fallbackResponse.Content.ReadAsStringAsync();
        return ParseDocumentsFromJson(fallbackJson);
    }

    // POST /api/v1/workspace/{slug}/update-embeddings — añade un documento al workspace
    public async Task<bool> AddDocumentToWorkspaceAsync(string slug, string docLocation)
    {
        try
        {
            var body = new { adds = new[] { docLocation }, deletes = Array.Empty<string>() };
            using var request = BuildJsonPost($"/api/v1/workspace/{slug}/update-embeddings", body);
            using var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] AddDocument: {ex.Message}");
            return false;
        }
    }

    // POST /api/v1/workspace/{slug}/update-embeddings — elimina un documento del workspace
    public async Task<bool> RemoveDocumentFromWorkspaceAsync(string slug, string docLocation)
    {
        try
        {
            var body = new { adds = Array.Empty<string>(), deletes = new[] { docLocation } };
            using var request = BuildJsonPost($"/api/v1/workspace/{slug}/update-embeddings", body);
            using var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] RemoveDocument: {ex.Message}");
            return false;
        }
    }

    // POST /api/v1/workspace/{slug}/update-embeddings — elimina varios documentos del workspace
    public async Task<bool> RemoveDocumentsFromWorkspaceAsync(string slug, List<string> docLocations)
    {
        if (docLocations.Count == 0) return true;

        try
        {
            var body = new { adds = Array.Empty<string>(), deletes = docLocations };
            using var request = BuildJsonPost($"/api/v1/workspace/{slug}/update-embeddings", body);
            using var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] RemoveDocuments: {ex.Message}");
            return false;
        }
    }

    // POST /api/v1/workspace/{slug}/update-embeddings — re-embebe toda la lista de documentos
    public async Task<bool> UpdateEmbeddingsAsync(string slug, List<string> docLocations)
    {
        try
        {
            var body = new { adds = docLocations, deletes = Array.Empty<string>() };
            using var request = BuildJsonPost($"/api/v1/workspace/{slug}/update-embeddings", body);
            using var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] UpdateEmbeddings: {ex.Message}");
            return false;
        }
    }

    // ── Chat ───────────────────────────────────────────────────────────────────

    // POST /api/v1/workspace/{slug}/chat
    // Soporta modo chat (con historial/sessionId) y query (sin contexto)
    // Soporta adjuntos de imagen para modelos con capacidades de visión
    public async Task<(string Response, List<ChunkResult> Sources)> ChatAsync(
        string slug, string message, ChatMode mode,
        string? sessionId = null, string? imageBase64 = null, string? imageMimeType = null)
    {
        // Construir array de adjuntos (vacío si no hay imagen)
        var attachments = new List<object>();
        if (!string.IsNullOrEmpty(imageBase64) && !string.IsNullOrEmpty(imageMimeType))
        {
            attachments.Add(new
            {
                name          = "imagen",
                mime          = imageMimeType,
                contentString = $"data:{imageMimeType};base64,{imageBase64}"
            });
        }

        // Cuerpo base de la petición
        var body = new Dictionary<string, object>
        {
            ["message"]     = message,
            ["mode"]        = mode == ChatMode.Chat ? "chat" : "query",
            ["attachments"] = attachments
        };

        // sessionId solo en modo Chat para mantener el historial de conversación
        if (mode == ChatMode.Chat && !string.IsNullOrEmpty(sessionId))
            body["sessionId"] = sessionId;

        using var request = BuildJsonPost($"/api/v1/workspace/{slug}/chat", body);
        using var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Error {(int)response.StatusCode}: {errorBody}");
        }

        var json   = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ChatResponse>(json, JsonOpts);

        // AnythingLLM devuelve error en el campo "error" del JSON (no como HTTP error)
        if (!string.IsNullOrEmpty(result?.Error))
            throw new Exception(result.Error);

        // Mapear sources → ChunkResult (puede ser null o vacío si no hay fragmentos)
        var sources = (result?.Sources ?? new List<ChatSourceDto>())
            .Select(s => new ChunkResult
            {
                DocumentTitle    = s.Title    ?? "",
                DocumentLocation = s.Url      ?? "",
                ChunkText        = s.Chunk    ?? "",
                Score            = s.Score,
                PageNumber       = ExtractPageNumber(s.Title)
            }).ToList();

        return (result?.TextResponse ?? "", sources);
    }

    // Extrae el número de página del título si contiene "page-N" o "página N"
    private static int? ExtractPageNumber(string? title)
    {
        if (string.IsNullOrEmpty(title)) return null;
        var m = System.Text.RegularExpressions.Regex.Match(
            title, @"p(?:age|ágina)[_\-\s]?(\d+)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var n) ? n : null;
    }

    // ── Helpers de mapeo ───────────────────────────────────────────────────────

    private static Workspace MapWorkspace(WorkspaceDto dto) => new()
    {
        Id        = dto.Id,
        Name      = dto.Name ?? "",
        Slug      = dto.Slug ?? "",
        CreatedAt = dto.CreatedAt ?? DateTime.MinValue
    };

    // Mapea el DTO de documento recibido del endpoint de upload
    private static RagDocument MapUploadedDocument(UploadDocumentDto dto) => new()
    {
        Id        = dto.Id ?? "",
        Name      = dto.Name ?? Path.GetFileName(dto.Location ?? ""),
        Location  = dto.Location ?? "",
        Type      = Path.GetExtension(dto.Location ?? "").TrimStart('.').ToLowerInvariant(),
        CreatedAt = DateTime.UtcNow   // el upload no devuelve fecha; usamos UTC
    };

    // Mapea el DTO de documento obtenido del detalle del workspace
    // `docpath` es el identificador que AnythingLLM usa en update-embeddings
    private static RagDocument MapWorkspaceDocument(WorkspaceDocumentDto dto) => new()
    {
        Id        = dto.DocId ?? dto.Id.ToString(),
        Name      = dto.Filename ?? dto.Name ?? "",
        Location  = dto.Docpath ?? dto.Location ?? "",   // usado para eliminaciones en update-embeddings
        Type      = Path.GetExtension(dto.Filename ?? dto.Name ?? "").TrimStart('.').ToLowerInvariant(),
        Pinned    = dto.Pinned,
        CreatedAt = dto.CreatedAt ?? DateTime.MinValue
    };

    // Parse tolerante a distintos shapes de JSON entre versiones de AnythingLLM.
    private static List<RagDocument> ParseDocumentsFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (TryFindDocumentsArray(root, out var documentsArray))
                return ParseDocumentsArray(documentsArray);

            // Fallback raro: el root ya es un array de documentos.
            if (root.ValueKind == JsonValueKind.Array)
                return ParseDocumentsArray(root);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] ParseDocumentsFromJson: {ex.Message}");
        }

        return new();
    }

    private static List<RagDocument> ParseDocumentsArray(JsonElement documentsArray)
    {
        var output = new List<RagDocument>();
        foreach (var item in documentsArray.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;

            var location = GetString(item, "docpath", "location", "url", "path");
            var filename = GetString(item, "filename", "name", "title");
            var id = GetString(item, "docId", "docid", "id");

            if (string.IsNullOrEmpty(filename) && !string.IsNullOrEmpty(location))
                filename = Path.GetFileName(location);

            var createdAt = DateTime.MinValue;
            if (TryGetProperty(item, "createdAt", out var createdAtEl))
            {
                if (createdAtEl.ValueKind == JsonValueKind.String &&
                    DateTime.TryParse(createdAtEl.GetString(), out var parsedDate))
                    createdAt = parsedDate;
            }

            output.Add(new RagDocument
            {
                Id = string.IsNullOrEmpty(id) ? Guid.NewGuid().ToString("N") : id,
                Name = filename ?? "",
                Location = location ?? "",
                Type = Path.GetExtension(filename ?? location ?? "").TrimStart('.').ToLowerInvariant(),
                Pinned = GetBool(item, "pinned"),
                CreatedAt = createdAt
            });
        }

        return output;
    }

    private static bool TryFindDocumentsArray(JsonElement element, out JsonElement documentsArray)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (TryGetProperty(element, "documents", out var docs) && docs.ValueKind == JsonValueKind.Array)
            {
                documentsArray = docs;
                return true;
            }

            foreach (var prop in element.EnumerateObject())
            {
                if (TryFindDocumentsArray(prop.Value, out documentsArray))
                    return true;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                if (TryFindDocumentsArray(item, out documentsArray))
                    return true;
            }
        }

        documentsArray = default;
        return false;
    }

    private static string? GetString(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (!TryGetProperty(element, name, out var value))
                continue;

            if (value.ValueKind == JsonValueKind.String)
                return value.GetString();

            if (value.ValueKind == JsonValueKind.Number)
                return value.GetRawText();
        }

        return null;
    }

    private static bool GetBool(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (!TryGetProperty(element, name, out var value))
                continue;

            if (value.ValueKind == JsonValueKind.True) return true;
            if (value.ValueKind == JsonValueKind.False) return false;
        }

        return false;
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        foreach (var prop in element.EnumerateObject())
        {
            if (prop.NameEquals(name) || prop.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    // ── DTOs privados ──────────────────────────────────────────────────────────

    // Auth
    private class AuthResponse { public bool Authenticated { get; set; } }

    // Workspaces
    private class WorkspacesResponse  { public List<WorkspaceDto>? Workspaces { get; set; } }
    private class WorkspaceWrapper    { public WorkspaceDto? Workspace { get; set; } }
    private class WorkspaceDto
    {
        public int       Id        { get; set; }
        public string?   Name      { get; set; }
        public string?   Slug      { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    // Detalle del workspace con documentos embebidos
    private class WorkspaceDetailResponse { public WorkspaceDetailDto? Workspace { get; set; } }
    private class WorkspaceDetailDto
    {
        public int                       Id        { get; set; }
        public string?                   Name      { get; set; }
        public string?                   Slug      { get; set; }
        public List<WorkspaceDocumentDto>? Documents { get; set; }
    }
    private class WorkspaceDocumentDto
    {
        public int       Id        { get; set; }
        public string?   DocId     { get; set; }
        public string?   Filename  { get; set; }
        public string?   Name      { get; set; }
        public string?   Docpath   { get; set; }  // ruta usada en update-embeddings
        public string?   Location  { get; set; }
        public bool      Pinned    { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    // Upload de documentos
    private class UploadResponse      { public List<UploadDocumentDto>? Documents { get; set; } }
    private class UploadDocumentDto
    {
        public string? Id       { get; set; }
        public string? Name     { get; set; }
        public string? Location { get; set; }  // usado en update-embeddings adds
    }

    // Chat
    private class ChatResponse
    {
        public string?            TextResponse { get; set; }
        public List<ChatSourceDto>? Sources    { get; set; }
        public string?            Error        { get; set; }
    }

    private class ChatSourceDto
    {
        public string? Title { get; set; }   // título del documento (puede contener "page-N")
        public string? Url   { get; set; }   // ubicación del documento
        public string? Chunk { get; set; }   // texto del fragmento recuperado
        public double  Score { get; set; }   // puntuación de relevancia (0.0 – 1.0)
    }
}
