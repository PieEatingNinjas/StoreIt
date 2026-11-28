import AppIntents
import SwiftUI
import WidgetKit

/// A Control Center / lock screen button (iOS 18+) that opens StoreIt.
/// It opens the app through its custom URL scheme (registered in the MAUI app's Info.plist): a custom
/// AppIntent with `openAppWhenRun` would have to be compiled into the app target too, which MAUI cannot do.
struct OpenStoreItControl: ControlWidget {
    static let kind = "be.bullit.storeit.controls.open"

    var body: some ControlWidgetConfiguration {
        StaticControlConfiguration(kind: Self.kind) {
            ControlWidgetButton(action: OpenURLIntent(URL(string: "storeit://open")!)) {
                Label("StoreIt", image: "StoreItGlyph")
            }
        }
        .displayName("Open StoreIt")
        .description("Open StoreIt to see your cards.")
    }
}
