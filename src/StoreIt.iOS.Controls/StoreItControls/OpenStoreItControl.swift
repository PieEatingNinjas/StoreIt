import AppIntents
import SwiftUI
import WidgetKit

/// A Control Center / lock screen button (iOS 18+) that opens StoreIt.
/// Tapping runs `OpenStoreItIntent`, which opens the app through its `storeit://` URL scheme.
struct OpenStoreItControl: ControlWidget {
    static let kind = "be.bullit.storeit.controls.open"

    var body: some ControlWidgetConfiguration {
        StaticControlConfiguration(kind: Self.kind) {
            ControlWidgetButton(action: OpenStoreItIntent()) {
                Label("StoreIt", image: "StoreItGlyph")
            }
        }
        .displayName("Open StoreIt")
        .description("Open StoreIt to see your cards.")
    }
}
