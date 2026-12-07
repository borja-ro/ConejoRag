using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ConejoRag.Core.Models;

namespace ConejoRag.Core.Services;

// Implementación del servicio de comunicación con AnythingLLM
public partial class AnythingLlmService : IAnythingLlmService
{
    // Timeout de peticiones normales (listar, crear, borrar...)
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    // Timeout de operaciones pesadas: inferencia del LLM, subida y embeddings.
    // Un LLM local (LM Studio, Ollama) puede tardar varios minutos.
    private static readonly TimeSpan LongTimeout = TimeSpan.FromMinutes(5);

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
    // de modo que los cambios guardados en Ajustes se aplican inmediatamente.
    // urlOverride/apiKeyOverride permiten probar valores sin tocar AppSettings.
    private HttpRequestMessage BuildRequest(HttpMethod method, string path,
        string? urlOverride = null, string? apiKeyOverride = null)
    {
        var baseUrl = (urlOverride ?? _settings.AnythingLlmUrl).TrimEnd('/');
        var apiKey  = apiKeyOverride ?? _settings.AnythingLlmApiKey;
        var req     = new HttpRequestMessage(method, $"{baseUrl}{path}");
        if (!string.IsNullOrEmpty(apiKey))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        return req;
    }

    // Construye un POST con cuerpo JSON serializado
    private HttpRequestMessage BuildJsonPost(string path, object body)
    {
        var req = BuildRequest(HttpMethod.Post, path);
        req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return req;
    }

    // Envía la petición con un timeout propio (el HttpClient no tiene timeout global)
    // y traduce la cancelación por tiempo a un TimeoutException con mensaje claro.
    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, TimeSpan timeout, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        try
        {
            return await _httpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, cts.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"AnythingLLM no respondió en {timeout.TotalSeconds:0} s.");
        }
    }

    // Lanza HttpRequestException incluyendo el cuerpo de error del servidor
    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException(
            $"HTTP {(int)response.StatusCode}: {ExtractError(body)}", null, response.StatusCode);
    }

    // AnythingLLM suele devolver { "error": "..." }; si no, se usa el cuerpo tal cual
    private static string ExtractError(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "(sin detalle)";
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                TryGetProperty(doc.RootElement, "error", out var err) &&
                err.ValueKind == JsonValueKind.String)
                return err.GetString() ?? body;
        }
        catch (JsonException) { }
        return body.Length > 300 ? body[..300] + "…" : body;
    }

    private static async Task<T?> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOpts, ct);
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

    // POST update-embeddings con listas de altas y bajas.
    // El servidor procesa primero `deletes` y después `adds`.
    private async Task<bool> PostUpdateEmbeddingsAsync(
        string slug, IEnumerable<string> adds, IEnumerable<string> deletes, string caller, CancellationToken ct)
    {
        try
        {
            var body = new { adds, deletes };
            using var request = BuildJsonPost($"/api/v1/workspace/{Uri.EscapeDataString(slug)}/update-embeddings", body);
            using var response = await SendAsync(request, LongTimeout, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] {caller}: {ex.Message}");
            return false;
        }
    }

    // ── Conectividad ───────────────────────────────────────────────────────────

    // GET /api/v1/auth → devuelve { "authenticated": true } si la clave es válida
    public async Task<bool> TestConnectionAsync(string? url = null, string? apiKey = null, CancellationToken ct = default)
    {
        try
        {
            using var request = BuildRequest(HttpMethod.Get, "/api/v1/auth", url, apiKey);
            using var response = await SendAsync(request, TimeSpan.FromSeconds(10), ct);
            if (!response.IsSuccessStatusCode) return false;

            var result = await ReadJsonAsync<AuthResponse>(response, ct);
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
    public async Task<List<Workspace>> GetWorkspacesAsync(CancellationToken ct = default)
    {
        using var request = BuildRequest(HttpMethod.Get, "/api/v1/workspaces");
        using var response = await SendAsync(request, DefaultTimeout, ct);
        await EnsureSuccessAsync(response, ct);
        var result = await ReadJsonAsync<WorkspacesResponse>(response, ct);
        return result?.Workspaces?.Select(MapWorkspace).ToList() ?? new();
    }

    // GET /api/v1/workspace/{slug} → workspace con sus documentos embebidos.
    // Versiones actuales devuelven { "workspace": [ {...} ] }; antiguas { "workspace": {...} }.
    public async Task<(Workspace? Workspace, List<RagDocument> Documents)> GetWorkspaceWithDocumentsAsync(
        string slug, CancellationToken ct = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/v1/workspace/{Uri.EscapeDataString(slug)}");
        using var response = await SendAsync(request, DefaultTimeout, ct);
        await EnsureSuccessAsync(response, ct);

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return ParseWorkspaceDetail(doc.RootElement);
    }

    // POST /api/v1/workspace/new → crea un nuevo workspace
    public async Task<Workspace?> CreateWorkspaceAsync(string name, CancellationToken ct = default)
    {
        using var request = BuildJsonPost("/api/v1/workspace/new", new { name });
        using var response = await SendAsync(request, DefaultTimeout, ct);
        await EnsureSuccessAsync(response, ct);
        var result = await ReadJsonAsync<WorkspaceWrapper>(response, ct);
        return result?.Workspace != null ? MapWorkspace(result.Workspace) : null;
    }

    // DELETE /api/v1/workspace/{slug} → elimina el workspace
    public async Task<bool> DeleteWorkspaceAsync(string slug, CancellationToken ct = default)
    {
        try
        {
            using var request = BuildRequest(HttpMethod.Delete, $"/api/v1/workspace/{Uri.EscapeDataString(slug)}");
            using var response = await SendAsync(request, DefaultTimeout, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnythingLlm] DeleteWorkspace: {ex.Message}");
            return false;
        }
    }

    // POST /api/v1/workspace/{slug}/update → cambia nombre y/o system prompt
    public async Task<bool> UpdateWorkspaceAsync(string slug, string? newName = null, string? systemPrompt = null,
        CancellationToken ct = default)
    {
        try
        {
            var body = new Dictionary<string, string>();
            if (newName != null)      body["name"]         = newName;
            if (systemPrompt != null) body["openAiPrompt"] = systemPrompt;
            if (body.Count == 0) return true;

            using var request = BuildJsonPost($"/api/v1/workspace/{Uri.EscapeDataString(slug)}/update", body);
            using var response = await SendAsync(request, DefaultTimeout, ct);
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
    // Devuelve el documento con su `location`, que se usa en update-embeddings.
    // Si falla lanza la excepción con el motivo que da el servidor
    // (por ejemplo, el collector de documentos apagado).
    public async Task<RagDocument?> UploadDocumentAsync(string filePath, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        await using var fileStream = File.OpenRead(filePath);

        var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(GetMimeType(filePath));
        form.Add(fileContent, "file", Path.GetFileName(filePath));

        using var request = BuildRequest(HttpMethod.Post, "/api/v1/document/upload");
        request.Content = form;

        using var response = await SendAsync(request, LongTimeout, ct);
        await EnsureSuccessAsync(response, ct);

        var result = await ReadJsonAsync<UploadResponse>(response, ct);
        if (result is { Success: false })
            throw new HttpRequestException(result.Error ?? "El servidor no pudo procesar el documento.");

        var dto = result?.Documents?.FirstOrDefault();
        return dto != null ? MapUploadedDocument(dto) : null;
    }

    // Documentos vinculados al workspace (vienen dentro del detalle del workspace)
    public async Task<List<RagDocument>> GetDocumentsInWorkspaceAsync(string slug, CancellationToken ct = default)
    {
        var (_, documents) = await GetWorkspaceWithDocumentsAsync(slug, ct);
        return documents;
    }

    // Añade un documento al workspace (lo embebe)
    public Task<bool> AddDocumentToWorkspaceAsync(string slug, string docLocation, CancellationToken ct = default)
        => PostUpdateEmbeddingsAsync(slug, new[] { docLocation }, Array.Empty<string>(), "AddDocument", ct);

    // Quita un documento del workspace
    public Task<bool> RemoveDocumentFromWorkspaceAsync(string slug, string docLocation, CancellationToken ct = default)
        => PostUpdateEmbeddingsAsync(slug, Array.Empty<string>(), new[] { docLocation }, "RemoveDocument", ct);

    // Quita varios documentos del workspace en una sola petición
    public Task<bool> RemoveDocumentsFromWorkspaceAsync(string slug, List<string> docLocations, CancellationToken ct = default)
        => docLocations.Count == 0
            ? Task.FromResult(true)
            : PostUpdateEmbeddingsAsync(slug, Array.Empty<string>(), docLocations, "RemoveDocuments", ct);

    // Re-embebe los documentos. AnythingLLM NO deduplica en `adds`: si un documento
    // ya está en el workspace se crea otra copia de sus vectores. Por eso se mandan
    // también en `deletes` (el servidor borra primero y luego añade).
    public Task<bool> UpdateEmbeddingsAsync(string slug, List<string> docLocations, CancellationToken ct = default)
    {
        var distinct = docLocations.Where(l => !string.IsNullOrWhiteSpace(l)).Distinct().ToList();
        return distinct.Count == 0
            ? Task.FromResult(true)
            : PostUpdateEmbeddingsAsync(slug, distinct, distinct, "UpdateEmbeddings", ct);
    }

    // ── Chat ───────────────────────────────────────────────────────────────────

    // POST /api/v1/workspace/{slug}/chat
    // Soporta modo chat (con historial/sessionId) y query (sin contexto)
    // Soporta adjuntos de imagen para modelos con capacidades de visión
    public async Task<(string Response, List<ChunkResult> Sources)> ChatAsync(
        string slug, string message, ChatMode mode,
        string? sessionId = null, string? imageBase64 = null, string? imageMimeType = null,
        CancellationToken ct = default)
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

        using var request = BuildJsonPost($"/api/v1/workspace/{Uri.EscapeDataString(slug)}/chat", body);
        using var response = await SendAsync(request, LongTimeout, ct);
        await EnsureSuccessAsync(response, ct);

        var result = await ReadJsonAsync<ChatResponse>(response, ct);

        // AnythingLLM devuelve error en el campo "error" del JSON (no como HTTP error)
        if (!string.IsNullOrEmpty(result?.Error))
            throw new InvalidOperationException(result.Error);

        // Mapear sources → ChunkResult (puede ser null o vacío si no hay fragmentos)
        var sources = (result?.Sources ?? new List<ChatSourceDto>())
            .Select(s => new ChunkResult
            {
                DocumentTitle    = s.Title    ?? "",
                DocumentLocation = s.Url      ?? "",
                ChunkText        = s.Chunk    ?? s.Text ?? "",
                Score            = s.Score,
                PageNumber       = ExtractPageNumber(s.Title)
            }).ToList();

        return (result?.TextResponse ?? "", sources);
    }

    // Regex compilada en tiempo de compilación para "page-N" / "página N"
    [GeneratedRegex(@"p(?:age|ágina)[_\-\s]?(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex PageNumberRegex();

    // Extrae el número de página del título si contiene "page-N" o "página N"
    private static int? ExtractPageNumber(string? title)
    {
        if (string.IsNullOrEmpty(title)) return null;
        var m = PageNumberRegex().Match(title);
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

    // Lee el detalle del workspace (objeto o array de un elemento) y sus documentos
    private static (Workspace? Workspace, List<RagDocument> Documents) ParseWorkspaceDetail(JsonElement root)
    {
        var ws = root;
        if (root.ValueKind == JsonValueKind.Object && TryGetProperty(root, "workspace", out var inner))
            ws = inner;
        if (ws.ValueKind == JsonValueKind.Array)
            ws = ws.EnumerateArray().FirstOrDefault();
        if (ws.ValueKind != JsonValueKind.Object)
            return (null, new());

        var createdAt = DateTime.MinValue;
        if (TryGetProperty(ws, "createdAt", out var createdEl) &&
            createdEl.ValueKind == JsonValueKind.String &&
            DateTime.TryParse(createdEl.GetString(), out var parsed))
            createdAt = parsed;

        var workspace = new Workspace
        {
            Id        = int.TryParse(GetString(ws, "id"), out var id) ? id : 0,
            Name      = GetString(ws, "name") ?? "",
            Slug      = GetString(ws, "slug") ?? "",
            CreatedAt = createdAt
        };

        var documents = TryGetProperty(ws, "documents", out var docs) && docs.ValueKind == JsonValueKind.Array
            ? ParseDocumentsArray(docs)
            : new List<RagDocument>();

        return (workspace, documents);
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

    // Upload de documentos
    private class UploadResponse
    {
        public bool?                    Success   { get; set; }
        public string?                  Error     { get; set; }
        public List<UploadDocumentDto>? Documents { get; set; }
    }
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
        public string? Text  { get; set; }   // nombre del campo en versiones recientes
        public double  Score { get; set; }   // puntuación de relevancia (0.0 – 1.0)
    }
}
