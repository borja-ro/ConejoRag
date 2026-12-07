using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConejoRag.Core.Models;
using ConejoRag.Core.Services;

namespace ConejoRag.ViewModels;

// ViewModel de la pantalla de documentos
public partial class DocumentsViewModel : ObservableObject
{
    private readonly IAnythingLlmService _service;
    private readonly AppSettings _settings;

    // Lista de documentos vinculados al workspace activo
    [ObservableProperty]
    private List<RagDocument> documents = new();

    // Workspace activo (se carga en LoadDocumentsAsync para obtener el nombre)
    [ObservableProperty]
    private Workspace? currentWorkspace;

    // Bloquea la UI durante carga de lista
    [ObservableProperty]
    private bool isLoading;

    // Indica que hay una subida en curso (permite ver la lista mientras se sube)
    [ObservableProperty]
    private bool isUploading;

    // Texto del estado visible bajo el ActivityIndicator
    [ObservableProperty]
    private string statusMessage = "";

    // True si hay cualquier operación en curso (para deshabilitar botones)
    public bool IsBusy => IsLoading || IsUploading;

    public DocumentsViewModel(IAnythingLlmService service, AppSettings settings)
    {
        _service = service;
        _settings = settings;
    }

    // Propaga IsBusy al cambiar cualquiera de las dos banderas
    partial void OnIsLoadingChanged(bool value)  => OnPropertyChanged(nameof(IsBusy));
    partial void OnIsUploadingChanged(bool value) => OnPropertyChanged(nameof(IsBusy));

    // ── Cargar documentos ───────────────────────────────────────────────────

    [RelayCommand]
    private async Task LoadDocumentsAsync()
    {
        var slug = _settings.ActiveWorkspaceSlug;
        if (string.IsNullOrEmpty(slug))
        {
            CurrentWorkspace = null;
            Documents = new();
            return;
        }

        IsLoading = true;
        StatusMessage = "Cargando documentos…";
        try
        {
            // Una sola petición: el detalle del workspace trae nombre y documentos
            var (workspace, documents) = await _service.GetWorkspaceWithDocumentsAsync(slug);
            CurrentWorkspace = workspace;
            Documents = documents;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"No se pudieron cargar los documentos:\n{ex.Message}", "OK");
        }
        finally
        {
            IsLoading = false;
            StatusMessage = "";
        }
    }

    // ── Subir documento ─────────────────────────────────────────────────────

    [RelayCommand]
    private async Task UploadDocumentAsync()
    {
        var slug = _settings.ActiveWorkspaceSlug;
        if (string.IsNullOrEmpty(slug))
        {
            await Shell.Current.DisplayAlertAsync("Aviso", "Selecciona primero un workspace en la pestaña Workspaces.", "OK");
            return;
        }

        // Abrir selector de archivos — tipos compatibles con AnythingLLM
        FileResult? result = null;
        try
        {
            result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Selecciona un documento",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.MacCatalyst, new[] { "public.content", "public.data" } },
                    { DevicePlatform.iOS,          new[] { "public.content", "public.data" } },
                    { DevicePlatform.Android,      new[] { "*/*" } },
                    { DevicePlatform.WinUI,        new[] { ".pdf", ".txt", ".md", ".docx", ".doc", ".csv", ".html" } }
                })
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"No se pudo abrir el selector:\n{ex.Message}", "OK");
            return;
        }

        if (result == null) return;  // usuario canceló

        IsUploading = true;
        StatusMessage = $"Subiendo «{result.FileName}»…";
        var shouldRefreshDocuments = false;
        try
        {
            if (string.IsNullOrEmpty(result.FullPath))
            {
                await Shell.Current.DisplayAlertAsync(
                    "Archivo no compatible",
                    "No se pudo obtener una ruta local del archivo seleccionado en este dispositivo.",
                    "OK");
                return;
            }

            // Paso 1: subir el archivo al almacenamiento de AnythingLLM
            // Lanza excepción con el motivo del servidor si falla (se muestra en el catch)
            var doc = await _service.UploadDocumentAsync(result.FullPath);
            if (doc == null)
            {
                await Shell.Current.DisplayAlertAsync("Error", "No se pudo subir el documento al servidor.", "OK");
                return;
            }

            // Paso 2: vincular al workspace actualizando embeddings
            StatusMessage = "Vinculando al workspace…";
            bool añadido = await _service.AddDocumentToWorkspaceAsync(slug, doc.Location);
            if (!añadido)
            {
                await Shell.Current.DisplayAlertAsync("Aviso",
                    $"«{doc.Name}» se subió correctamente pero no se pudo vincular al workspace.\n" +
                    "Pulsa «🔄 Actualizar» para reintentarlo.", "OK");
            }

            // Recargaremos la lista al terminar el estado de subida para no dejar
            // el overlay semitransparente visible durante llamadas de red largas.
            shouldRefreshDocuments = true;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"Error durante la subida:\n{ex.Message}", "OK");
        }
        finally
        {
            IsUploading = false;
            StatusMessage = "";
        }

        if (shouldRefreshDocuments)
            await LoadDocumentsAsync();
    }

    // ── Eliminar documento del workspace ────────────────────────────────────

    [RelayCommand]
    private async Task RemoveDocumentAsync(RagDocument? document)
    {
        if (document == null) return;

        var slug = _settings.ActiveWorkspaceSlug;
        if (string.IsNullOrEmpty(slug)) return;

        bool confirmar = await Shell.Current.DisplayAlertAsync(
            "Quitar documento",
            $"¿Quitar «{document.Name}» del workspace?\n(El archivo permanece en el servidor.)",
            "Quitar", "Cancelar");
        if (!confirmar) return;

        IsLoading = true;
        StatusMessage = "Eliminando…";
        try
        {
            bool ok = await _service.RemoveDocumentFromWorkspaceAsync(slug, document.Location);
            if (ok)
                await LoadDocumentsAsync();
            else
                await Shell.Current.DisplayAlertAsync("Error", "No se pudo quitar el documento.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"Error al eliminar:\n{ex.Message}", "OK");
        }
        finally
        {
            IsLoading = false;
            StatusMessage = "";
        }
    }

    [RelayCommand]
    private async Task RemoveAllDocumentsAsync()
    {
        var slug = _settings.ActiveWorkspaceSlug;
        if (string.IsNullOrEmpty(slug))
        {
            await Shell.Current.DisplayAlertAsync("Aviso", "Selecciona primero un workspace en la pestaña Workspaces.", "OK");
            return;
        }

        var locations = Documents
            .Select(d => d.Location)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Distinct()
            .ToList();

        if (locations.Count == 0)
        {
            await Shell.Current.DisplayAlertAsync("Aviso", "No hay documentos para eliminar.", "OK");
            return;
        }

        bool confirmar = await Shell.Current.DisplayAlertAsync(
            "Borrar todos",
            $"¿Quitar los {locations.Count} documentos del workspace?\n(El archivo permanece en el servidor.)",
            "Quitar todos", "Cancelar");
        if (!confirmar) return;

        IsLoading = true;
        StatusMessage = "Eliminando todos los documentos…";
        try
        {
            bool ok = await _service.RemoveDocumentsFromWorkspaceAsync(slug, locations);
            if (ok)
                await LoadDocumentsAsync();
            else
                await Shell.Current.DisplayAlertAsync("Error", "No se pudieron quitar todos los documentos.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"Error al eliminar:\n{ex.Message}", "OK");
        }
        finally
        {
            IsLoading = false;
            StatusMessage = "";
        }
    }

    // ── Actualizar embeddings ───────────────────────────────────────────────

    // Fuerza la re-indexación de todos los documentos del workspace.
    // Útil cuando se han subido documentos manualmente o hay inconsistencias.
    [RelayCommand]
    private async Task UpdateEmbeddingsAsync()
    {
        var slug = _settings.ActiveWorkspaceSlug;
        if (string.IsNullOrEmpty(slug)) return;

        if (!Documents.Any())
        {
            await Shell.Current.DisplayAlertAsync("Aviso", "No hay documentos en el workspace.", "OK");
            return;
        }

        IsLoading = true;
        StatusMessage = "Actualizando embeddings…";
        try
        {
            // El servicio quita y vuelve a añadir cada documento en la misma petición,
            // así no se duplican los vectores en la base de datos
            var locations = Documents.Select(d => d.Location).Where(l => !string.IsNullOrEmpty(l)).ToList();
            bool ok = await _service.UpdateEmbeddingsAsync(slug, locations);

            if (ok)
                await Shell.Current.DisplayAlertAsync("Listo", "Embeddings actualizados correctamente.", "OK");
            else
                await Shell.Current.DisplayAlertAsync("Error", "No se pudieron actualizar los embeddings.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"Error:\n{ex.Message}", "OK");
        }
        finally
        {
            IsLoading = false;
            StatusMessage = "";
        }
    }
}
