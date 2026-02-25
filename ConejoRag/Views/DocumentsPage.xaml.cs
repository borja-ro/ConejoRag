using ConejoRag.ViewModels;

namespace ConejoRag.Views;

public partial class DocumentsPage : ContentPage
{
    private readonly DocumentsViewModel _viewModel;

    public DocumentsPage(DocumentsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Recarga la lista de documentos cada vez que la pestaña se hace visible.
    // Así, tras seleccionar un workspace en WorkspacesPage y navegar aquí,
    // los documentos se cargan automáticamente.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.LoadDocumentsCommand.CanExecute(null))
            _ = _viewModel.LoadDocumentsCommand.ExecuteAsync(null);
    }
}
