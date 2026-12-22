import ALPRSDK
import AVFoundation
import Foundation
import UIKit

// C entry points for the .NET MAUI app (Qsvalpr.Binding/IosNative.cs). Results cross the boundary as JSON with the
// same keys as the Android and Cordova plugins. Errors come back through an out pointer; free every returned string
// with qsvalpr_free.

private func copyString(_ text: String) -> UnsafeMutablePointer<CChar>? {
    strdup(text)
}

private func setError(_ out: UnsafeMutablePointer<UnsafeMutablePointer<CChar>?>?, _ message: String) {
    out?.pointee = copyString(message)
}

private final class Engine {
    let alpr: ALPR
    init(_ alpr: ALPR) { self.alpr = alpr }
}

/// The result map, as the JS and C# sides read it.
private enum Payload {
    static func options(_ s: [String: Any]) -> AlprOptions {
        AlprOptions(
            color: (s["color"] as? Bool) ?? false,
            makeModel: (s["makeModel"] as? Bool) ?? false,
            bodyStyle: (s["bodyStyle"] as? Bool) ?? false,
            country: (s["country"] as? Bool) ?? false,
            plateScope: ((s["inVehicleOnly"] as? Bool) ?? false) ? .inVehicle : .any)
    }

    static func thresholds(_ s: [String: Any]) -> AlprThresholds {
        AlprThresholds(score: Float((s["score"] as? Double) ?? 0.5),
                       minRecognitionScore: (s["minRecognitionScore"] as? Double) ?? 0.1)
    }

    static func region(_ s: [String: Any]) -> AlprRegion? {
        guard let r = s["region"] as? [String: Any] else { return nil }
        return AlprRegion(left: Float((r["left"] as? Double) ?? 0), top: Float((r["top"] as? Double) ?? 0),
                          right: Float((r["right"] as? Double) ?? 1), bottom: Float((r["bottom"] as? Double) ?? 1))
    }

    static func map(_ found: AlprResult) -> [String: Any] {
        [
            "width": found.width,
            "height": found.height,
            "processingMs": found.processingMs,
            "vehicles": found.vehicles.map { v -> [String: Any] in
                [
                    "bounds": box(v.bbox),
                    "score": Double(v.score),
                    "color": label(v.color),
                    "makeModel": label(v.makeModel),
                    "bodyStyle": label(v.bodyStyle),
                ]
            },
            "plates": found.plates.map { p -> [String: Any] in
                var m: [String: Any] = [
                    "bounds": box(p.bbox),
                    "score": Double(p.score),
                    "text": p.text,
                    "recognitionScore": p.recognitionScore,
                    "needsReview": p.needsReview,
                    "country": p.country ?? NSNull(),
                    "region": p.region ?? NSNull(),
                ]
                if let mean = p.meanCharScore { m["meanCharScore"] = Double(mean) }
                if let lowest = p.minCharScore { m["minCharScore"] = Double(lowest) }
                return m
            },
        ]
    }

    private static func box(_ b: Box) -> [String: Any] {
        ["left": b.left, "top": b.top, "right": b.right, "bottom": b.bottom]
    }

    private static func label(_ c: Classification?) -> Any {
        guard let c else { return NSNull() }
        return ["label": c.label, "score": Double(c.score), "make": c.make ?? NSNull(), "model": c.model ?? NSNull()] as [String: Any]
    }

    static func json(_ object: Any) -> UnsafeMutablePointer<CChar>? {
        guard let data = try? JSONSerialization.data(withJSONObject: object),
              let text = String(data: data, encoding: .utf8) else { return nil }
        return copyString(text)
    }

    static func settings(_ text: String?) -> [String: Any] {
        guard let text, let data = text.data(using: .utf8),
              let object = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else { return [:] }
        return object
    }

    static func message(_ error: Error) -> String {
        if let e = error as? ALPRError {
            switch e {
            case .license(let message), .invalidThreshold(let message), .invalidRegion(let message),
                 .engineUnavailable(let message), .recognitionFailed(let message):
                return message
            case .invalidImage:
                return "The image could not be read."
            @unknown default:
                return e.localizedDescription
            }
        }
        return error.localizedDescription
    }
}

// MARK: - Engine

@_cdecl("qsvalpr_create")
public func qsvalpr_create(_ license: UnsafePointer<CChar>, _ threads: Int32,
                           _ errorOut: UnsafeMutablePointer<UnsafeMutablePointer<CChar>?>?) -> UnsafeMutableRawPointer? {
    do {
        let alpr = try ALPR(threads: max(1, Int(threads)), license: String(cString: license))
        return Unmanaged.passRetained(Engine(alpr)).toOpaque()
    } catch {
        setError(errorOut, Payload.message(error))
        return nil
    }
}

@_cdecl("qsvalpr_release")
public func qsvalpr_release(_ handle: UnsafeMutableRawPointer?) {
    guard let handle else { return }
    Unmanaged<Engine>.fromOpaque(handle).release()
}

/// Recognizes the photo at `path`. Returns the result JSON, or nil with `error` set.
@_cdecl("qsvalpr_recognize")
public func qsvalpr_recognize(_ handle: UnsafeMutableRawPointer?, _ path: UnsafePointer<CChar>,
                              _ settingsJson: UnsafePointer<CChar>?,
                              _ errorOut: UnsafeMutablePointer<UnsafeMutablePointer<CChar>?>?) -> UnsafeMutablePointer<CChar>? {
    guard let handle else { setError(errorOut, "The engine was closed."); return nil }
    let engine = Unmanaged<Engine>.fromOpaque(handle).takeUnretainedValue()
    let settings = Payload.settings(settingsJson.map { String(cString: $0) })
    do {
        guard let image = UIImage(contentsOfFile: String(cString: path)) else {
            setError(errorOut, "The image could not be read.")
            return nil
        }
        let found = try engine.alpr.recognize(image, options: Payload.options(settings),
                                              thresholds: Payload.thresholds(settings),
                                              region: Payload.region(settings))
        return Payload.json(Payload.map(found))
    } catch {
        setError(errorOut, Payload.message(error))
        return nil
    }
}

@_cdecl("qsvalpr_free")
public func qsvalpr_free(_ value: UnsafeMutableRawPointer?) {
    free(value)
}

// MARK: - Live camera

/// The live camera: the back or front camera, one frame at a time to the SDK. The latest result is kept until C#
/// reads it (qsvalpr_camera_frame).
private final class LiveCamera: NSObject, AVCaptureVideoDataOutputSampleBufferDelegate {
    let view = PreviewView()
    private let engine: Engine
    private let session = AVCaptureSession()
    private let output = AVCaptureVideoDataOutput()
    private let analysisQueue = DispatchQueue(label: "qsvalpr.camera.analysis", qos: .userInitiated)
    private let lock = NSLock()
    private var latest: [String: Any]?
    private var pendingError: String?
    private var settings: [String: Any] = [:]
    private var configured = false
    private var busy = false
    private var front = false
    private var orientationObserver: NSObjectProtocol?

    init(_ engine: Engine) {
        self.engine = engine
        super.init()
        view.previewLayer.session = session
        view.previewLayer.videoGravity = .resizeAspectFill
    }

    func start(settings: [String: Any]) {
        self.settings = settings
        AVCaptureDevice.requestAccess(for: .video) { granted in
            DispatchQueue.main.async {
                guard granted else { self.fail("Camera permission is needed for the live view."); return }
                guard self.configure() else { return }
                self.observeOrientation()
                let session = self.session
                DispatchQueue.global(qos: .userInitiated).async { session.startRunning() }
            }
        }
    }

    func setLens(front: Bool) {
        self.front = front
        guard configured else { return }
        session.beginConfiguration()
        session.inputs.forEach { session.removeInput($0) }
        if let device = AVCaptureDevice.default(.builtInWideAngleCamera, for: .video,
                                                position: front ? .front : .back),
           let input = try? AVCaptureDeviceInput(device: device), session.canAddInput(input) {
            session.addInput(input)
        }
        session.commitConfiguration()
        applyOrientation()
    }

    func stop() {
        if let observer = orientationObserver {
            NotificationCenter.default.removeObserver(observer)
            orientationObserver = nil
        }
        UIDevice.current.endGeneratingDeviceOrientationNotifications()
        if session.isRunning {
            let session = self.session
            DispatchQueue.global(qos: .userInitiated).async { session.stopRunning() }
        }
    }

    /// The latest result, once. Nil when no new frame has been read.
    func takeFrame() -> [String: Any]? {
        lock.lock(); defer { lock.unlock() }
        if let pendingError {
            self.pendingError = nil
            return ["error": pendingError]
        }
        let frame = latest
        latest = nil
        return frame
    }

    private func configure() -> Bool {
        if configured { return true }
        guard let device = AVCaptureDevice.default(.builtInWideAngleCamera, for: .video, position: front ? .front : .back),
              let input = try? AVCaptureDeviceInput(device: device) else {
            fail("The camera is not available on this device.")
            return false
        }
        session.beginConfiguration()
        session.sessionPreset = session.canSetSessionPreset(.hd1280x720) ? .hd1280x720 : .high
        if session.canAddInput(input) { session.addInput(input) }
        output.videoSettings = [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA]
        output.alwaysDiscardsLateVideoFrames = true
        output.setSampleBufferDelegate(self, queue: analysisQueue)
        if session.canAddOutput(output) { session.addOutput(output) }
        session.commitConfiguration()
        configured = true
        return true
    }

    private func observeOrientation() {
        UIDevice.current.beginGeneratingDeviceOrientationNotifications()
        applyOrientation()
        if orientationObserver == nil {
            orientationObserver = NotificationCenter.default.addObserver(
                forName: UIDevice.orientationDidChangeNotification, object: nil, queue: .main) { [weak self] _ in
                self?.applyOrientation()
            }
        }
    }

    /// Keeps the frames and the preview upright as the device turns.
    private func applyOrientation() {
        let orientation: AVCaptureVideoOrientation
        switch UIDevice.current.orientation {
        case .landscapeLeft: orientation = .landscapeRight
        case .landscapeRight: orientation = .landscapeLeft
        case .portraitUpsideDown: orientation = .portraitUpsideDown
        default: orientation = .portrait
        }
        if let connection = output.connection(with: .video), connection.isVideoOrientationSupported {
            connection.videoOrientation = orientation
        }
        if let connection = view.previewLayer.connection, connection.isVideoOrientationSupported {
            connection.videoOrientation = orientation
        }
    }

    func captureOutput(_ output: AVCaptureOutput, didOutput sampleBuffer: CMSampleBuffer,
                       from connection: AVCaptureConnection) {
        if busy { return }
        busy = true
        defer { busy = false }
        guard let pixels = CMSampleBufferGetImageBuffer(sampleBuffer), let image = LiveCamera.cgImage(from: pixels) else { return }
        do {
            let found = try engine.alpr.recognize(image, options: Payload.options(settings),
                                                  thresholds: Payload.thresholds(settings),
                                                  region: Payload.region(settings))
            lock.lock()
            latest = Payload.map(found)
            lock.unlock()
        } catch {
            fail(Payload.message(error))
        }
    }

    private func fail(_ message: String) {
        lock.lock()
        pendingError = message
        lock.unlock()
    }

    /// The pixel buffer as a CGImage. The connection has already turned the frame upright.
    private static func cgImage(from pixels: CVPixelBuffer) -> CGImage? {
        CVPixelBufferLockBaseAddress(pixels, .readOnly)
        defer { CVPixelBufferUnlockBaseAddress(pixels, .readOnly) }
        guard let base = CVPixelBufferGetBaseAddress(pixels) else { return nil }
        let context = CGContext(
            data: base,
            width: CVPixelBufferGetWidth(pixels),
            height: CVPixelBufferGetHeight(pixels),
            bitsPerComponent: 8,
            bytesPerRow: CVPixelBufferGetBytesPerRow(pixels),
            space: CGColorSpaceCreateDeviceRGB(),
            bitmapInfo: CGBitmapInfo.byteOrder32Little.rawValue | CGImageAlphaInfo.noneSkipFirst.rawValue)
        return context?.makeImage()
    }
}

/// The preview layer fills the view, whatever size MAUI gives it.
private final class PreviewView: UIView {
    override class var layerClass: AnyClass { AVCaptureVideoPreviewLayer.self }
    var previewLayer: AVCaptureVideoPreviewLayer { layer as! AVCaptureVideoPreviewLayer }
}

@_cdecl("qsvalpr_camera_create")
public func qsvalpr_camera_create(_ engineHandle: UnsafeMutableRawPointer?) -> UnsafeMutableRawPointer? {
    guard let engineHandle else { return nil }
    let engine = Unmanaged<Engine>.fromOpaque(engineHandle).takeUnretainedValue()
    return Unmanaged.passRetained(LiveCamera(engine)).toOpaque()
}

@_cdecl("qsvalpr_camera_view")
public func qsvalpr_camera_view(_ camera: UnsafeMutableRawPointer?) -> UnsafeMutableRawPointer? {
    guard let camera else { return nil }
    let live = Unmanaged<LiveCamera>.fromOpaque(camera).takeUnretainedValue()
    return Unmanaged.passUnretained(live.view).toOpaque()
}

@_cdecl("qsvalpr_camera_start")
public func qsvalpr_camera_start(_ camera: UnsafeMutableRawPointer?, _ settingsJson: UnsafePointer<CChar>?) {
    guard let camera else { return }
    let live = Unmanaged<LiveCamera>.fromOpaque(camera).takeUnretainedValue()
    live.start(settings: Payload.settings(settingsJson.map { String(cString: $0) }))
}

@_cdecl("qsvalpr_camera_lens")
public func qsvalpr_camera_lens(_ camera: UnsafeMutableRawPointer?, _ front: Int32) {
    guard let camera else { return }
    Unmanaged<LiveCamera>.fromOpaque(camera).takeUnretainedValue().setLens(front: front != 0)
}

/// The next result (JSON), or nil. An error comes as {"error": message}.
@_cdecl("qsvalpr_camera_frame")
public func qsvalpr_camera_frame(_ camera: UnsafeMutableRawPointer?) -> UnsafeMutablePointer<CChar>? {
    guard let camera else { return nil }
    let live = Unmanaged<LiveCamera>.fromOpaque(camera).takeUnretainedValue()
    guard let frame = live.takeFrame() else { return nil }
    return Payload.json(frame)
}

@_cdecl("qsvalpr_camera_close")
public func qsvalpr_camera_close(_ camera: UnsafeMutableRawPointer?) {
    guard let camera else { return }
    let live = Unmanaged<LiveCamera>.fromOpaque(camera).takeRetainedValue()
    live.stop()
}

/// Turns the app to landscape while the live camera runs (landscape is allowed in Info.plist).
@_cdecl("qsvalpr_set_landscape")
public func qsvalpr_set_landscape(_ landscape: Int32) {
    DispatchQueue.main.async {
        guard #available(iOS 16.0, *) else { return }
        let mask: UIInterfaceOrientationMask = landscape != 0 ? .landscape : .portrait
        for scene in UIApplication.shared.connectedScenes.compactMap({ $0 as? UIWindowScene }) {
            scene.requestGeometryUpdate(.iOS(interfaceOrientations: mask)) { _ in }
            for window in scene.windows {
                window.rootViewController?.setNeedsUpdateOfSupportedInterfaceOrientations()
            }
        }
    }
}
