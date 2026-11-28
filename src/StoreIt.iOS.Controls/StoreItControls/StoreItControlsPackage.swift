import AppIntents
import StoreItIntents

struct StoreItControlsPackage: AppIntentsPackage {
    static var includedPackages: [any AppIntentsPackage.Type] {
        [StoreItIntentsPackage.self]
    }
}
