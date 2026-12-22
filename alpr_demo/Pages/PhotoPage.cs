using AlprDemo.Services;

namespace AlprDemo.Pages;

/// <summary>Recognize a photo: the picture with a box around each vehicle and plate, and the results.</summary>
public sealed class PhotoPage : ContentPage
{
    private readonly AlprService _service = IPlatformApplication.Current!.Services.GetRequiredService<AlprService>();
    private readonly string _path;
    private readonly Image _image;
    private readonly AbsoluteLayout _overlay;
    private readonly Label _busy;
    private readonly Label _error;
    private readonly Label _summary;
    private readonly VerticalStackLayout _results;
    private RecognitionResult? _result;

    public PhotoPage(string path)
    {
        _path = path;
        Title = "Recognize photo";
        BackgroundColor = Ui.Background;

        _image = new Image { Aspect = Aspect.AspectFit, Source = ImageSource.FromFile(path) };
        _image.SizeChanged += (_, _) => PositionBoxes();
        _overlay = new AbsoluteLayout { InputTransparent = true };
        _busy = new Label { Text = "Reading…", FontSize = 15, TextColor = Ui.Muted, HorizontalOptions = LayoutOptions.Center };
        _error = new Label { TextColor = Ui.Red, IsVisible = false, Margin = new Thickness(16, 8) };
        _summary = new Label { FontSize = 14, TextColor = Ui.Muted, HorizontalTextAlignment = TextAlignment.Center };
        _results = new VerticalStackLayout { Spacing = 10, Padding = new Thickness(16, 8, 16, 24) };

        var anotherPhoto = new Button
        {
            Text = "Another photo",
            BackgroundColor = Colors.Transparent,
            TextColor = Ui.Bright,
            BorderColor = Ui.Bright,
            BorderWidth = 2,
            CornerRadius = 12,
            Margin = new Thickness(16, 8, 16, 0),
        };
        anotherPhoto.Clicked += async (_, _) => await PickAnother();

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Children =
                {
                    new Grid
                    {
                        Margin = new Thickness(16, 8),
                        HeightRequest = 320,
                        Children = { _image, _overlay },
                    },
                    _busy,
                    _error,
                    anotherPhoto,
                    _summary,
                    _results,
                },
            },
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_result is not null) return;
        try
        {
            await _service.InitAsync();
            var result = await _service.RecognizePhotoAsync(_path);
            _result = result;
            ShowResult(result);
        }
        catch (Exception e)
        {
            _busy.IsVisible = false;
            Ui.ShowError(_error, e.Message);
        }
    }

    private async Task PickAnother()
    {
        var file = await MediaPicker.Default.PickPhotoAsync();
        if (file is null) return;
        await Navigation.PopAsync();
        await Navigation.PushAsync(new PhotoPage(file.FullPath));
    }

    private void ShowResult(RecognitionResult result)
    {
        _busy.IsVisible = false;
        _summary.Text = $"{result.Plates.Count} plate(s), {result.Vehicles.Count} vehicle(s) · {result.ProcessingMs} ms";

        _results.Children.Clear();
        if (result.Plates.Count > 0)
        {
            _results.Children.Add(new Label { Text = "Plates", FontAttributes = FontAttributes.Bold, FontSize = 16, Margin = new Thickness(0, 8, 0, 0) });
            foreach (var plate in result.Plates)
            {
                var detail = $"Score {plate.Score:0.00} · reading {plate.RecognitionScore:0.00}"
                    + (plate.Country is null ? "" : $" · {plate.Country}")
                    + (plate.NeedsReview ? " · check manually" : "");
                _results.Children.Add(Ui.Surface(Ui.SurfaceVariant, 16, 14, new VerticalStackLayout
                {
                    Children =
                    {
                        Ui.PlateLabel(plate.Text),
                        new Label { Text = detail, FontSize = 13, TextColor = Ui.Muted },
                    },
                }));
            }
        }
        if (result.Vehicles.Count > 0)
        {
            _results.Children.Add(new Label { Text = "Vehicles", FontAttributes = FontAttributes.Bold, FontSize = 16, Margin = new Thickness(0, 8, 0, 0) });
            for (var i = 0; i < result.Vehicles.Count; i++)
            {
                var vehicle = result.Vehicles[i];
                var details = string.Join(" · ", vehicle.Details().Append($"score {vehicle.Score:0.00}"));
                _results.Children.Add(Ui.Surface(Ui.SurfaceVariant, 16, 14, new VerticalStackLayout
                {
                    Children =
                    {
                        new Label { Text = $"Vehicle {i + 1}", FontAttributes = FontAttributes.Bold, FontSize = 16, TextColor = Color.FromArgb("#191C20") },
                        new Label { Text = details, FontSize = 13, TextColor = Ui.Muted },
                    },
                }));
            }
        }
        if (result.Plates.Count == 0 && result.Vehicles.Count == 0)
        {
            _results.Children.Add(new Label { Text = "No vehicles or plates found.", HorizontalTextAlignment = TextAlignment.Center, TextColor = Ui.Muted });
        }
        PositionBoxes();
    }

    /// <summary>Draws the boxes over the picture, at the picture's drawn rectangle inside the image view.</summary>
    private void PositionBoxes()
    {
        _overlay.Children.Clear();
        if (_result is null || _image.Width <= 0) return;

        var fit = Ui.FitRect(_image.Width, _image.Height, _result.Width, _result.Height);
        var scale = fit.W / _result.Width;
        foreach (var vehicle in _result.Vehicles)
        {
            Box(Ui.ToRect(vehicle.Bounds, scale, fit.X, fit.Y), Ui.VehicleBox, null);
        }
        foreach (var plate in _result.Plates)
        {
            Box(Ui.ToRect(plate.Bounds, scale, fit.X, fit.Y), Ui.PlateBox, plate.Text);
        }
    }

    private void Box(Rect rect, Color color, string? text)
    {
        var box = new Border
        {
            BackgroundColor = Colors.Transparent,
            Stroke = color,
            StrokeThickness = 3,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            InputTransparent = true,
        };
        AbsoluteLayout.SetLayoutBounds(box, rect);
        AbsoluteLayout.SetLayoutFlags(box, AbsoluteLayoutFlags.None);
        _overlay.Children.Add(box);
        if (text is not null)
        {
            var tag = Ui.Chip(text, color, Colors.White);
            AbsoluteLayout.SetLayoutBounds(tag, new Rect(rect.X, Math.Max(0, rect.Y - 24), AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
            AbsoluteLayout.SetLayoutFlags(tag, AbsoluteLayoutFlags.None);
            _overlay.Children.Add(tag);
        }
    }
}
