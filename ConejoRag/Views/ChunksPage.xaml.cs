using ConejoRag.Core.Models;

namespace ConejoRag.Views;

// Página modal que muestra los fragmentos RAG (chunks) de un mensaje de chat
public partial class ChunksPage : ContentPage
{
    // Lista de chunks expuesta al binding de la CollectionView
    public List<ChunkResult> Sources { get; }

    public ChunksPage(List<ChunkResult> sources)
    {
        InitializeComponent();
        Sources = sources;
        BindingContext = this;
    }

    // Cierra la modal y vuelve al chat
    private async void OnCerrarClicked(object? sender, EventArgs e)
        => await Shell.Current.Navigation.PopModalAsync();
}
