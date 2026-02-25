namespace ConejoRag.Core.Models;

// Workspace de AnythingLLM — agrupa documentos y configuración de RAG
public class Workspace
{
    // Identificador numérico asignado por AnythingLLM
    public int Id { get; set; }

    // Nombre legible del workspace
    public string Name { get; set; } = "";

    // Slug único usado en las rutas de la API (ej: "mi-workspace")
    public string Slug { get; set; } = "";

    // Fecha de creación del workspace
    public DateTime CreatedAt { get; set; }
}
