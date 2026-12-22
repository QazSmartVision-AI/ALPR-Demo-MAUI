using System.Text.Json;

namespace AlprDemo.Services;

/// <summary>A box in the pixels of the image or frame that the result describes.</summary>
public sealed class BoxModel
{
    public int Left { get; init; }
    public int Top { get; init; }
    public int Right { get; init; }
    public int Bottom { get; init; }
}

/// <summary>A classification: colour, make and model, or body style.</summary>
public sealed class LabelModel
{
    public string Label { get; init; } = "";
    public double Score { get; init; }
    public string? Make { get; init; }
    public string? Model { get; init; }
}

public sealed class VehicleModel
{
    public BoxModel Bounds { get; init; } = new();
    public double Score { get; init; }
    public LabelModel? Color { get; init; }
    public LabelModel? MakeModel { get; init; }
    public LabelModel? BodyStyle { get; init; }

    /// <summary>The details that were switched on in Settings, as short texts.</summary>
    public IEnumerable<string> Details()
    {
        if (Color is not null) yield return Color.Label;
        if (MakeModel is not null)
        {
            var name = string.Join(' ', new[] { MakeModel.Make, MakeModel.Model }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (name.Length > 0) yield return name;
        }
        if (BodyStyle is not null) yield return BodyStyle.Label;
    }
}

public sealed class PlateModel
{
    public BoxModel Bounds { get; init; } = new();
    public double Score { get; init; }
    public string Text { get; init; } = "";
    public double RecognitionScore { get; init; }
    public bool NeedsReview { get; init; }
    public string? Country { get; init; }
    public string? Region { get; init; }
}

/// <summary>One recognition result: the image or frame size, the vehicles and the plates.</summary>
public sealed class RecognitionResult
{
    public int Width { get; init; }
    public int Height { get; init; }
    public long ProcessingMs { get; init; }
    public List<VehicleModel> Vehicles { get; init; } = new();
    public List<PlateModel> Plates { get; init; } = new();

    /// <summary>Reads the JSON the iOS bridge returns (the same keys as the Android and Cordova plugins).</summary>
    public static RecognitionResult FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new RecognitionResult
        {
            Width = root.GetProperty("width").GetInt32(),
            Height = root.GetProperty("height").GetInt32(),
            ProcessingMs = root.GetProperty("processingMs").GetInt64(),
            Vehicles = root.GetProperty("vehicles").EnumerateArray().Select(v => new VehicleModel
            {
                Bounds = Box(v.GetProperty("bounds")),
                Score = v.GetProperty("score").GetDouble(),
                Color = Label(v.GetProperty("color")),
                MakeModel = Label(v.GetProperty("makeModel")),
                BodyStyle = Label(v.GetProperty("bodyStyle")),
            }).ToList(),
            Plates = root.GetProperty("plates").EnumerateArray().Select(p => new PlateModel
            {
                Bounds = Box(p.GetProperty("bounds")),
                Score = p.GetProperty("score").GetDouble(),
                Text = p.GetProperty("text").GetString() ?? "",
                RecognitionScore = p.GetProperty("recognitionScore").GetDouble(),
                NeedsReview = p.GetProperty("needsReview").GetBoolean(),
                Country = Text(p, "country"),
                Region = Text(p, "region"),
            }).ToList(),
        };
    }

    private static BoxModel Box(JsonElement b) => new()
    {
        Left = b.GetProperty("left").GetInt32(),
        Top = b.GetProperty("top").GetInt32(),
        Right = b.GetProperty("right").GetInt32(),
        Bottom = b.GetProperty("bottom").GetInt32(),
    };

    private static LabelModel? Label(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : new LabelModel
    {
        Label = e.GetProperty("label").GetString() ?? "",
        Score = e.GetProperty("score").GetDouble(),
        Make = Text(e, "make"),
        Model = Text(e, "model"),
    };

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
