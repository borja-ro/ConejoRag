namespace ConejoRag;

public partial class AppShell : Shell
{
    public AppShell()
    {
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

        tabBar.Items.Add(new Tab
        {
            Title = "Blazor",
            Items =
            {
                new ShellContent
                {
                    Route = "Blazor",
                    ContentTemplate = new DataTemplate(typeof(MainPage))
                }
            }
        });

        Items.Add(tabBar);
    }
}
