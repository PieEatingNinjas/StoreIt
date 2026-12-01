# Contributing to StoreIt

Thank you for considering contributing to StoreIt! 🎉

## How to Contribute

### Reporting Bugs

Before opening a bug report, please check the [existing issues](../../issues) to avoid duplicates.

When reporting a bug, include:
- A clear title and description
- Steps to reproduce the issue
- Expected vs. actual behavior
- Device model and OS version
- App version (visible in **Settings → About**)

### Suggesting Features

Open an [issue](../../issues/new) with the label `enhancement` and describe:
- The problem your feature would solve
- A proposed solution or behavior
- Any alternatives you considered

### Submitting a Pull Request

1. **Fork** the repository and create a branch from `main`:
   ```bash
   git checkout -b feature/my-feature
   ```

2. **Make your changes** — keep commits focused and atomic.

3. **Build and test** your changes before submitting:
   ```bash
   dotnet build src/StoreIt.Maui/StoreIt.Maui.csproj -f net9.0-android
   dotnet build src/StoreIt.Maui/StoreIt.Maui.csproj -f net9.0-ios
   ```

4. **Open a pull request** against `main`. Include:
   - A description of what changed and why
   - Screenshots or recordings for UI changes
   - A reference to a related issue if applicable

## Core ViewModel tests

The MAUI-independent ViewModels are covered by `tests/StoreIt.Core.Tests`.
Run them without an emulator or MAUI workload:

```bash
dotnet test tests/StoreIt.Core.Tests/StoreIt.Core.Tests.csproj
```

Tests use xUnit assertions, locally seeded Bogus data, and Moq for service
dependencies. Keep new tests straightforward; do not add FluentAssertions, AutoFixture,
or generic test infrastructure. Each test gets fresh dependencies. Tests that
exchange barcode messages share a collection and unregister their own recipients
afterward so they do not affect one another.

Mocks normally return completed tasks, including for the add/edit ViewModel's
fire-and-forget initialization. Use `TaskCompletionSource` to control genuinely
pending operations, such as authentication or dismissal, without sleeps. The small
UI dispatcher fake executes callbacks and exposes their tasks so scan tests can
await them.

## SQLite integration tests

`StoreIt.Persistence` contains the SQLite implementation and references Core, not
MAUI. The app supplies its database path through DI. The tests in
`tests/StoreIt.Persistence.Tests` reference that same assembly; no production
source files are linked into the database tests.

```bash
dotnet test tests/StoreIt.Persistence.Tests/StoreIt.Persistence.Tests.csproj
dotnet test tests/StoreIt.Tests.slnx --framework net11.0 -p:StoreItTargetFramework=net11.0
```

The second command runs all host-side tests without an emulator. It also builds
the MAUI test target and therefore requires the MAUI SDK workload described below.
CI uses this test solution too. Persistence tests use real SQLite files with unique
temporary paths and close their connections before deleting them. They cover
migrations, CRUD and field mapping, generated IDs, sorting, last-used timestamps,
reopening storage, and concurrent/retried initialization. They have the
`Category=Integration` trait.

Actual app sandbox paths and platform behavior still need device/simulator
validation.

## Headless MAUI tests

`StoreIt.Maui.Tests` references the MAUI app project directly; no production files
are linked into any test project. The app has an additional `net11.0` library
target. Only `MauiProgram.cs` is excluded from that target because it configures
platform-specific startup extensions. Android and iOS still compile their normal
executable targets.

```bash
dotnet workload install maui-android
dotnet test tests/StoreIt.Maui.Tests/StoreIt.Maui.Tests.csproj --framework net11.0 -p:StoreItTargetFramework=net11.0
```

The workload command is a one-time prerequisite on machines without a MAUI SDK.
The host tests do not launch Android or require an emulator. Always specify
`--framework net11.0 -p:StoreItTargetFramework=net11.0` for these tests.
`--framework` selects the test build target; `StoreItTargetFramework` also limits
the MAUI project's restore targets, so Linux does not evaluate iOS workloads.
Core and persistence tests can still run individually with only the .NET SDK.

CI device restores use the same app-specific property with `net11.0-android` or
`net11.0-ios27.2`. Do not pass a global `TargetFramework` or `TargetFrameworks`
override to restore: it also changes the restore frameworks of the referenced
Core and Persistence projects, which must remain `net11.0`.

Converter tests use the real MAUI types and production converter implementations.
Resource-dependent tests create a minimal `Application`, populate its
`ResourceDictionary`, and select a light/dark `UserAppTheme`. They do not start
StoreIt or create native controls. Tests that modify `Application.Current` belong
to the non-parallel `MAUI application` collection and restore its previous value
after each test. Keep future app-global tests in the same collection.

## Required CI checks

The CI workflow runs on every branch push and every pull request, without branch
or path filters that could skip the tests. The `Unit and Integration Tests` job
runs the complete host-side test solution (Core, SQLite persistence, and MAUI).

Open a workflow run under **Actions** and select **Summary** to see test counts,
durations, and details of failed tests. The report is published even when tests
fail. It uses the Actions job summary without creating a separate check or
requiring write permissions, so it also works for pull requests from forks.
The downloadable `test-results` artifact retains the original TRX files.

The active `required-tests` GitHub ruleset requires the
`🧪 Unit and Integration Tests` check from GitHub Actions before merging into
`main`. This ruleset has no bypass actors, including administrators. Its check
name must stay in sync with the workflow job name. These repository settings are
managed on GitHub, not by the workflow YAML itself.

## Code Style

- Follow the existing code patterns and naming conventions in the project.
- Use the [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) source generators for view models.
- Keep platform-specific code inside the `Platforms/` folder.
- Prefer constructor injection via the DI container registered in `MauiProgram.cs`.

## Getting Started

See the [README](README.md) for setup instructions.

## License

By contributing, you agree that your contributions will be licensed under the [MIT License](LICENSE).
