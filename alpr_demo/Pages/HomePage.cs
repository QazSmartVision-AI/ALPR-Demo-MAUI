using AlprDemo.Services;

namespace AlprDemo.Pages;

/// <summary>Home: the live camera, a photo from the gallery, the quickstart, and the licence state.</summary>
public sealed class HomePage : ContentPage
{
    private readonly AlprService _service = IPlatformApplication.Current!.Services.GetRequiredService<AlprService>();
    private readonly Label _licenseStatus = new() { Text = "Checking…", FontSize = 14, TextColor = Ui.Muted };
    private readonly Border _licenseIcon;

    public HomePage()
    {
        Title = "ALPR Demo";
        NavigationPage.SetHasNavigationBar(this, false);
        BackgroundColor = Ui.Background;

        _licenseIcon = Ui.Circle("…", Ui.SurfaceVariant, Ui.Muted);

        var settings = new Label { Text = "⚙", FontSize = 24, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center };
        Ui.Tap(settings, () => Navigation.PushAsync(new SettingsPage()));

        var header = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 0 },
            Background = Ui.HeaderBrush(),
            Padding = new Thickness(24, 18, 24, 32),
            Content = new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    new Grid
                    {
                        ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                        Children =
                        {
                            new HorizontalStackLayout
                            {
                                Spacing = 10,
                                VerticalOptions = LayoutOptions.Center,
                                Children =
                                {
                                    new Image { Source = "qsv_brand.png", WidthRequest = 30, HeightRequest = 30 },
                                    new Label { Text = "QazSmartVision.ai", TextColor = Colors.White, FontSize = 16, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center },
                                },
                            }.Column(0),
                            settings.Column(1),
                        },
                    },
                    new Label { Text = "ALPR Demo", TextColor = Colors.White, FontSize = 30, FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 16, 0, 0) },
                    new Label { Text = "On-device vehicle and license plate recognition", TextColor = Color.FromRgba(1, 1, 1, 0.9), FontSize = 16 },
                },
            },
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Children =
                {
                    header,
                    new VerticalStackLayout
                    {
                        Padding = new Thickness(20),
                        Spacing = 12,
                        Children =
                        {
                            Ui.Card("◉", "Live camera", "Read vehicles and plates from the camera", () => Navigation.PushAsync(new LivePage())),
                            Ui.Card("▣", "Gallery", "Choose a photo with vehicles or plates", OpenGallery),
                            Ui.Card("≡", "Quickstart", "How to add the SDK and read a first result", () => Navigation.PushAsync(new QuickstartPage())),
                            Ui.Surface(Ui.SurfaceVariant, 20, 20, new Grid
                            {
                                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
                                ColumnSpacing = 16,
                                Children =
                                {
                                    _licenseIcon.Column(0),
                                    new VerticalStackLayout
                                    {
                                        Spacing = 2,
                                        Children =
                                        {
                                            new Label { Text = "License", FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#191C20") },
                                            _licenseStatus,
                                        },
                                    }.Column(1),
                                },
                            }),
                        },
                    },
                },
            },
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await _service.InitAsync();
            SetLicense(true, "Activated");
        }
        catch (Exception e)
        {
            SetLicense(false, $"Not activated · {e.Message}");
        }
    }

    private void SetLicense(bool ok, string text)
    {
        _licenseStatus.Text = text;
        _licenseStatus.TextColor = ok ? Ui.Green : Ui.Red;
        _licenseIcon.Content = new Label
        {
            Text = ok ? "✓" : "!",
            TextColor = ok ? Ui.Green : Ui.Red,
            FontSize = 22,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
        _licenseIcon.BackgroundColor = Color.FromRgba(ok ? 0.1 : 0.7, ok ? 0.5 : 0.1, ok ? 0.2 : 0.1, 0.15);
    }

    /// <summary>The Gallery card opens the photo picker straight away, as in the other demos.</summary>
    private async void OpenGallery()
    {
        var file = await MediaPicker.Default.PickPhotoAsync();
        if (file is null) return;
        await Navigation.PushAsync(new PhotoPage(file.FullPath));
    }
}
