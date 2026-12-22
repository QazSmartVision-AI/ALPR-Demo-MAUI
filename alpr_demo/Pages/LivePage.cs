using AlprDemo.Controls;
using AlprDemo.Platform;
using AlprDemo.Services;

namespace AlprDemo.Pages;

/// <summary>
/// The live camera, in landscape. The boxes and the best vehicle and plates are drawn over the preview, as in the other
/// ALPR demos.
/// </summary>
public sealed class LivePage : ContentPage
{
    private readonly AlprService _service = IPlatformApplication.Current!.Services.GetRequiredService<AlprService>();
    private readonly ContentView _host = new();
    private readonly AbsoluteLayout _overlay = new() { InputTransparent = true };
    private readonly Label _hint;
    private readonly Label _error;
    private readonly Label _milliseconds;
    private readonly VerticalStackLayout _chips;
    private readonly HorizontalStackLayout _plates;
    private readonly Border _panel;
    private AlprCameraView? _camera;
    private Size _cameraSize;

    public LivePage()
    {
        Title = "Live camera";
        NavigationPage.SetHasNavigationBar(this, false);
        BackgroundColor = Colors.Black;

        _hint = new Label { Text = "Point the camera at a vehicle", TextColor = Colors.White, FontSize = 15, BackgroundColor = Color.FromRgba(0, 0, 0, 0.55), Padding = new Thickness(14, 6) };
        _error = new Label { TextColor = Colors.White, FontSize = 14, IsVisible = false, BackgroundColor = Color.FromRgba(0.55, 0.08, 0.08, 0.85), Padding = new Thickness(14, 6) };
        _milliseconds = new Label { TextColor = Colors.White, FontSize = 13, BackgroundColor = Color.FromRgba(0, 0, 0, 0.45), Padding = new Thickness(12, 6), VerticalOptions = LayoutOptions.Center };
        _chips = new VerticalStackLayout { Spacing = 6 };
        _plates = new HorizontalStackLayout { Spacing = 8 };
        _panel = new Border
        {
            IsVisible = false,
            BackgroundColor = Color.FromRgba(16, 20, 24, 0.85),
            Stroke = Color.FromRgba(1, 1, 1, 0.15),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Padding = new Thickness(14, 10),
            Content = new VerticalStackLayout { Spacing = 8, Children = { _chips, _plates } },
        };

        var close = new Button
        {
            Text = "✕",
            BackgroundColor = Color.FromRgba(0, 0, 0, 0.45),
            TextColor = Colors.White,
            CornerRadius = 22,
            WidthRequest = 44,
            HeightRequest = 44,
            Padding = new Thickness(0),
        };
        close.Clicked += async (_, _) => await Navigation.PopAsync();

        var topBar = new Grid
        {
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(12, 10),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            Children =
            {
                close.Column(0),
                _milliseconds.Column(2),
            },
        };

        var content = new Grid
        {
            Children =
            {
                _host,
                _overlay,
                _error,
                topBar,
                new Grid
                {
                    VerticalOptions = LayoutOptions.End,
                    Margin = new Thickness(12),
                    Children = { _panel },
                },
                _hint,
            },
        };
        _error.VerticalOptions = LayoutOptions.Start;
        _error.HorizontalOptions = LayoutOptions.Center;
        _error.Margin = new Thickness(0, 64, 0, 0);
        _hint.VerticalOptions = LayoutOptions.Start;
        _hint.HorizontalOptions = LayoutOptions.Center;
        _hint.Margin = new Thickness(0, 64, 0, 0);
        Content = content;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ScreenOrientationLock.SetLandscape(true);
        try
        {
            // The camera needs the user's permission at run time, not only the manifest entry.
            var permission = await Permissions.RequestAsync<Permissions.Camera>();
            if (permission != PermissionStatus.Granted)
            {
                ShowError("Camera permission is needed for the live view. Allow it in the app's settings.");
                return;
            }
            await _service.InitAsync();
            var camera = new AlprCameraView { Settings = _service.Settings.Copy(), LensFacing = "back" };
            camera.SizeChanged += (_, _) => _cameraSize = new Size(camera.Width, camera.Height);
            camera.ResultReceived += (_, result) => MainThread.BeginInvokeOnMainThread(() => Show(result));
            camera.ErrorReceived += (_, message) => MainThread.BeginInvokeOnMainThread(() => ShowError(message));
            _camera = camera;
            _host.Content = camera;
        }
        catch (Exception e)
        {
            ShowError(e.Message);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        ScreenOrientationLock.SetLandscape(false);
        _host.Content = null;
        _camera = null;
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.IsVisible = message.Length > 0;
    }

    private void Show(RecognitionResult result)
    {
        _hint.IsVisible = false;
        _milliseconds.Text = $"{result.ProcessingMs} ms";
        DrawBoxes(result);

        var best = result.Vehicles.OrderByDescending(v => v.Score).FirstOrDefault();
        _chips.Children.Clear();
        if (best is not null)
        {
            var details = best.Details().ToList();
            if (details.Count > 0)
            {
                var row = new HorizontalStackLayout { Spacing = 6 };
                foreach (var text in details) row.Children.Add(Ui.Chip(text, Ui.Bright, Colors.White));
                _chips.Children.Add(row);
            }
        }

        _plates.Children.Clear();
        foreach (var plate in result.Plates.OrderByDescending(p => p.Score).Take(3))
        {
            var pill = Ui.Surface(Color.FromRgba(1, 1, 1, 0.12), 10, 8, new HorizontalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    new Label { Text = plate.Text, TextColor = Colors.White, FontSize = 20, FontAttributes = FontAttributes.Bold, FontFamily = Ui.Monospace, CharacterSpacing = 1, VerticalOptions = LayoutOptions.Center },
                    new Label { Text = plate.Country ?? "", TextColor = Color.FromRgba(1, 1, 1, 0.75), FontSize = 12, VerticalOptions = LayoutOptions.Center },
                    new Label { Text = $"{plate.Score * 100:0}%", TextColor = Color.FromArgb("#6DD58C"), FontSize = 13, VerticalOptions = LayoutOptions.Center },
                },
            });
            _plates.Children.Add(pill);
        }
        _panel.IsVisible = _chips.Children.Count > 0 || _plates.Children.Count > 0;
    }

    /// <summary>Boxes over the preview. The preview fills the view (a centre crop), so the frame is scaled the same way.</summary>
    private void DrawBoxes(RecognitionResult result)
    {
        _overlay.Children.Clear();
        var width = _cameraSize.Width;
        var height = _cameraSize.Height;
        if (width <= 0 || height <= 0 || result.Width <= 0 || result.Height <= 0) return;

        var scale = Math.Max(width / result.Width, height / result.Height);
        var offsetX = (width - result.Width * scale) / 2;
        var offsetY = (height - result.Height * scale) / 2;
        foreach (var vehicle in result.Vehicles)
        {
            AddBox(Ui.ToRect(vehicle.Bounds, scale, offsetX, offsetY), Ui.VehicleBox, string.Join(" · ", vehicle.Details()));
        }
        foreach (var plate in result.Plates)
        {
            AddBox(Ui.ToRect(plate.Bounds, scale, offsetX, offsetY), Ui.PlateBox, plate.Text);
        }
    }

    private void AddBox(Rect rect, Color color, string? text)
    {
        var box = new Border
        {
            BackgroundColor = Colors.Transparent,
            Stroke = color,
            StrokeThickness = 3,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            InputTransparent = true,
        };
        AbsoluteLayout.SetLayoutBounds(box, rect);
        AbsoluteLayout.SetLayoutFlags(box, AbsoluteLayoutFlags.None);
        _overlay.Children.Add(box);
        if (!string.IsNullOrEmpty(text))
        {
            var tag = Ui.Chip(text, color, Colors.White);
            AbsoluteLayout.SetLayoutBounds(tag, new Rect(rect.X, Math.Max(0, rect.Y - 26), AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
            AbsoluteLayout.SetLayoutFlags(tag, AbsoluteLayoutFlags.None);
            _overlay.Children.Add(tag);
        }
    }
}
