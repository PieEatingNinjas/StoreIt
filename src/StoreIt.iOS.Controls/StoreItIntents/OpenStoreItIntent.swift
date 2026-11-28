import AppIntents

/// Runs inside the StoreIt app process when the control is tapped. `openAppWhenRun` makes iOS unlock the
/// device and bring StoreIt to the foreground. iOS only honours that flag for intents that are part of the
/// app itself, which is why this type lives in a framework that is linked into both the app and the extension.
@available(iOS 18.0, *)
public struct OpenStoreItIntent: AppIntent {
    public static let title: LocalizedStringResource = "Open StoreIt"
    public static let description = IntentDescription("Opens the StoreIt app.")
    public static let openAppWhenRun = true

    public init() {}

    public func perform() async throws -> some IntentResult {
        .result()
    }
}
