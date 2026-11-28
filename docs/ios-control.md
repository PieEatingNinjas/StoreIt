# iOS Control: "Open StoreIt" on the lock screen and in Control Center

StoreIt ships a small iOS 18 **Control**: a button that opens the app. Users can put it in the
bottom corners of the lock screen (where the flashlight and camera buttons live), in Control Center,
or on the Action Button.

On iOS 17 and older nothing changes: the app still supports iOS 15+, the extension is simply ignored.

## Controls vs. widgets

| | Control | Widget |
|---|---|---|
| Looks like | Round button (flashlight style) | Tile above/below the clock or on the home screen |
| Locations | Lock screen corners, Control Center, Action Button | Lock screen, home screen |
| Minimum iOS | 18 | 16 (lock screen) |
| Tap | Runs an App Intent (here: open the app) | Opens the app |

We want the flashlight-style button, so this is a Control.

## What happens when the user taps it

1. The user taps the StoreIt button on the lock screen.
2. The control runs `OpenStoreItIntent`. The intent has `openAppWhenRun = true`, so iOS asks the user to unlock
   the device (Face ID / passcode) and launches StoreIt in the foreground. The intent runs inside the app
   process and does nothing else; the app just opens.

No data is shared between the app and the extension: no App Group, no database access, no card data on
the lock screen. This fits the privacy-first approach of StoreIt.

## Components

| Path | Purpose |
|---|---|
| `src/StoreIt.iOS.Controls/StoreItControls/StoreItControlsBundle.swift` | Entry point (`@main`) of the extension |
| `src/StoreIt.iOS.Controls/StoreItControls/OpenStoreItControl.swift` | The `ControlWidget`: a `ControlWidgetButton` with name, icon and action |
| `src/StoreIt.iOS.Controls/StoreItControls/StoreItControlsPackage.swift` | `AppIntentsPackage` that pulls in the intents of the framework |
| `src/StoreIt.iOS.Controls/StoreItIntents/OpenStoreItIntent.swift` | The `AppIntent` (`openAppWhenRun = true`), in a framework shared by app and extension |
| `src/StoreIt.iOS.Controls/StoreItIntents/StoreItIntentsPackage.swift` | `AppIntentsPackage` of the framework |
| `src/StoreIt.iOS.Controls/StoreItControls/Assets.xcassets/StoreItGlyph.imageset` | Monochrome icon as a custom SF Symbol (`.symbolset`) |
| `src/StoreIt.iOS.Controls/project.yml` | [XcodeGen](https://github.com/yonaskolb/XcodeGen) spec; the `.xcodeproj` is generated, not committed |
| `.github/scripts/build-ios-controls.sh` | Builds the unsigned `.appex` with `xcodebuild` |
| `src/StoreIt.Maui/StoreIt.Maui.csproj` | `AdditionalAppExtensions` embeds the `.appex`, a `NativeReference` embeds the framework, and a target copies `Metadata.appintents` into the app |

### The icon

Controls are rendered by iOS in a single colour, so the icon must be a template image: only the
shape (alpha) counts, colours are ignored. The glyph is derived from the geometry of
`src/StoreIt.Maui/Resources/AppIcon/storeit-icon.svg`: the front card (with the barcode and text lines
cut out) and the outline of the two tilted cards behind it, separated by a gap. Controls only render **SF Symbols**: `Label(image:)` must point to a custom symbol (`.symbolset`). A normal image
set (SVG or PNG) compiled fine but showed up as a dashed "?" placeholder in the control. The symbol is a
single-weight (Regular-S) template with thicker strokes and fewer barcode bars than the app icon, because
the icon is shown very small.

## Why the intent lives in a framework

The obvious design is an `AppIntent` inside the widget extension. That does **not** work for opening the app:

- With `openAppWhenRun = true` iOS logs `openAppWhenRun is not supported in extensions` and the tap does nothing
  (`Failed to perform control ... LNContextErrorDomain Code=2001`).
- Returning `OpenURLIntent` for a custom URL scheme from an extension-only intent runs `perform()` without
  error, but iOS never opens the URL (the log only says `Prepared url to URL(nil)`). The same happened on a
  real device via TestFlight, so it is not a simulator quirk.

iOS only honours `openAppWhenRun` for intents that are part of the **app** itself. In a normal Xcode project
you would add the intent file to both targets. A .NET MAUI app has no Swift targets, so we do the equivalent:

1. The intent goes into a small dynamic Swift framework, `StoreItIntents`, together with an `AppIntentsPackage`.
2. The extension links that framework (and lists its package in its own `AppIntentsPackage`).
3. The MAUI app embeds the same framework as a `NativeReference`.
4. The app bundle must contain `Metadata.appintents`, the index iOS uses to discover intents. Xcode generates it
   for the app target; MSBuild does not, so the build script takes the one Xcode generated for the framework
   and a custom MSBuild target copies it to the root of the `.app`.

This approach follows [Redth's MAUI App Intents sample](https://github.com/Redth/Maui.Apple.PlatformFeature.Samples/tree/main/AppIntents),
simplified because the intent needs no C# bridge. Without this metadata in the app, iOS does not see the intent as the app's.

## How the Swift code ends up in a .NET MAUI app

.NET MAUI cannot build SwiftUI/WidgetKit extensions, so the build has two steps:

1. `build-ios-controls.sh` generates the Xcode project with XcodeGen and runs `xcodebuild`
   (code signing disabled). Output in the output folder: `StoreItControls.appex`, `StoreItIntents.framework`
   and `Metadata.appintents`. The script stamps the app's `ApplicationDisplayVersion` / `ApplicationVersion`
   on the extension; App Store Connect expects them to match.
2. `dotnet publish ... /p:IOSControlsPath=<that folder>` makes the MAUI iOS targets
   - copy the `.appex` into `StoreIt.app/PlugIns/` (the `AdditionalAppExtensions` item),
   - embed `StoreItIntents.framework` in `StoreIt.app/Frameworks/` (the `NativeReference` item),
   - copy `Metadata.appintents` to the root of the app bundle (the `CopyAppIntentsMetadata` target),
   - and sign all of it with the same key as the app.

   When `IOSControlsPath` is not set (local builds, CI compile checks) none of this is added.

Details worth knowing:

- The framework has the app's deployment target (iOS 15) and weak-links `AppIntents`, with its types marked
  `@available(iOS 18.0, *)`. A framework that required iOS 18 would stop the app from launching on iOS 15-17.
- The extension does not embed the framework; it finds the app's copy via `@rpath` (`../../Frameworks`).
- `SmartLink` is off for the `NativeReference` so the linker does not strip the framework.

## One-time setup in the Apple Developer portal

1. Register an App ID `be.bullit.storeit.controls` (no extra capabilities needed).
2. Create an **App Store** provisioning profile for it, using the same distribution certificate as the app.
3. Store the profile base64-encoded as GitHub secret `IOS_CONTROLS_PROVISIONING_PROFILE_BASE64`
   (`base64 -i StoreItControls.mobileprovision | pbcopy`).

The release workflow embeds that profile in the `.appex` and derives the entitlements from it.

## Testing

Requires a Mac and an iOS 18+ device or simulator.

```bash
# Simulator (iOS 18+); find the UDID with: xcrun simctl list devices available
SDK=iphonesimulator .github/scripts/build-ios-controls.sh
dotnet build src/StoreIt.Maui/StoreIt.Maui.csproj -f net11.0-ios27.2 -r iossimulator-arm64 \
  -t:Run -p:_DeviceName=:v2:udid=<UDID> -p:IOSControlsPath="$PWD/artifacts/ios-controls"
```

For a physical device use the default `SDK=iphoneos` and `-r ios-arm64` (with signing).

Then long-press the lock screen, tap **Customize**, tap a bottom button, and pick **StoreIt**.

## Known limitations

- iOS 18+ only.
- The app now contains Swift code (the framework) and a hand-copied `Metadata.appintents`. If a future SDK
  changes where Xcode places that metadata, the build script falls back to the one in the extension and fails
  loudly if it finds none.
- Tapping always asks the user to unlock the device first.
- Verified on the simulator and on a physical device via the release workflow and TestFlight. The Linux dev container cannot build iOS targets.

## Debugging tips

- Tap the control and read the log on the simulator:
  `xcrun simctl spawn <UDID> log show --last 10s --style compact > /tmp/tap.log`, then
  `grep -A3 "Failed to perform control" /tmp/tap.log`. That line names the real reason.
- Check the bundle: `ls StoreIt.app/Frameworks StoreIt.app/Metadata.appintents StoreIt.app/PlugIns`.
- Controls ignore taps in the add-control gallery; add the control first.
