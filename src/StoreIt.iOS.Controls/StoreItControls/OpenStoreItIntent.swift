import AppIntents

/// Runs inside the extension process when the control is tapped. It hands iOS an `OpenURLIntent` for the
/// app's custom URL scheme, which makes iOS unlock the device and open StoreIt. Because the intent only
/// lives in the extension, the MAUI app does not need to contain any Swift code.
struct OpenStoreItIntent: AppIntent {
    static let title: LocalizedStringResource = "Open StoreIt"
    static let description = IntentDescription("Opens the StoreIt app.")
    static let openAppWhenRun = true

    func perform() async throws -> some IntentResult & OpensIntent {
        .result(opensIntent: OpenURLIntent(URL(string: "storeit://open")!))
    }
}
