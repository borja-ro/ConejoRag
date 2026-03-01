namespace ConejoRag;

public class StartupPage : ContentPage
{
    public StartupPage()
    {
        BackgroundColor = Color.FromArgb("#F7F8FB");

        Content = new Grid
        {
            Padding = new Thickness(28),
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 10,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Image
                        {
                            Source = "conejo_splash_real.png",
                            HeightRequest = 132,
                            WidthRequest = 132,
                            Aspect = Aspect.AspectFit,
                            Margin = new Thickness(0, 0, 0, 4)
                        },
                        new Label
                        {
                            Text = "ConejoRag",
                            FontSize = 42,
                            FontAttributes = FontAttributes.Bold,
                            HorizontalTextAlignment = TextAlignment.Center,
                            TextColor = Color.FromArgb("#1B1F2A")
                        },
                        new Label
                        {
                            Text = "por borja-ro",
                            FontSize = 20,
                            HorizontalTextAlignment = TextAlignment.Center,
                            TextColor = Color.FromArgb("#4C5A73")
                        },
                        new ActivityIndicator
                        {
                            IsRunning = true,
                            WidthRequest = 34,
                            HeightRequest = 34,
                            Color = Color.FromArgb("#3F51B5"),
                            Margin = new Thickness(0, 6, 0, 0)
                        },
                        new Label
                        {
                            Text = "Cargando configuración...",
                            FontSize = 15,
                            HorizontalTextAlignment = TextAlignment.Center,
                            TextColor = Color.FromArgb("#4C5A73")
                        }
                    }
                }
            }
        };
    }
}
