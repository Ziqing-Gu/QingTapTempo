import AppKit
import AVFoundation

let app = NSApplication.shared
app.appearance = NSAppearance(named: .darkAqua)
if CommandLine.arguments.contains("--self-test") {
    app.setActivationPolicy(.prohibited)
    let index = CommandLine.arguments.firstIndex(of: "--self-test")!
    let output = CommandLine.arguments.count > index + 1 ? CommandLine.arguments[index + 1] : "checks"
    do { try runSelfTests(URL(fileURLWithPath: output)); exit(0) }
    catch { fputs("SELF TEST FAILED: \(error)\n", stderr); exit(1) }
} else {
    app.setActivationPolicy(.regular)
    installMenu()
    let delegate = ApplicationDelegate()
    app.delegate = delegate
    app.run()
    withExtendedLifetime(delegate) {}
}
