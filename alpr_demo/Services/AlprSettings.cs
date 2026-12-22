using System.Text.Json;
using Microsoft.Maui.Storage;

namespace AlprDemo.Services;

/// <summary>The recognition settings, kept on the device. They are passed to every recognition.</summary>
public sealed class AlprSettings
{
    private const string Key = "alpr-demo-settings";

    /// <summary>Vehicle detection score (0..1).</summary>
    public double Score { get; set; } = 0.5;

    /// <summary>Lowest plate reading score kept (0..1).</summary>
    public double MinRecognitionScore { get; set; } = 0.1;

    public bool Color { get; set; }
    public bool MakeModel { get; set; }
    public bool BodyStyle { get; set; }
    public bool Country { get; set; }

    /// <summary>Read plates only on vehicles.</summary>
    public bool InVehicleOnly { get; set; }

    public AlprSettings Copy() => (AlprSettings)MemberwiseClone();

    /// <summary>The settings as the JSON the bridge and the options read.</summary>
    public string ToJson() => JsonSerializer.Serialize(new
    {
        color = Color,
        makeModel = MakeModel,
        bodyStyle = BodyStyle,
        country = Country,
        inVehicleOnly = InVehicleOnly,
        score = Score,
        minRecognitionScore = MinRecognitionScore,
    });

    public static AlprSettings Load()
    {
        try
        {
            var json = Preferences.Default.Get(Key, string.Empty);
            if (json.Length > 0) return JsonSerializer.Deserialize<AlprSettings>(json) ?? new AlprSettings();
        }
        catch (JsonException)
        {
            // Unreadable settings fall back to the defaults.
        }
        return new AlprSettings();
    }

    public void Save() => Preferences.Default.Set(Key, JsonSerializer.Serialize(this));
}
