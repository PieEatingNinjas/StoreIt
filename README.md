<p align="center">
  <img src="docs/assets/storeit-logo.svg" alt="StoreIt logo" width="120" height="120">
</p>

# StoreIt

A cross-platform mobile app for storing and managing your loyalty cards, membership cards, and access codes — all in one place.

Built with **.NET 11 MAUI** for **Android** and **iOS**. StoreIt is a frontend-only,
offline app: data stays on-device in SQLite, with no remote APIs or cloud backend.

For app information and download links, visit the [StoreIt website](https://pieeatingninjas.github.io/StoreIt/).

The website, shared-card page, and privacy policy support Dutch (default) and English via
`?lang=nl` or `?lang=en`. Their text lives in `docs/index.html`, `docs/import/index.html`,
`docs/privacy/index.html`, and
`docs/assets/i18n.js`. Shared links retain their `d` payload when changing language.

Requires **Android 7.0 (API 24)** or newer and **iOS 15** or newer.

## Features

- Scan barcodes or store cards and codes manually.
- Organize cards with favorites, sorting, and color labels.
- Protect private cards with biometric authentication.
- Share individual cards between iOS and Android through the native share sheet.
- Import shared cards directly after opening a StoreIt link.
- View barcodes and copy text codes.
- Light and dark themes.
- iOS 18+: a lock screen / Control Center button that opens the app ([details](docs/ios-control.md)).

## Tech Stack

| Dependency | Purpose |
|---|---|
| [.NET 11 MAUI](https://learn.microsoft.com/en-us/dotnet/maui/) | Cross-platform UI framework |
| [CommunityToolkit.Maui](https://github.com/CommunityToolkit/Maui) | MAUI helpers and converters |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MVVM source generators |
| [DuoExtensions.Maui](https://www.nuget.org/packages/DuoExtensions.Maui) | Platform-aware toolbar item behavior |
| [sqlite-net-pcl](https://github.com/praeclarum/sqlite-net) | Local SQLite database |
| [ZXing.Net.Maui](https://github.com/Redth/ZXing.Net.Maui) | Barcode scanning and generation |
| [Plugin.Maui.Biometric](https://github.com/oscoreio/Maui.Biometric) | Biometric authentication |
| [Plugin.Maui.BottomSheet](https://github.com/lucacivale/Maui.BottomSheet) | Native card-detail bottom sheets on iOS and Android |
| [Polyglot.Maui](https://www.nuget.org/packages/Polyglot.Maui) | Persisted app language and localization infrastructure |

## Architecture

- **MVVM:** XAML views with compiled bindings; observable state and commands use CommunityToolkit.Mvvm.
- **Core:** Models, ViewModels, and service contracts live in the MAUI-independent [StoreIt.Core](src/StoreIt.Core/).
- **Dependency injection:** ViewModels, services, and navigation are registered in [MauiProgram.cs](src/StoreIt.Maui/MauiProgram.cs).
- **Local persistence:** [StoreIt.Persistence](src/StoreIt.Persistence/) implements SQLite storage independently of MAUI. The app supplies the on-device database path; platform services handle biometrics and device behavior.
- **Sharing core:** A platform-independent [StoreIt.Sharing](src/StoreIt.Sharing) library validates, compresses, imports, and version-checks shared card payloads.
- **Navigation:** Shell hosts pages; native bottom sheets present card details above the overview.

Database migrations run before cards are accessed. `DatabaseVersion` records applied migration
versions; add future migrations in order in [DatabaseMigrator.cs](src/StoreIt.Persistence/DatabaseMigrator.cs),
and update the version only in the same transaction as the migration. Version 1 upgrades existing
card tables and converts legacy MAUI barcode format names to ZXing names.

On first launch with language support, a saved Polyglot choice takes precedence. Otherwise,
known preferences from older StoreIt releases select Dutch; without one, the app selects the
best supported OS app language (Dutch or English), falling back to English. The choice is saved
and can be changed in Settings; the app does not continuously follow the device language.
Older installations without a recognizable preference cannot be distinguished from new ones.
Interface labels use Polyglot, which also applies the selected language to date and number
formatting. The iOS Control Center control and App Intent are localized by iOS and follow its
language settings rather than the language selected within StoreIt.

All .NET projects use **.NET 11**. Core, persistence, and tests target `net11.0`;
the MAUI app additionally targets `net11.0-android` and `net11.0-ios27.2`.
Package versions and target frameworks are defined in each project's `.csproj`.

## Getting Started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- .NET MAUI workload:
  ```bash
  dotnet workload install maui
  ```
- Android SDK and JDK 17 for Android builds.
- A Mac with Xcode 27.2 for the current iOS target.

### Build and test

Run from the repository root:

```bash
# Android
dotnet restore src/StoreIt.Maui/StoreIt.Maui.csproj -p:StoreItTargetFramework=net11.0-android
dotnet build src/StoreIt.Maui/StoreIt.Maui.csproj -f net11.0-android --no-restore -warnaserror

# iOS simulator (macOS)
dotnet restore src/StoreIt.Maui/StoreIt.Maui.csproj -p:StoreItTargetFramework=net11.0-ios27.2 -p:RuntimeIdentifier=iossimulator-arm64
dotnet build src/StoreIt.Maui/StoreIt.Maui.csproj -f net11.0-ios27.2 -p:RuntimeIdentifier=iossimulator-arm64 --no-restore -warnaserror

# All host-side tests
dotnet test tests/StoreIt.Tests.slnx --framework net11.0 -p:StoreItTargetFramework=net11.0
```

The iOS simulator command targets Apple Silicon; use `iossimulator-x64` on Intel Macs.
Debug builds otherwise use the SDK's host-appropriate simulator architecture.
Release builds default to `ios-arm64` for physical devices.

The test solution runs xUnit ViewModel tests, real SQLite integration tests,
and headless MAUI converter/adapter tests without an emulator. All tests use
project references rather than linked production files. The MAUI tests build the
app's additional `net11.0` library target and require the MAUI SDK workload
(`maui-android` is sufficient in CI). Specify
`--framework net11.0 -p:StoreItTargetFramework=net11.0` to keep restore and
compilation scoped to the host target. Core and persistence tests can also
run individually with only the .NET SDK. Device/simulator smoke testing is still
required for platform integration. [GitHub Actions](.github/workflows/ci.yml)
builds both platforms and runs the test solution.
Sharing tests cover payload validation, version checks, and import orchestration.
Device/simulator smoke testing is required for the native share sheet and URL routing.

## Solution Structure

- [StoreIt App.slnx](src/StoreIt%20App.slnx) is the full development solution,
  containing all four production projects and all three test projects.
- [StoreIt.Tests.slnx](tests/StoreIt.Tests.slnx) is the entry point for host-side
  testing in CI and locally. It includes the test projects and their production
  dependencies; use the host-only test command above to avoid restoring device targets.

| Project | Responsibility |
|---|---|
| [StoreIt.Core](src/StoreIt.Core/) | MAUI-independent models, ViewModels, barcode helpers, and service contracts. Defines abstractions for storage, navigation, dialogs, biometrics, brightness, themes, and preferences. |
| [StoreIt.Persistence](src/StoreIt.Persistence/) | Real SQLite storage, row mapping, initialization, and schema migrations. References Core, with no MAUI dependency. |
| [StoreIt.Sharing](src/StoreIt.Sharing/) | Platform-independent sharing payload serialization and import orchestration. |
| [StoreIt.Maui](src/StoreIt.Maui/) | Android/iOS application: XAML views, controls, converters, platform services, navigation, resources, and DI composition in `MauiProgram.cs`. References Core and Persistence. |
| [StoreIt.Core.Tests](tests/StoreIt.Core.Tests/) | ViewModel behavior and edge cases, using xUnit assertions, Bogus test data, and Moq service dependencies. |
| [StoreIt.Persistence.Tests](tests/StoreIt.Persistence.Tests/) | Integration tests against real temporary SQLite databases, including CRUD and migrations. |
| [StoreIt.Maui.Tests](tests/StoreIt.Maui.Tests/) | Headless tests of production converters and barcode mapping through the MAUI app's `net11.0` library target. |

Dependencies point inward: the MAUI app supplies platform implementations of
Core's contracts, while Core knows nothing about MAUI or the SQLite implementation.
Every test project references its corresponding production project directly;
there are no linked production source files.

The native [StoreIt.iOS.Controls](src/StoreIt.iOS.Controls/) companion contains the
Swift Control Center extension and App Intents framework. It is built separately
with Xcode, not as a .NET project in the solution.

```
src/StoreIt App.slnx     # Full development solution
src/StoreIt.Core/         # MAUI-independent models, ViewModels, and contracts
src/StoreIt.Persistence/  # SQLite storage, mapping, and migrations
src/StoreIt.Sharing/      # Sharing payloads and import orchestration
src/StoreIt.iOS.Controls/ # Native Swift extension and App Intents framework
src/StoreIt.Maui/
├── Controls/         # Reusable UI controls
├── Converters/       # Binding converters
├── Misc/             # MAUI barcode-format adapter
├── Navigation/       # MAUI navigation implementations
├── Platforms/        # Android and iOS implementations
├── Resources/        # App icons, fonts, images, and styles
├── Services/         # Platform service implementations
├── Views/            # XAML pages and bottom sheets
└── WhatsNew/         # Release highlights
tests/StoreIt.Core.Tests/         # ViewModel unit tests
tests/StoreIt.Persistence.Tests/  # SQLite integration tests
tests/StoreIt.Maui.Tests/         # Headless converter and barcode adapter tests
tests/StoreIt.Tests.slnx          # All host-side tests
.github/workflows/       # CI builds, test reporting, and releases
docs/                    # GitHub Pages website
└── assets/              # Shared website and README logo
```

## Contributing

Contributions are welcome! Please read the [Contributing Guide](CONTRIBUTING.md) before submitting a pull request.

## License

This project is licensed under the [MIT License](LICENSE).
