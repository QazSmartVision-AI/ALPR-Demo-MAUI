using Android.Content;
using Android.Graphics;
using Android.Widget;
using AndroidX.Camera.Core;
using AndroidX.Camera.Lifecycle;
using AndroidX.Camera.View;
using AndroidX.Core.Content;
using AndroidX.Lifecycle;
using AI.Qazsmartvision.Alprsdk;
using AlprDemo.Services;
using Java.Nio;
using Java.Util.Concurrent;
using Native = AI.Qazsmartvision.Alprsdk;

namespace AlprDemo.Platform;

/// <summary>
/// Native CameraX preview and per-frame recognition. Each YUV frame goes to the SDK one at a time; frames that arrive
/// while one is read are dropped. The SDK rotates each frame upright, so the boxes match the preview.
/// </summary>
public sealed class AlprCameraController : FrameLayout, ILifecycleOwner, ImageAnalysis.IAnalyzer
{
    private readonly PreviewView _previewView;
    private readonly LifecycleRegistry _registry;
    private readonly IExecutorService _analysisExecutor;
    private readonly AlprService _service;
    private ProcessCameraProvider? _provider;
    private bool _useFront;
    private AlprSettings _settings = new();
    private volatile bool _busy;

    /// <summary>A result for each frame that was read.</summary>
    public event EventHandler<RecognitionResult>? Frames;

    /// <summary>A failure while reading a frame, or while starting the camera.</summary>
    public event EventHandler<string>? Failed;

    public AlprCameraController(Context context, AlprService service) : base(context)
    {
        _service = service;
        _previewView = new PreviewView(context)
        {
            LayoutParameters = new LayoutParams(LayoutParams.MatchParent, LayoutParams.MatchParent),
        };
        _previewView.SetScaleType(PreviewView.ScaleType.FillCenter!);
        AddView(_previewView);
        _registry = new LifecycleRegistry(this);
        _registry.HandleLifecycleEvent(AndroidX.Lifecycle.Lifecycle.Event.OnCreate!);
        _analysisExecutor = Executors.NewSingleThreadExecutor()!;
    }

    public Lifecycle Lifecycle => _registry;

    public void SetLensFacing(string facing)
    {
        _useFront = facing == "front";
        if (_provider != null) Bind();
    }

    public void Start(AlprSettings settings)
    {
        _settings = settings;
        _registry.HandleLifecycleEvent(AndroidX.Lifecycle.Lifecycle.Event.OnStart!);
        _registry.HandleLifecycleEvent(AndroidX.Lifecycle.Lifecycle.Event.OnResume!);
        var future = ProcessCameraProvider.GetInstance(Context!)!;
        future.AddListener(new Java.Lang.Runnable(() =>
        {
            try
            {
                _provider = (ProcessCameraProvider)future.Get()!;
                Bind();
            }
            catch (Java.Lang.Exception e)
            {
                Failed?.Invoke(this, e.Message ?? "The camera is not available on this device.");
            }
        }), ContextCompat.GetMainExecutor(Context!)!);
    }

    public void Release()
    {
        _registry.HandleLifecycleEvent(AndroidX.Lifecycle.Lifecycle.Event.OnDestroy!);
        _provider?.UnbindAll();
        _provider = null;
        if (!_analysisExecutor.IsShutdown) _analysisExecutor.Shutdown();
    }

    private void Bind()
    {
        var provider = _provider;
        if (provider is null) return;
        provider.UnbindAll();
        var selector = _useFront ? CameraSelector.DefaultFrontCamera : CameraSelector.DefaultBackCamera;
        var preview = new Preview.Builder().Build();
        var analysis = new ImageAnalysis.Builder()
            .SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest)
            .SetOutputImageFormat(ImageAnalysis.OutputImageFormatYuv420888)
            .Build();
        if (selector is null || preview is null || analysis is null) return;

        preview.SetSurfaceProvider(ContextCompat.GetMainExecutor(Context!)!, _previewView.SurfaceProvider);
        analysis.SetAnalyzer(_analysisExecutor, this);
        try
        {
            provider.BindToLifecycle(this, selector, new UseCase[] { preview, analysis });
        }
        catch (Java.Lang.Exception e)
        {
            Failed?.Invoke(this, e.Message ?? "The camera could not be started.");
        }
    }

    public void Analyze(IImageProxy? image)
    {
        if (image is null) return;
        if (_busy) { image.Close(); return; }
        _busy = true;
        try
        {
            var engine = _service.AndroidEngine;
            if (engine is null) return;
            var info = image.ImageInfo;
            var result = engine.RecognizeYuv420(
                ToYuvFrame(image), info!.RotationDegrees, false,
                AndroidMapping.Options(_settings), AndroidMapping.Thresholds(_settings), null);
            Frames?.Invoke(this, AndroidMapping.ToModel(result));
        }
        catch (Java.Lang.Exception e)
        {
            Failed?.Invoke(this, e.Message ?? "The frame could not be read.");
        }
        finally
        {
            image.Close();
            _busy = false;
        }
    }

    /// <summary>The Y, U and V planes of a CameraX frame, with their strides, as the SDK reads them.</summary>
    private static YuvFrame ToYuvFrame(IImageProxy image)
    {
        var planes = image.GetPlanes()!;
        var y = planes[0];
        var u = planes[1];
        var v = planes[2];
        return new YuvFrame(
            image.Width, image.Height,
            Bytes(y.Buffer!), y.RowStride, Bytes(u.Buffer!), u.RowStride, u.PixelStride,
            Bytes(v.Buffer!), v.RowStride, v.PixelStride);
    }

    private static byte[] Bytes(ByteBuffer buffer)
    {
        buffer.Rewind();
        var bytes = new byte[buffer.Remaining()];
        buffer.Get(bytes);
        return bytes;
    }
}
