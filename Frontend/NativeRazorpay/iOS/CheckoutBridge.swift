import Foundation
import UIKit
#if canImport(RazorpayStandard)
import RazorpayStandard
#elseif canImport(Razorpay)
import Razorpay
#else
#error("Official Razorpay module unavailable")
#endif

// Main-thread-only bridge. The SDK and delegate remain strongly retained until
// the result is consumed. Missing callbacks never cause automatic retry.
private final class CheckoutBridge: NSObject, RazorpayPaymentCompletionProtocolWithData {
    static var active: CheckoutBridge?
    private var checkout: RazorpayCheckout?
    private var result: [String:String]?

    static func open(key: String, order: String, amount: Int64) -> Bool {
        guard Thread.isMainThread, active == nil, amount > 0,
            key.range(of: "^rzp_test_[A-Za-z0-9]+$", options: .regularExpression) != nil,
            order.range(of: "^order_[A-Za-z0-9]+$", options: .regularExpression) != nil,
            let scene = UIApplication.shared.connectedScenes.compactMap({ $0 as? UIWindowScene })
                .first(where: { $0.activationState == .foregroundActive }),
            let root = scene.windows.first(where: { $0.isKeyWindow })?.rootViewController
        else { return false }
        var controller = root
        while let presented = controller.presentedViewController { controller = presented }
        let bridge = CheckoutBridge()
        active = bridge
        let sdk = RazorpayCheckout.initWithKey(key, andDelegateWithData: bridge)
        bridge.checkout = sdk
        let options: [AnyHashable: Any] = [
            "key": key, "order_id": order, "amount": NSNumber(value: amount),
            "currency": "INR", "name": "ELVORYSA — TEST", "remember_customer": false
        ]
        sdk.open(options, displayController: controller)
        return true
    }

    func onPaymentSuccess(_ payment_id: String, andData response: [AnyHashable: Any]?) {
        let order = response?["razorpay_order_id"] as? String
        let signature = response?["razorpay_signature"] as? String
        DispatchQueue.main.async { [weak self] in
            guard let self = self, self.result == nil else { return }
            if let order = order, let signature = signature {
                self.result = ["status":"callback", "order":order, "payment":payment_id, "signature":signature]
            } else { self.result = ["status":"unconfirmed"] }
        }
    }

    func onPaymentError(_ code: Int32, description str: String, andData response: [AnyHashable: Any]?) {
        // Never export raw gateway errors or sensitive fields.
        DispatchQueue.main.async { [weak self] in
            guard let self = self, self.result == nil else { return }
            self.result = ["status":"unconfirmed"]
        }
    }

    static func takeResult() -> UnsafeMutablePointer<CChar>? {
        guard Thread.isMainThread, let bridge = active, let value = bridge.result,
            let data = try? JSONSerialization.data(withJSONObject: value),
            let json = String(data: data, encoding: .utf8) else { return nil }
        active = nil
        return strdup(json)
    }
}

@_cdecl("elvorysa_rzp_open_test")
public func openTest(_ key: UnsafePointer<CChar>?, _ order: UnsafePointer<CChar>?, _ amount: Int64) -> Int32 {
    guard let key = key, let order = order else { return 0 }
    return CheckoutBridge.open(key: String(cString: key), order: String(cString: order), amount: amount) ? 1 : 0
}

@_cdecl("elvorysa_rzp_take_result")
public func takeResult() -> UnsafeMutablePointer<CChar>? { CheckoutBridge.takeResult() }

@_cdecl("elvorysa_rzp_free_result")
public func freeResult(_ value: UnsafeMutablePointer<CChar>?) { free(value) }
