#!/usr/bin/env bash
# Bouwt de Swift Control-extension (src/StoreIt.iOS.Controls) tot een onondertekende StoreItControls.appex.
# De MAUI-build (AdditionalAppExtensions in StoreIt.Maui.csproj) bedt die in en ondertekent hem samen met de app.
#
# Vereist macOS + Xcode. XcodeGen wordt via Homebrew geïnstalleerd indien nodig.
# Env:    SDK                     iphoneos (default, toestel/release) of iphonesimulator (lokaal testen)
#         OUTPUT_DIR              uitvoermap voor de .appex (default: <repo>/artifacts/ios-controls)
#         MARKETING_VERSION       moet gelijk zijn aan de ApplicationDisplayVersion van de app
#         BUILD_NUMBER            moet gelijk zijn aan de ApplicationVersion van de app
#         PROVISIONING_PROFILE    pad naar de .mobileprovision voor be.bullit.storeit.controls (optioneel;
#                                 nodig voor een ondertekende release, niet voor een compileercheck)
# Output: $OUTPUT_DIR/StoreItControls.appex (+ StoreItControls.entitlements als er een profiel is opgegeven)
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PROJECT_DIR="$ROOT/src/StoreIt.iOS.Controls"
OUTPUT_DIR="${OUTPUT_DIR:-$ROOT/artifacts/ios-controls}"
MARKETING_VERSION="${MARKETING_VERSION:-1.0}"
BUILD_NUMBER="${BUILD_NUMBER:-1}"
SDK="${SDK:-iphoneos}"

if ! command -v xcodegen >/dev/null 2>&1; then
  brew install xcodegen
fi

rm -rf "$OUTPUT_DIR"
mkdir -p "$OUTPUT_DIR"

cd "$PROJECT_DIR"
xcodegen generate --spec project.yml

xcodebuild \
  -project StoreItControls.xcodeproj \
  -scheme StoreItControls \
  -configuration Release \
  -sdk "$SDK" \
  CONFIGURATION_BUILD_DIR="$OUTPUT_DIR" \
  MARKETING_VERSION="$MARKETING_VERSION" \
  CURRENT_PROJECT_VERSION="$BUILD_NUMBER" \
  CODE_SIGNING_ALLOWED=NO \
  build

APPEX="$OUTPUT_DIR/StoreItControls.appex"
test -d "$APPEX" || { echo "::error::$APPEX niet gevonden"; exit 1; }

if [ -n "${PROVISIONING_PROFILE:-}" ]; then
  # Het profiel moet in de .appex zitten, anders weigert App Store Connect de extension.
  cp "$PROVISIONING_PROFILE" "$APPEX/embedded.mobileprovision"

  # De MAUI-build pikt <naam>.entitlements naast de .appex automatisch op; we nemen ze over uit het profiel.
  security cms -D -i "$PROVISIONING_PROFILE" > "$OUTPUT_DIR/profile.plist"
  /usr/libexec/PlistBuddy -x -c "Print :Entitlements" "$OUTPUT_DIR/profile.plist" > "$OUTPUT_DIR/StoreItControls.entitlements"
  rm "$OUTPUT_DIR/profile.plist"
fi

echo "Control-extension gebouwd: $APPEX"
