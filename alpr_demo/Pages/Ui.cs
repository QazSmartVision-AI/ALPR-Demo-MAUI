using AlprDemo.Services;

namespace AlprDemo.Pages;

/// <summary>Brand colours and the small building blocks shared by the pages (as in the other ALPR demos).</summary>
internal static class Ui
{
    internal static readonly Color Navy = Color.FromArgb("#0A2A5C");
    internal static readonly Color Bright = Color.FromArgb("#2F74E0");
    internal static readonly Color PrimaryContainer = Color.FromArgb("#D8E2FF");
    internal static readonly Color SurfaceVariant = Color.FromArgb("#E0E2EC");
    internal static readonly Color Background = Color.FromArgb("#F8F9FF");
    internal static readonly Color Muted = Color.FromArgb("#5C6070");
    internal static readonly Color Green = Color.FromArgb("#1B7F3B");
    internal static readonly Color Red = Color.FromArgb("#BA1A1A");
    internal static readonly Color VehicleBox = Color.FromArgb("#2F74E0");
    internal static readonly Color PlateBox = Color.FromArgb("#FFAA00");

    internal static Brush HeaderBrush() => new LinearGradientBrush
    {
        StartPoint = new Point(0, 0),
        EndPoint = new Point(1, 1),
        GradientStops =
        {
            new GradientStop(Navy, 0),
            new GradientStop(Bright, 1),
        },
    };

    /// <summary>A card with an icon in a circle, a title and a subtitle, and a chevron (the home screen's card).</summary>
    internal static Border Card(string icon, string title, string subtitle, Action onTap)
    {
        var card = Surface(SurfaceVariant, 20, 20, new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 16,
            Children =
            {
                Circle(icon, PrimaryContainer, Navy).Column(0),
                new VerticalStackLayout
                {
                    Spacing = 2,
                    Children =
                    {
                        new Label { Text = title, FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#191C20") },
                        new Label { Text = subtitle, FontSize = 14, TextColor = Muted },
                    },
                }.Column(1),
                new Label { Text = "›", FontSize = 22, TextColor = Muted, VerticalOptions = LayoutOptions.Center }.Column(2),
            },
        });
        Tap(card, onTap);
        return card;
    }

    /// <summary>A rounded surface with padding.</summary>
    internal static Border Surface(Color background, double radius, double padding, View content) => new()
    {
        BackgroundColor = background,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = radius },
        Padding = new Thickness(padding),
        Content = content,
    };

    internal static Border Circle(string glyph, Color background, Color foreground)
    {
        return new Border
        {
            BackgroundColor = background,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 26 },
            WidthRequest = 52,
            HeightRequest = 52,
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = glyph,
                TextColor = foreground,
                FontSize = 22,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            },
        };
    }

    internal static void Tap(View view, Action action)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => action();
        view.GestureRecognizers.Add(tap);
    }

    /// <summary>A pill with a label, for the chips over the live camera and the photo results.</summary>
    internal static Border Chip(string text, Color background, Color textColor) => new()
    {
        BackgroundColor = background,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 100 },
        Padding = new Thickness(10, 4),
        Content = new Label { Text = text, TextColor = textColor, FontSize = 13, FontAttributes = FontAttributes.Bold },
    };

    internal static Label PlateLabel(string text, double size = 20) => new()
    {
        Text = text,
        FontSize = size,
        FontAttributes = FontAttributes.Bold,
        FontFamily = Monospace,
        CharacterSpacing = 1,
        TextColor = Color.FromArgb("#171B25"),
    };

    /// <summary>The monospace family for code and plate text on this platform.</summary>
    internal static string Monospace => DeviceInfo.Platform == DevicePlatform.iOS ? "Menlo" : "monospace";

    /// <summary>The image's drawn rectangle inside a view, for AspectFit images (the picture's real size is in pixels).</summary>
    internal static (double X, double Y, double W, double H) FitRect(double viewW, double viewH, double imageW, double imageH)
    {
        if (viewW <= 0 || viewH <= 0 || imageW <= 0 || imageH <= 0) return (0, 0, viewW, viewH);
        var scale = Math.Min(viewW / imageW, viewH / imageH);
        var w = imageW * scale;
        var h = imageH * scale;
        return ((viewW - w) / 2, (viewH - h) / 2, w, h);
    }

    /// <summary>The box in view units, for a frame or image drawn with the given scale and offset.</summary>
    internal static Rect ToRect(BoxModel b, double scale, double offsetX, double offsetY) => new(
        offsetX + b.Left * scale,
        offsetY + b.Top * scale,
        (b.Right - b.Left) * scale,
        (b.Bottom - b.Top) * scale);

    internal static T Column<T>(this T view, int column) where T : View
    {
        Grid.SetColumn(view, column);
        return view;
    }

    internal static void ShowError(Label label, string message)
    {
        label.Text = message;
        label.IsVisible = message.Length > 0;
    }
}
