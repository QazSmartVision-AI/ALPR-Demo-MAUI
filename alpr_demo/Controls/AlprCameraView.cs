using AlprDemo.Services;

namespace AlprDemo.Controls;

/// <summary>
/// The live camera. The native preview fills the view; the page draws the boxes over it. Each frame's result is raised
/// through <see cref="ResultReceived"/>, and failures through <see cref="ErrorReceived"/>.
/// </summary>
public sealed class AlprCameraView : View
{
    public static readonly BindableProperty LensFacingProperty =
        BindableProperty.Create(nameof(LensFacing), typeof(string), typeof(AlprCameraView), "back");

    /// <summary>"back" (the default) or "front".</summary>
    public string LensFacing
    {
        get => (string)GetValue(LensFacingProperty);
        set => SetValue(LensFacingProperty, value);
    }

    /// <summary>The settings the camera reads frames with. Set them before the view is shown.</summary>
    public AlprSettings Settings { get; set; } = new();

    public event EventHandler<RecognitionResult>? ResultReceived;
    public event EventHandler<string>? ErrorReceived;

    internal void OnResult(RecognitionResult result) => ResultReceived?.Invoke(this, result);

    internal void OnError(string message) => ErrorReceived?.Invoke(this, message);
}
