import AppIntents

/// Runs when the user taps the control. `openAppWhenRun` tells iOS to launch
/// (and unlock into) the containing app after `perform()` returns.
struct OpenStoreItIntent: AppIntent {
    static let title: LocalizedStringResource = "Open StoreIt"
    static let description = IntentDescription("Opens the StoreIt app.")
    static let openAppWhenRun: Bool = true

    func perform() async throws -> some IntentResult {
        .result()
    }
}
