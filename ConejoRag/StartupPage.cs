namespace ConejoRag;

public class StartupPage : ContentPage
{
    public StartupPage()
    {
        BackgroundColor = Colors.White;

        Content = new Grid
        {
            Padding = new Thickness(24),
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 14,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new ActivityIndicator
                        {
                            IsRunning = true,
                            WidthRequest = 36,
                            HeightRequest = 36
                        },
                        new Label
                        {
                            Text = "ConejoRag ... cargando configuración",
                            FontSize = 16,
                            HorizontalTextAlignment = TextAlignment.Center,
                            TextColor = Colors.Black
                        }
                    }
                }
            }
        };
    }
}
