using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConejoRag.Core.Models;
using ConejoRag.Core.Services;

namespace ConejoRag.ViewModels;

// ViewModel de la pantalla de workspaces
public partial class WorkspacesViewModel : ObservableObject
{
    private readonly IAnythingLlmService _service;
    private readonly AppSettings _settings;

    // Lista de workspaces cargados desde AnythingLLM
    [ObservableProperty]
    private List<Workspace> workspaces = new();

    // Workspace actualmente seleccionado (resaltado en la lista)
    [ObservableProperty]
    private Workspace? selectedWorkspace;

    // Texto del campo "nombre del nuevo workspace"
    [ObservableProperty]
    private string newWorkspaceName = "";

    // Bloquea la UI mientras hay una operación en curso
    [ObservableProperty]
    private bool isLoading;

    // Mensaje inline de error de conexión (sin popup modal)
    [ObservableProperty]
    private string connectionError = "";

    public bool HasConnectionError => !string.IsNullOrEmpty(ConnectionError);

    public WorkspacesViewModel(IAnythingLlmService service, AppSettings settings)
    {
        _service = service;
        _settings = settings;
    }

    partial void OnConnectionErrorChanged(string value)
        => OnPropertyChanged(nameof(HasConnectionError));

    // ── Cargar workspaces ───────────────────────────────────────────────────

    // Llamado en OnAppearing y en el botón de recarga
    [RelayCommand]
    private async Task LoadWorkspacesAsync()
    {
        IsLoading = true;
        try
        {
            Workspaces = await _service.GetWorkspacesAsync();
            ConnectionError = "";

            // Resaltar el workspace activo guardado
            SelectedWorkspace = Workspaces.FirstOrDefault(w => w.Slug == _settings.ActiveWorkspaceSlug);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Workspaces] Load error: {ex}");
            ConnectionError = $"No se pudo conectar con AnythingLLM ({ex.Message}). " +
                              "Verifica la URL y la API key en Ajustes.";
            Workspaces = new();
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Crear workspace ─────────────────────────────────────────────────────

    [RelayCommand]
    private async Task CreateWorkspaceAsync()
    {
        var nombre = NewWorkspaceName.Trim();
        if (string.IsNullOrEmpty(nombre)) return;

        IsLoading = true;
        try
        {
            var workspace = await _service.CreateWorkspaceAsync(nombre);
            if (workspace != null)
            {
                // Añadir al final de la lista sin recargar todo
                Workspaces = new List<Workspace>(Workspaces) { workspace };
                NewWorkspaceName = "";
            }
            else
            {
                await Shell.Current.DisplayAlertAsync("Error", "No se pudo crear el workspace.", "OK");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"Error al crear:\n{ex.Message}", "OK");
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Eliminar workspace ──────────────────────────────────────────────────

    [RelayCommand]
    private async Task DeleteWorkspaceAsync(Workspace? workspace)
    {
        if (workspace == null) return;

        // Pedir confirmación antes de borrar
        bool confirmar = await Shell.Current.DisplayAlertAsync(
            "Eliminar workspace",
            $"¿Seguro que quieres eliminar «{workspace.Name}»?\nEsta acción no se puede deshacer.",
            "Eliminar", "Cancelar");

        if (!confirmar) return;

        IsLoading = true;
        try
        {
            bool ok = await _service.DeleteWorkspaceAsync(workspace.Slug);
            if (ok)
            {
                Workspaces = Workspaces.Where(w => w.Slug != workspace.Slug).ToList();

                // Si era el workspace activo, limpiar la selección
                if (_settings.ActiveWorkspaceSlug == workspace.Slug)
                {
                    _settings.ActiveWorkspaceSlug = "";
                    Preferences.Remove(SettingsKeys.ActiveWorkspace);
                }
            }
            else
            {
                await Shell.Current.DisplayAlertAsync("Error", "No se pudo eliminar el workspace.", "OK");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", $"Error al eliminar:\n{ex.Message}", "OK");
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ── Seleccionar workspace ───────────────────────────────────────────────

    // Guarda el workspace activo en AppSettings y navega a la pestaña Documentos
    [RelayCommand]
    private async Task SelectWorkspaceAsync(Workspace? workspace)
    {
        if (workspace == null) return;

        _settings.ActiveWorkspaceSlug = workspace.Slug;
        Preferences.Set(SettingsKeys.ActiveWorkspace, workspace.Slug);
        SelectedWorkspace = workspace;

        // Navegar a la pestaña de Documentos (ruta absoluta de Shell)
        await Shell.Current.GoToAsync("//Documentos");
    }
}
