# Android Quick Settings tile: "Open StoreIt"

StoreIt ships a Quick Settings tile that opens the app. It is the Android counterpart of the
[iOS Control](ios-control.md). The user adds it once through Quick Settings (swipe down, pencil/edit icon,
drag **StoreIt** into the grid); after that it is one swipe and one tap away, also from the lock screen
(Android asks to unlock before opening the app).

Android does not allow third-party apps to put a shortcut in the lock screen corners the way iOS 18 does,
so the tile is the closest equivalent.

## Why this is simple in .NET MAUI

Unlike the iOS Control, no native code or extra build step is needed. A tile is a `TileService`, an ordinary
Android service that can be written in C#. The `[Service]` and `[IntentFilter]` attributes generate the manifest entry.

| Path | Purpose |
|---|---|
| `src/StoreIt.Maui/Platforms/Android/OpenStoreItTileService.cs` | The `TileService`: sets the tile state and opens `MainActivity` on click |
| `src/StoreIt.Maui/Platforms/Android/Resources/drawable/ic_qs_storeit.xml` | Monochrome vector icon (same geometry as the iOS control symbol) |

## Details

- Requires the `android.permission.BIND_QUICK_SETTINGS_TILE` permission on the service, and an intent filter for
  `android.service.quicksettings.action.QS_TILE`. Both are set through attributes on the class.
- `TileService` exists since Android 7 (API 24), the app's minimum, so no version checks are needed to register it.
- On click the tile calls `StartActivityAndCollapse`. From Android 14 (API 34) the `Intent` overload is deprecated
  and a `PendingIntent` is required; the service uses the right one per API level.
- The tile state is `Inactive`, which renders it as a plain button rather than a toggle that looks "on".
- The icon must be a single-colour vector; Android tints it.
- The tile does not share data with the app and shows no card information.

## Testing

Build and install a debug build on an emulator or device, then open Quick Settings, tap the edit icon, and drag
**StoreIt** into the active tiles. Tap it: the notification shade collapses and StoreIt opens.
