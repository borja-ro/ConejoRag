namespace ConejoRag;

public partial class AppShell : Shell
{
    public AppShell()
    {
        Padding = new Thickness(0, 0, 0, 8);
        BuildShell();
    }

    private void BuildShell()
    {
        var tabBar = new TabBar();

        tabBar.Items.Add(new Tab
        {
            Title = "Workspaces",
            Items =
            {
                new ShellContent
                {
                    Route = "Workspaces",
                    ContentTemplate = new DataTemplate(typeof(Views.WorkspacesPage))
                }
            }
        });

        tabBar.Items.Add(new Tab
        {
            Title = "Documentos",
            Items =
            {
                new ShellContent
                {
                    Route = "Documentos",
                    ContentTemplate = new DataTemplate(typeof(Views.DocumentsPage))
                }
            }
        });

        tabBar.Items.Add(new Tab
        {
            Title = "Chat",
            Items =
            {
                new ShellContent
                {
                    Route = "Chat",
                    ContentTemplate = new DataTemplate(typeof(Views.ChatPage))
                }
            }
        });

        tabBar.Items.Add(new Tab
        {
            Title = "Ajustes",
            Items =
            {
                new ShellContent
                {
                    Route = "Ajustes",
                    ContentTemplate = new DataTemplate(typeof(Views.SettingsPage))
                }
            }
        });

        Items.Add(tabBar);
    }
}
