// Rewardrail Offerwall: Swift side of the Unity bridge. Plain C functions (@_cdecl) over the Swift SDK, called only
// by RewardrailUnityBridge.mm. Events go back to Unity through the emitter the .mm file registers (UnitySendMessage).

import Foundation
import UIKit
import RewardrailOfferwall

public typealias RewardrailBridgeEmitter = @convention(c) (UnsafePointer<CChar>, UnsafePointer<CChar>) -> Void

/// The offerwall delegate. The SDK holds its delegate weakly, so this one lives for the whole app.
private final class RewardrailUnityRelay: OfferwallDelegate {
    static let shared = RewardrailUnityRelay()

    var emitter: RewardrailBridgeEmitter?

    // Method names: the UnitySendMessage targets in Runtime/Internal/RewardrailDispatcher.cs.
    func emit(_ method: String, _ message: String) {
        guard let emitter = emitter else { return }
        method.withCString { m in
            message.withCString { emitter(m, $0) }
        }
    }

    func fail(_ code: String, _ message: String) {
        emit("OnNativeFailed", code + "|" + message)
    }

    func offerwallDidShow() { emit("OnNativeShowed", "") }
    func offerwallDidClose() { emit("OnNativeClosed", "") }
    func offerwallDidStartOffer(_ offerId: String) { emit("OnNativeOfferStarted", offerId) }
    func offerwallDidFail(_ error: RewardrailError) { fail(error.code.rawValue, error.message) }
}

/// The Swift SDK expects the main thread; Unity calls plugins from its main thread on iOS, this only guards it.
private func onMain<T>(_ work: () -> T) -> T {
    if Thread.isMainThread { return work() }
    return DispatchQueue.main.sync(execute: work)
}

private func string(_ pointer: UnsafePointer<CChar>?) -> String? {
    guard let pointer = pointer else { return nil }
    return String(cString: pointer)
}

@_cdecl("RewardrailBridge_SetEmitter")
public func RewardrailBridge_SetEmitter(_ emitter: RewardrailBridgeEmitter?) {
    onMain { RewardrailUnityRelay.shared.emitter = emitter }
}

@_cdecl("RewardrailBridge_Init")
public func RewardrailBridge_Init(
    _ placementKey: UnsafePointer<CChar>?, _ endpoint: UnsafePointer<CChar>?, _ fullscreen: Int32,
    _ hasLoaderColor: Int32, _ red: Float, _ green: Float, _ blue: Float, _ alpha: Float
) -> Int32 {
    let key = string(placementKey) ?? ""
    let url = string(endpoint)
    return onMain {
        var config = (url?.isEmpty == false)
            ? OfferwallConfig(placementKey: key, endpoint: url!)
            : OfferwallConfig(placementKey: key)
        config.fullscreen = fullscreen != 0
        if hasLoaderColor != 0 {
            config.loaderBackgroundColor = UIColor(red: CGFloat(red), green: CGFloat(green), blue: CGFloat(blue), alpha: CGFloat(alpha))
        }
        do {
            try Rewardrail.initialize(config)
            return 1
        } catch let error as RewardrailError {
            RewardrailUnityRelay.shared.fail(error.code.rawValue, error.message)
        } catch {
            RewardrailUnityRelay.shared.fail("invalidConfig", "\(error)")
        }
        return 0
    }
}

@_cdecl("RewardrailBridge_SetUser")
public func RewardrailBridge_SetUser(_ userId: UnsafePointer<CChar>?, _ timestamp: Int64, _ signature: UnsafePointer<CChar>?) -> Int32 {
    let id = string(userId) ?? ""
    let sig = string(signature) ?? ""
    return onMain {
        guard let link = try? UserLink(userId: id, timestamp: timestamp, signature: sig) else { return 0 }
        Rewardrail.setUser(link)
        return 1
    }
}

@_cdecl("RewardrailBridge_SetAdvertisingId")
public func RewardrailBridge_SetAdvertisingId(_ idfa: UnsafePointer<CChar>?) {
    let uuid = string(idfa).flatMap { UUID(uuidString: $0) }
    onMain { Rewardrail.setAdvertisingId(uuid) }
}

@_cdecl("RewardrailBridge_ShowOfferwall")
public func RewardrailBridge_ShowOfferwall(_ presenter: UnsafeMutableRawPointer?) {
    onMain {
        guard let presenter = presenter else {
            RewardrailUnityRelay.shared.fail("unknown", "Unity's root view controller is not available yet.")
            return
        }
        // Unity's root view controller, or whatever it is already presenting (a consent dialog, another SDK).
        var top = Unmanaged<UIViewController>.fromOpaque(presenter).takeUnretainedValue()
        while let presented = top.presentedViewController, !presented.isBeingDismissed {
            top = presented
        }
        Rewardrail.showOfferwall(from: top, delegate: RewardrailUnityRelay.shared)
    }
}
