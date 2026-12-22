namespace AlprDemo.Pages;

/// <summary>The steps to add the SDK and read a first result, with the calls this sample uses.</summary>
public sealed class QuickstartPage : ContentPage
{
    private static readonly (string Title, string[] Body, string? Code)[] Steps =
    {
        ("Add the binding",
            new[]
            {
                "Add the Qsvalpr.Binding project to your app. It includes the Android library and the iOS framework (the bridge and the XCFramework).",
                "Put your license in the app. It is checked when the engine is created, for this app's application ID (Android) or bundle identifier (iOS).",
            },
            "<ProjectReference Include=\"..\\Qsvalpr.Binding\\Qsvalpr.Binding.csproj\" />"),
        ("Recognize a photo",
            new[] { "Create one engine and reuse it. Recognition runs off the UI thread." },
            "await alpr.InitAsync();                          // checks the licence, loads the models\n" +
            "var result = await alpr.RecognizePhotoAsync(path);\n\n" +
            "foreach (var plate in result.Plates)\n" +
            "    Console.WriteLine($\"{plate.Text} {plate.Country ?? \"-\"}\");"),
        ("Choose what to read",
            new[] { "Detection and plate reading always run. The vehicle and plate details are optional." },
            "alpr.UpdateSettings(new AlprSettings\n{\n    Color = true,\n    MakeModel = true,\n    InVehicleOnly = true,\n});"),
        ("Live camera",
            new[] { "The live camera shows the back camera in landscape and reports each frame through ResultReceived. The frames stay on the device." },
            "<controls:AlprCameraView ResultReceived=\"OnResult\" ErrorReceived=\"OnError\" />"),
        ("Thresholds and region",
            new[]
            {
                "Score (default 0.5): minimum detection score. Higher finds fewer objects.",
                "MinRecognitionScore (0.1): plates with a lower reading score are dropped.",
                "Region: recognize only part of the image. Its four values are fractions (0 to 1) of the width and height.",
            },
            "var part = new AlprRegion(0.2f, 0.4f, 0.8f, 1.0f);   // left, top, right, bottom"),
        ("Troubleshooting",
            new[]
            {
                "License error: the licence is missing, is for another application ID or bundle identifier, or has expired. The message says which.",
                "The live camera is blank: allow the camera for the app, and use a device.",
                "No plates found: lower the score, or use a photo where the plate is larger.",
            },
            null),
    };

    public QuickstartPage()
    {
        Title = "Quickstart";
        BackgroundColor = Ui.Background;

        var stack = new VerticalStackLayout { Padding = new Thickness(20, 16, 20, 24), Spacing = 14 };
        stack.Children.Add(new Label
        {
            Text = "Read vehicles and license plates on the device, in a photo or a camera frame.",
            FontSize = 15,
            TextColor = Ui.Muted,
        });

        for (var i = 0; i < Steps.Length; i++)
        {
            var (title, body, code) = Steps[i];
            var content = new VerticalStackLayout { Spacing = 8 };
            content.Children.Add(new Grid
            {
                ColumnSpacing = 10,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
                Children =
                {
                    Ui.Circle((i + 1).ToString(), Ui.Bright, Colors.White).Column(0),
                    new Label { Text = title, FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#161A24"), VerticalOptions = LayoutOptions.Center }.Column(1),
                },
            });
            foreach (var line in body)
            {
                content.Children.Add(new Label { Text = line, FontSize = 14, TextColor = Color.FromArgb("#161A24"), LineHeight = 1.4 });
            }
            if (code is not null)
            {
                content.Children.Add(Ui.Surface(Colors.White, 10, 12, new ScrollView
                {
                    Orientation = ScrollOrientation.Horizontal,
                    Content = new Label { Text = code, FontFamily = Ui.Monospace, FontSize = 13, TextColor = Color.FromArgb("#161A24") },
                }));
            }
            stack.Children.Add(Ui.Surface(Ui.SurfaceVariant, 16, 16, content));
        }

        Content = new ScrollView { Content = stack };
    }
}
