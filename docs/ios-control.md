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
2. The control runs `OpenStoreItIntent` in the extension, which returns an `OpenURLIntent` for `storeit://open`.
3. iOS asks the user to unlock the device (Face ID / passcode) and opens StoreIt, which registers the
   `storeit` URL scheme in its `Info.plist`.

No data is shared between the app and the extension: no App Group, no database access, no card data on
the lock screen. This fits the privacy-first approach of StoreIt.

## Components

| Path | Purpose |
|---|---|
| `src/StoreIt.iOS.Controls/StoreItControls/StoreItControlsBundle.swift` | Entry point (`@main`) of the extension |
| `src/StoreIt.iOS.Controls/StoreItControls/OpenStoreItControl.swift` | The `ControlWidget`: a `ControlWidgetButton` with name, icon and action |
| `src/StoreIt.iOS.Controls/StoreItControls/OpenStoreItIntent.swift` | The `AppIntent` that opens the app via the URL scheme |
| `src/StoreIt.iOS.Controls/StoreItControls/Assets.xcassets/StoreItGlyph.imageset` | Monochrome icon as a custom SF Symbol (`.symbolset`) |
| `src/StoreIt.iOS.Controls/project.yml` | [XcodeGen](https://github.com/yonaskolb/XcodeGen) spec; the `.xcodeproj` is generated, not committed |
| `.github/scripts/build-ios-controls.sh` | Builds the unsigned `.appex` with `xcodebuild` |
| `src/StoreIt.Maui/StoreIt.Maui.csproj` | `AdditionalAppExtensions` embeds the `.appex` in the MAUI app |

### The icon

Controls are rendered by iOS in a single colour, so the icon must be a template image: only the
shape (alpha) counts, colours are ignored. The glyph is derived from the geometry of
`src/StoreIt.Maui/Resources/AppIcon/storeit-icon.svg`: the front card (with the barcode and text lines
cut out) and the outline of the two tilted cards behind it, separated by a gap. Controls only render **SF Symbols**: `Label(image:)` must point to a custom symbol (`.symbolset`). A normal image
set (SVG or PNG) compiled fine but showed up as a dashed "?" placeholder in the control. The symbol is a
single-weight (Regular-S) template with thicker strokes and fewer barcode bars than the app icon, because
the icon is shown very small.

## How the Swift extension ends up in a .NET MAUI app

.NET MAUI cannot build SwiftUI/WidgetKit extensions, so the build has two steps:

1. `build-ios-controls.sh` generates the Xcode project with XcodeGen and runs `xcodebuild`
   (code signing disabled) to produce `StoreItControls.appex`. The script stamps the app's
   `ApplicationDisplayVersion` / `ApplicationVersion` on the extension; App Store Connect expects
   them to match.
2. `dotnet publish ... /p:IOSControlsPath=<folder with the .appex>` makes the MAUI iOS targets
   copy the `.appex` into `StoreIt.app/PlugIns/` (the `AdditionalAppExtensions` item) and sign it with
   the same key as the app. When `IOSControlsPath` is not set (local builds, CI compile checks) the
   extension is not embedded.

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
- An `AppIntent` with `openAppWhenRun` did nothing when tapped (it must also be compiled into the app target),
  and without any custom intent Xcode generates no `Metadata.appintents`. Returning `OpensIntent` from an
  extension-only intent avoids both.
- Not yet verified on a device; the Linux dev container cannot build iOS targets.
