using AI.Qazsmartvision.Alprsdk;
using AlprDemo.Services;
using Native = AI.Qazsmartvision.Alprsdk;

namespace AlprDemo.Platform;

/// <summary>Converts the settings and the SDK's results to and from the app's models.</summary>
internal static class AndroidMapping
{
    internal static AlprOptions Options(AlprSettings s) => new(
        s.Color, s.MakeModel, s.BodyStyle, s.Country,
        s.InVehicleOnly ? PlateScope.InVehicle! : PlateScope.Any!);

    internal static AlprThresholds Thresholds(AlprSettings s) =>
        new((float)s.Score, 0.5f, s.MinRecognitionScore);

    internal static RecognitionResult ToModel(Native.AlprResult r) => new()
    {
        Width = r.Width,
        Height = r.Height,
        ProcessingMs = r.ProcessingMs,
        Vehicles = r.Vehicles.Select(Vehicle).ToList(),
        Plates = r.Plates.Select(Plate).ToList(),
    };

    private static VehicleModel Vehicle(Native.Vehicle v) => new()
    {
        Bounds = Box(v.Bounds),
        Score = v.Score,
        Color = Label(v.Color),
        MakeModel = Label(v.MakeModel),
        BodyStyle = Label(v.BodyStyle),
    };

    private static PlateModel Plate(Native.Plate p) => new()
    {
        Bounds = Box(p.Bounds),
        Score = p.Score,
        Text = p.Text,
        RecognitionScore = p.RecognitionScore,
        NeedsReview = p.NeedsReview,
        Country = p.Country,
        Region = p.Region,
    };

    private static BoxModel Box(Native.Box b) => new()
    {
        Left = b.Left,
        Top = b.Top,
        Right = b.Right,
        Bottom = b.Bottom,
    };

    private static LabelModel? Label(Native.Classification? c) => c is null ? null : new LabelModel
    {
        Label = c.Label,
        Score = c.Score,
        Make = c.Make,
        Model = c.Model,
    };
}
