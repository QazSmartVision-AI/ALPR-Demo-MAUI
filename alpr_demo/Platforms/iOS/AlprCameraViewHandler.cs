using AlprDemo.Controls;
using AlprDemo.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Handlers;
using ObjCRuntime;
using UIKit;

namespace AlprDemo.Platform;

/// <summary>
/// Hosts the native live camera (the Swift bridge's preview view) for an <see cref="AlprCameraView"/>. The bridge reads
/// frames on its own queue; this handler collects the latest result about ten times a second.
/// </summary>
public sealed class AlprCameraViewHandler : ViewHandler<AlprCameraView, UIView>
{
    public static readonly IPropertyMapper<AlprCameraView, AlprCameraViewHandler> PropertyMapper =
        new PropertyMapper<AlprCameraView, AlprCameraViewHandler>(ViewMapper)
        {
            [nameof(AlprCameraView.LensFacing)] = MapLensFacing,
        };

    private readonly object _gate = new();
    private IntPtr _camera;
    private Timer? _timer;

    public AlprCameraViewHandler() : base(PropertyMapper) { }

    protected override UIView CreatePlatformView()
    {
        var service = IPlatformApplication.Current!.Services.GetRequiredService<AlprService>();
        _camera = IosNative.CreateCamera(service.IosEngine);
        if (_camera == IntPtr.Zero) throw new InvalidOperationException("The ALPR engine is not ready yet.");
        return Runtime.GetNSObject<UIView>(IosNative.CameraView(_camera))
            ?? throw new InvalidOperationException("The iOS camera preview could not be created.");
    }

    protected override void ConnectHandler(UIView platformView)
    {
        base.ConnectHandler(platformView);
        var view = VirtualView;
        if (view is null) return;
        MapLensFacing(this, view);
        lock (_gate)
        {
            if (_camera != IntPtr.Zero) IosNative.StartCamera(_camera, (view.Settings ?? new AlprSettings()).ToJson());
        }
        _timer = new Timer(_ => ReadFrame(view), null, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100));
    }

    protected override void DisconnectHandler(UIView platformView)
    {
        _timer?.Dispose();
        _timer = null;
        lock (_gate)
        {
            if (_camera != IntPtr.Zero)
            {
                IosNative.CloseCamera(_camera);
                _camera = IntPtr.Zero;
            }
        }
        base.DisconnectHandler(platformView);
    }

    private void ReadFrame(AlprCameraView view)
    {
        string? json;
        lock (_gate)
        {
            if (_camera == IntPtr.Zero) return;
            json = IosNative.ReadAndFree(IosNative.CameraFrame(_camera));
        }
        if (json is null) return;
        if (json.Contains("\"error\"", StringComparison.Ordinal))
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            view.OnError(doc.RootElement.GetProperty("error").GetString() ?? "The frame could not be read.");
            return;
        }
        view.OnResult(RecognitionResult.FromJson(json));
    }

    private static void MapLensFacing(AlprCameraViewHandler handler, AlprCameraView view)
    {
        lock (handler._gate)
        {
            if (handler._camera != IntPtr.Zero)
                IosNative.CameraLens(handler._camera, view.LensFacing == "front" ? 1 : 0);
        }
    }
}
