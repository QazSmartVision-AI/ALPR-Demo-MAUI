using System.Runtime.InteropServices;

namespace AlprDemo.Platform;

/// <summary>
/// P/Invoke into the ALPR bridge framework (Bridge.swift, built by build-bridge.sh). Strings are UTF-8; every string
/// the bridge returns is read with <see cref="ReadAndFree"/>.
/// </summary>
internal static class IosNative
{
    private const string Bridge = "@rpath/QsvalprMauiBridge.framework/QsvalprMauiBridge";

    [DllImport(Bridge, EntryPoint = "qsvalpr_create")]
    internal static extern IntPtr Create([MarshalAs(UnmanagedType.LPUTF8Str)] string license, int threads, out IntPtr error);

    [DllImport(Bridge, EntryPoint = "qsvalpr_release")]
    internal static extern void Release(IntPtr engine);

    [DllImport(Bridge, EntryPoint = "qsvalpr_recognize")]
    internal static extern IntPtr Recognize(IntPtr engine, [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string settings, out IntPtr error);

    [DllImport(Bridge, EntryPoint = "qsvalpr_free")]
    private static extern void Free(IntPtr value);

    [DllImport(Bridge, EntryPoint = "qsvalpr_camera_create")]
    internal static extern IntPtr CreateCamera(IntPtr engine);

    [DllImport(Bridge, EntryPoint = "qsvalpr_camera_view")]
    internal static extern IntPtr CameraView(IntPtr camera);

    [DllImport(Bridge, EntryPoint = "qsvalpr_camera_start")]
    internal static extern void StartCamera(IntPtr camera, [MarshalAs(UnmanagedType.LPUTF8Str)] string settings);

    [DllImport(Bridge, EntryPoint = "qsvalpr_camera_lens")]
    internal static extern void CameraLens(IntPtr camera, int front);

    [DllImport(Bridge, EntryPoint = "qsvalpr_camera_frame")]
    internal static extern IntPtr CameraFrame(IntPtr camera);

    [DllImport(Bridge, EntryPoint = "qsvalpr_camera_close")]
    internal static extern void CloseCamera(IntPtr camera);

    [DllImport(Bridge, EntryPoint = "qsvalpr_set_landscape")]
    internal static extern void SetLandscape(int landscape);

    /// <summary>Reads a bridge string and frees it. Null when the bridge returned nothing.</summary>
    internal static string? ReadAndFree(IntPtr value)
    {
        if (value == IntPtr.Zero) return null;
        try { return Marshal.PtrToStringUTF8(value); }
        finally { Free(value); }
    }

    /// <summary>Reads the error the bridge set, if any, and frees it.</summary>
    internal static string? ReadError(IntPtr error) => ReadAndFree(error);
}
