using AlprDemo.Controls;
using AlprDemo.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Handlers;

namespace AlprDemo.Platform;

/// <summary>Hosts the native <see cref="AlprCameraController"/> for an <see cref="AlprCameraView"/>.</summary>
public class AlprCameraViewHandler : ViewHandler<AlprCameraView, AlprCameraController>
{
    public static readonly IPropertyMapper<AlprCameraView, AlprCameraViewHandler> PropertyMapper =
        new PropertyMapper<AlprCameraView, AlprCameraViewHandler>(ViewMapper)
        {
            [nameof(AlprCameraView.LensFacing)] = MapLensFacing,
        };

    public AlprCameraViewHandler() : base(PropertyMapper) { }

    protected override AlprCameraController CreatePlatformView()
    {
        var service = IPlatformApplication.Current!.Services.GetRequiredService<AlprService>();
        return new AlprCameraController(Context!, service);
    }

    protected override void ConnectHandler(AlprCameraController platformView)
    {
        base.ConnectHandler(platformView);
        platformView.Frames += OnFrames;
        platformView.Failed += OnFailed;
        platformView.SetLensFacing(VirtualView?.LensFacing ?? "back");
        platformView.Start(VirtualView?.Settings ?? new AlprSettings());
    }

    protected override void DisconnectHandler(AlprCameraController platformView)
    {
        platformView.Frames -= OnFrames;
        platformView.Failed -= OnFailed;
        platformView.Release();
        base.DisconnectHandler(platformView);
    }

    private void OnFrames(object? sender, RecognitionResult result) => VirtualView?.OnResult(result);

    private void OnFailed(object? sender, string message) => VirtualView?.OnError(message);

    private static void MapLensFacing(AlprCameraViewHandler handler, AlprCameraView view) =>
        handler.PlatformView?.SetLensFacing(view.LensFacing);
}
