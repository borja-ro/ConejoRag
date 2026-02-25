using ConejoRag.ViewModels;

namespace ConejoRag.Views;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Recarga los ajustes guardados (incluyendo SecureStorage) cada vez que
    // se muestra la página, y carga la lista de workspaces para el Picker.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.LoadSettingsCommand.CanExecute(null))
            _ = _viewModel.LoadSettingsCommand.ExecuteAsync(null);
    }
}
