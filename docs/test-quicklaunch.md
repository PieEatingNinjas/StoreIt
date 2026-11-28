SDK=iphonesimulator .github/scripts/build-ios-controls.sh

dotnet build src/StoreIt.Maui/StoreIt.Maui.csproj -f net11.0-ios27.2 -r iossimulator-arm64 -p:IOSControlsPath="$PWD/artifacts/ios-controls"

xcrun simctl uninstall E80D05DE-2D85-43B2-9660-B50ED195CA56 be.bullit.storeit

dotnet build src/StoreIt.Maui/StoreIt.Maui.csproj -f net11.0-ios27.2 -r iossimulator-arm64 -t:Run -p:_DeviceName=:v2:udid=E80D05DE-2D85-43B2-9660-B50ED195CA56 -p:IOSControlsPath="$PWD/artifacts/ios-controls"