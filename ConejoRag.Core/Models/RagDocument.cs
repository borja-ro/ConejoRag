namespace ConejoRag.Core.Models;

// Documento subido a AnythingLLM y vinculado a un workspace
public class RagDocument
{
    // Identificador único del documento en AnythingLLM
    public string Id { get; set; } = "";

    // Nombre del archivo (ej: "apuntes-redes.pdf")
    public string Name { get; set; } = "";

    // Ruta lógica en AnythingLLM (ej: "custom-documents/apuntes-redes.pdf")
    // Este valor se usa en update-embeddings y en remove
    public string Location { get; set; } = "";

    // Tipo de archivo: pdf, txt, md, etc.
    public string Type { get; set; } = "";

    // Tamaño del archivo en bytes
    public long SizeBytes { get; set; }

    // Fecha en que se subió el documento
    public DateTime CreatedAt { get; set; }

    // Indica si el documento está anclado en el workspace
    public bool Pinned { get; set; }
}
