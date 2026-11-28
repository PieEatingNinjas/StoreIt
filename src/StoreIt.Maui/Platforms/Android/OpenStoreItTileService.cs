using Android.App;
using Android.Content;
using Android.Service.QuickSettings;

namespace StoreIt.Maui;

/// <summary>
/// Quick Settings tile that simply opens StoreIt. The user adds it via the Quick Settings edit screen.
/// On a locked device Android asks to unlock first.
/// </summary>
[Service(Exported = true, Label = "StoreIt", Icon = "@drawable/ic_qs_storeit",
    Permission = "android.permission.BIND_QUICK_SETTINGS_TILE")]
[IntentFilter(["android.service.quicksettings.action.QS_TILE"])]
public class OpenStoreItTileService : TileService
{
    public override void OnStartListening()
    {
        base.OnStartListening();

        if (QsTile is { } tile)
        {
            tile.State = TileState.Inactive;
            tile.UpdateTile();
        }
    }

    public override void OnClick()
    {
        base.OnClick();

        var intent = new Intent(this, typeof(MainActivity))
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);

        if (OperatingSystem.IsAndroidVersionAtLeast(34))
        {
            // The Intent overload is deprecated from Android 14 because background activity launches need a PendingIntent.
            var pendingIntent = PendingIntent.GetActivity(this, 0, intent,
                PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)
                ?? throw new InvalidOperationException("Could not create a PendingIntent for MainActivity.");
            StartActivityAndCollapse(pendingIntent);
        }
        else
        {
#pragma warning disable CA1422 // Only reached below Android 14, where this overload is the supported one.
            StartActivityAndCollapse(intent);
#pragma warning restore CA1422
        }
    }
}
