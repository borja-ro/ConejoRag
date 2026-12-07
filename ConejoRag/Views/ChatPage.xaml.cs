using System.Collections.Specialized;
using ConejoRag.ViewModels;

namespace ConejoRag.Views;

public partial class ChatPage : ContentPage
{
    private readonly ChatViewModel _viewModel;

    public ChatPage(ChatViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Suscribirse al cambio de colección cuando la página se muestra
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.RefreshWorkspace();
        _viewModel.Messages.CollectionChanged += OnMessagesChanged;

        // Si ya hay mensajes (al volver de la modal de chunks), hacer scroll al final
        ScrollToLastMessage();
    }

    // Desuscribirse al ocultar la página para evitar memory leaks
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.Messages.CollectionChanged -= OnMessagesChanged;
    }

    // Se llama cada vez que se añade o elimina un mensaje del historial
    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
            ScrollToLastMessage();
    }

    // Desplaza la lista al último mensaje visible
    private void ScrollToLastMessage()
    {
        if (_viewModel.Messages.Count == 0) return;

        // BeginInvokeOnMainThread garantiza que el scroll se ejecuta
        // después de que MAUI haya terminado de renderizar el nuevo elemento
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                var lastItem = _viewModel.Messages.Last();
                MessagesCollection.ScrollTo(lastItem, position: ScrollToPosition.End, animate: false);
            }
            catch
            {
                // Ignorar si la lista aún no está lista para el scroll
            }
        });
    }
}
