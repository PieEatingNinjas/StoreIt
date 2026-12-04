using Foundation;
using UIKit;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace StoreIt.Maui;

[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
    public override void WillConnect(
        UIScene scene,
        UISceneSession session,
        UISceneConnectionOptions connectionOptions)
    {
        base.WillConnect(scene, session, connectionOptions);
        foreach (var activity in connectionOptions.UserActivities ?? [])
        {
            HandleIncomingActivity(activity);
        }
    }

    public override bool ContinueUserActivity(UIScene scene, NSUserActivity userActivity)
    {
        var handled = base.ContinueUserActivity(scene, userActivity);
        return HandleIncomingActivity(userActivity) || handled;
    }

    private static bool HandleIncomingActivity(NSUserActivity activity)
    {
        if (activity.ActivityType != NSUserActivityType.BrowsingWeb ||
            activity.WebPageUrl?.AbsoluteString is not { } value ||
            !Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var application = MauiApplication.Current
            ?? throw new InvalidOperationException("The MAUI application is unavailable for the incoming link.");
        application.SendOnAppLinkRequestReceived(uri);
        return true;
    }
}
