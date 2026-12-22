using Android.Content.PM;

namespace AlprDemo.Platform;

/// <summary>Turns the app to landscape while the live camera runs, and back to automatic when it stops.</summary>
public static class ScreenOrientationLock
{
    public static void SetLandscape(bool landscape)
    {
        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity is null) return;
        activity.RequestedOrientation = landscape ? ScreenOrientation.SensorLandscape : ScreenOrientation.Unspecified;
    }
}
