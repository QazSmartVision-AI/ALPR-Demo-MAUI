using UIKit;

namespace AlprDemo.Platform;

/// <summary>
/// Turns the app to landscape while the live camera runs, and back to portrait when it stops. The app delegate reports
/// the allowed orientations; the bridge asks the window scene to turn the app.
/// </summary>
public static class ScreenOrientationLock
{
    public static void SetLandscape(bool landscape)
    {
        AppDelegate.AllowedOrientations = landscape ? UIInterfaceOrientationMask.Landscape : UIInterfaceOrientationMask.Portrait;
        IosNative.SetLandscape(landscape ? 1 : 0);
        MainThread.BeginInvokeOnMainThread(() => UIViewController.AttemptRotationToDeviceOrientation());
    }
}
