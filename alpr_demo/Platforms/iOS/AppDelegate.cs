using Foundation;
using ObjCRuntime;
using UIKit;

namespace AlprDemo;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    /// <summary>The orientations the app allows right now: portrait, or landscape while the live camera runs.</summary>
    public static UIInterfaceOrientationMask AllowedOrientations { get; set; } = UIInterfaceOrientationMask.Portrait;

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    [Export("application:supportedInterfaceOrientationsForWindow:")]
    public UIInterfaceOrientationMask GetSupportedInterfaceOrientations(UIApplication application, UIWindow? forWindow) =>
        AllowedOrientations;
}
