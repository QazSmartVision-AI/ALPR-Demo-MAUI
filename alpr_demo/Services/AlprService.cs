namespace AlprDemo.Services;

#if ANDROID
using AI.Qazsmartvision.Alprsdk;
using AlprDemo.Platform;
#elif IOS
using AlprDemo.Platform;
#endif

/// <summary>
/// The one ALPR engine for the app, the recognition settings, and the photo recognition. The Android engine is the
/// AAR binding; the iOS engine is the Swift bridge. Both give the same results.
/// </summary>
public sealed class AlprService
{
    private readonly object _gate = new();
    private Task? _init;

#if ANDROID
    internal Alpr? AndroidEngine { get; private set; }
#elif IOS
    internal IntPtr IosEngine { get; private set; }
#endif

    public AlprSettings Settings { get; private set; } = AlprSettings.Load();

    /// <summary>Checks the licence and loads the models, once. Throws with the reason when the licence is not valid.</summary>
    public Task InitAsync()
    {
        lock (_gate)
        {
            _init ??= Task.Run(Initialize);
            return _init;
        }
    }

    public void UpdateSettings(AlprSettings settings)
    {
        Settings = settings;
        settings.Save();
    }

    /// <summary>Recognizes the vehicles and plates in the photo at <paramref name="path"/>.</summary>
    public Task<RecognitionResult> RecognizePhotoAsync(string path)
    {
        var settings = Settings.Copy();
        return Task.Run(() => Recognize(path, settings));
    }

    private void Initialize()
    {
        var license = Licenses.ForThisPlatform();
#if ANDROID
        try
        {
            AndroidEngine = Alpr.Create(Android.App.Application.Context, license, 4);
        }
        catch (Java.Lang.Exception e)
        {
            throw new InvalidOperationException(e.Message ?? "The licence could not be checked.", e);
        }
#elif IOS
        var handle = IosNative.Create(license, 4, out var error);
        if (handle == IntPtr.Zero)
            throw new InvalidOperationException(IosNative.ReadError(error) ?? "The licence could not be checked.");
        IosEngine = handle;
#endif
    }

    private RecognitionResult Recognize(string path, AlprSettings settings)
    {
#if ANDROID
        var engine = AndroidEngine ?? throw new InvalidOperationException("The ALPR engine is not ready yet.");
        using var bitmap = Android.Graphics.BitmapFactory.DecodeFile(path)
            ?? throw new InvalidOperationException("The image could not be read.");
        var found = engine.Recognize(bitmap, AndroidMapping.Options(settings), AndroidMapping.Thresholds(settings), null);
        return AndroidMapping.ToModel(found);
#elif IOS
        if (IosEngine == IntPtr.Zero) throw new InvalidOperationException("The ALPR engine is not ready yet.");
        var json = IosNative.ReadAndFree(IosNative.Recognize(IosEngine, path, settings.ToJson(), out var error));
        if (json is null) throw new InvalidOperationException(IosNative.ReadError(error) ?? "The image could not be read.");
        return RecognitionResult.FromJson(json);
#else
        throw new PlatformNotSupportedException();
#endif
    }
}
