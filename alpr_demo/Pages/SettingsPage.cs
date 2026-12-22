using AlprDemo.Services;

namespace AlprDemo.Pages;

/// <summary>The recognition settings: thresholds, and which vehicle and plate details to read.</summary>
public sealed class SettingsPage : ContentPage
{
    private readonly AlprService _service = IPlatformApplication.Current!.Services.GetRequiredService<AlprService>();
    private readonly Label _score;
    private readonly Label _minimum;

    public SettingsPage()
    {
        Title = "Settings";
        BackgroundColor = Ui.Background;
        var s = _service.Settings;

        _score = new Label { Text = $"{s.Score:0.00}", TextColor = Ui.Muted, VerticalOptions = LayoutOptions.Center };
        _minimum = new Label { Text = $"{s.MinRecognitionScore:0.00}", TextColor = Ui.Muted, VerticalOptions = LayoutOptions.Center };
        var scoreSlider = new Slider { Minimum = 0.1, Maximum = 0.95, Value = s.Score };
        scoreSlider.ValueChanged += (_, e) =>
        {
            var value = Math.Round(e.NewValue / 0.05) * 0.05;
            _score.Text = $"{value:0.00}";
            Update(c => c.Score = value);
        };
        var minimumSlider = new Slider { Minimum = 0, Maximum = 0.9, Value = s.MinRecognitionScore };
        minimumSlider.ValueChanged += (_, e) =>
        {
            var value = Math.Round(e.NewValue / 0.05) * 0.05;
            _minimum.Text = $"{value:0.00}";
            Update(c => c.MinRecognitionScore = value);
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    Section("Detection"),
                    Group(
                        Row("Vehicle score threshold", "Vehicles below this score are dropped", _score),
                        scoreSlider,
                        Row("Minimum plate reading score", "Plates read below this score are dropped", _minimum),
                        minimumSlider,
                        Toggle("Plates on vehicles only", s.InVehicleOnly, v => Update(c => c.InVehicleOnly = v))),
                    Section("Also report"),
                    Group(
                        Toggle("Vehicle color", s.Color, v => Update(c => c.Color = v)),
                        Toggle("Make and model", s.MakeModel, v => Update(c => c.MakeModel = v)),
                        Toggle("Body style", s.BodyStyle, v => Update(c => c.BodyStyle = v)),
                        Toggle("Plate country", s.Country, v => Update(c => c.Country = v))),
                },
            },
        };
    }

    private void Update(Action<AlprSettings> change)
    {
        var copy = _service.Settings.Copy();
        change(copy);
        _service.UpdateSettings(copy);
    }

    private static Label Section(string text) => new()
    {
        Text = text,
        FontSize = 15,
        FontAttributes = FontAttributes.Bold,
        TextColor = Ui.Muted,
        Margin = new Thickness(4, 8, 0, 0),
    };

    private static Border Group(params View[] rows)
    {
        var stack = new VerticalStackLayout { Spacing = 10 };
        foreach (var row in rows) stack.Children.Add(row);
        return Ui.Surface(Colors.White, 16, 14, stack);
    }

    private static Grid Row(string title, string subtitle, Label value)
    {
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grid.Children.Add(new VerticalStackLayout
        {
            Children =
            {
                new Label { Text = title, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#191C20") },
                new Label { Text = subtitle, FontSize = 13, TextColor = Ui.Muted },
            },
        });
        grid.Children.Add(value);
        Grid.SetColumn(value, 1);
        return grid;
    }

    private static Grid Toggle(string text, bool on, Action<bool> changed)
    {
        var toggle = new Switch { IsToggled = on, VerticalOptions = LayoutOptions.Center };
        toggle.Toggled += (_, e) => changed(e.Value);
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grid.Children.Add(new Label { Text = text, FontSize = 16, TextColor = Color.FromArgb("#191C20"), VerticalOptions = LayoutOptions.Center });
        grid.Children.Add(toggle);
        Grid.SetColumn(toggle, 1);
        return grid;
    }
}
