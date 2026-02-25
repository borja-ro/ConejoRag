using ConejoRag.ViewModels;

namespace ConejoRag.Views;

public partial class WorkspacesPage : ContentPage
{
    private readonly WorkspacesViewModel _viewModel;

    public WorkspacesPage(WorkspacesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Recarga los workspaces cada vez que la página se hace visible
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.LoadWorkspacesCommand.CanExecute(null))
            _ = _viewModel.LoadWorkspacesCommand.ExecuteAsync(null);
    }
}
