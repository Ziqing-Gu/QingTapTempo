import AppKit
import AVFoundation

let productVersion = "1.0.6"
let mint = NSColor(srgbRed: 0.56, green: 0.9, blue: 0.76, alpha: 1)
let muted = NSColor(srgbRed: 0.64, green: 0.72, blue: 0.69, alpha: 1)

func textFont(_ size: CGFloat, bold: Bool = false) -> NSFont {
    // macOS ships PingFang SC; system fallback also covers other interface languages.
    NSFont(name: bold ? "PingFangSC-Semibold" : "PingFangSC-Regular", size: size) ?? NSFont.systemFont(ofSize: size, weight: bold ? .semibold : .regular)
}
func label(_ text: String, _ size: CGFloat = 13, color: NSColor = .labelColor, bold: Bool = false) -> NSTextField {
    let view = NSTextField(labelWithString: text)
    view.font = textFont(size, bold: bold); view.textColor = color
    view.lineBreakMode = .byWordWrapping; view.maximumNumberOfLines = 0
    view.setContentCompressionResistancePriority(.required, for: .vertical)
    return view
}
func stack(_ views: [NSView], vertical: Bool = false, spacing: CGFloat = 12) -> NSStackView {
    let view = NSStackView(views: views)
    view.orientation = vertical ? .vertical : .horizontal
    view.alignment = vertical ? .leading : .centerY
    view.spacing = spacing
    return view
}
func fixed(_ view: NSView, width: CGFloat? = nil, height: CGFloat? = nil) {
    if let width = width { view.widthAnchor.constraint(equalToConstant: width).isActive = true }
    if let height = height { view.heightAnchor.constraint(equalToConstant: height).isActive = true }
}
func makeCard(_ content: NSView) -> NSView {
    let box = NSView(); box.wantsLayer = true
    box.layer?.backgroundColor = NSColor(srgbRed: 0.10, green: 0.14, blue: 0.13, alpha: 1).cgColor
    box.layer?.cornerRadius = 14
    box.addSubview(content); content.translatesAutoresizingMaskIntoConstraints = false
    NSLayoutConstraint.activate([content.leadingAnchor.constraint(equalTo: box.leadingAnchor, constant: 20), content.trailingAnchor.constraint(equalTo: box.trailingAnchor, constant: -20), content.topAnchor.constraint(equalTo: box.topAnchor, constant: 18), content.bottomAnchor.constraint(equalTo: box.bottomAnchor, constant: -18)])
    return box
}

final class SolidButton: NSButton {
    var primary = false
    override var intrinsicContentSize: NSSize {
        let width = (title as NSString).size(withAttributes: [.font: font ?? textFont(13)]).width
        return NSSize(width: width + 28, height: 36)
    }
    override func draw(_ dirtyRect: NSRect) {
        let fill = primary ? mint : NSColor(srgbRed: 0.18, green: 0.24, blue: 0.22, alpha: 1)
        (isHighlighted ? fill.blended(withFraction: 0.18, of: .white)! : fill).setFill()
        NSBezierPath(roundedRect: bounds.insetBy(dx: 1, dy: 1), xRadius: 7, yRadius: 7).fill()
        let textColor = primary ? NSColor(srgbRed: 0.07, green: 0.18, blue: 0.13, alpha: 1) : NSColor.white
        let string = NSAttributedString(string: title, attributes: [.font: font ?? textFont(13), .foregroundColor: textColor])
        let size = string.size()
        string.draw(at: NSPoint(x: (bounds.width-size.width)/2, y: (bounds.height-size.height)/2))
    }
}
final class DocumentView: NSView {
    override var isFlipped: Bool { true }
}
final class TapButton: NSButton {
    var flashed = false { didSet { needsDisplay = true } }
    override func draw(_ dirtyRect: NSRect) {
        (flashed || isHighlighted ? NSColor(srgbRed: 0.77, green: 1, blue: 0.90, alpha: 1) : mint).setFill()
        NSBezierPath(roundedRect: bounds.insetBy(dx: 1, dy: 1), xRadius: 12, yRadius: 12).fill()
        let color = NSColor(srgbRed: 0.08, green: 0.21, blue: 0.16, alpha: 1)
        let title = NSAttributedString(string: "打 拍   /   TAP", attributes: [.font: textFont(24, bold: true), .foregroundColor: color])
        let hint = NSAttributedString(string: "点击这里，或按空格键  ·  SPACE", attributes: [.font: textFont(12), .foregroundColor: color])
        title.draw(at: NSPoint(x: 24, y: bounds.height/2 - 28))
        hint.draw(at: NSPoint(x: 24, y: bounds.height/2 + 12))
    }
}

final class AppController: NSObject, NSWindowDelegate, NSTextFieldDelegate {
    let window: NSWindow
    let estimator = TempoEstimator()
    let audio: MetronomeEngine
    let bpmLabel = label("—", 60, color: mint, bold: true)
    let rangeLabel = label("—  –  —", 29)
    let qualityLabel = label("按空格键，开始第一次打拍", 12, color: muted)
    let countLabel = label("0 次打拍 · 等待采样", 12, color: muted)
    let noteLabel = label("至少打 4 拍，显示实际打拍的波动范围", 11, color: muted)
    let stateLabel = label("已停止", 12, color: muted)
    let descriptionLabel = label(RhythmLibrary.descriptions[0], 12, color: muted)
    let modeLabel = label("支持 20–300 BPM", 11, color: muted)
    let volumeLabel = label("55%", 12, color: muted)
    let statusLabel = label("准备就绪", 12, color: muted)
    let tempoInput = NSTextField(string: "120.0")
    let tapButton = TapButton(title: "打拍", target: nil, action: nil)
    let playButton = SolidButton(title: "播放节拍器", target: nil, action: nil)
    let patternPopup = NSPopUpButton(frame: .zero, pullsDown: false)
    let barPopup = NSPopUpButton(frame: .zero, pullsDown: false)
    let follow = NSButton(checkboxWithTitle: "自动跟随打拍速度", target: nil, action: nil)
    let accent = NSButton(checkboxWithTitle: "首拍重音", target: nil, action: nil)
    let volume = NSSlider(value: 55, minValue: 0, maxValue: 100, target: nil, action: nil)
    let dots = label("●   ●   ●   ●", 20, color: muted)
    let root = DocumentView()
    var settings = AudioSettings()
    private var timer: Timer?
    private var keyMonitor: Any?
    private var flashUntil = 0.0
    let beatValues = Array(1...12)

    init(bank: SampleBank, patterns: RhythmCatalog, interactive: Bool) {
        audio = MetronomeEngine(bank: bank, patterns: patterns)
        window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 800, height: 730), styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
        super.init()
        window.title = "拍速节拍器 \(productVersion)"; window.delegate = self
        window.appearance = NSAppearance(named: .darkAqua)
        window.backgroundColor = NSColor(srgbRed: 0.065, green: 0.09, blue: 0.08, alpha: 1)
        window.contentMinSize = NSSize(width: 720, height: 660)
        window.isReleasedWhenClosed = false
        let scroll = NSScrollView(); scroll.drawsBackground = false; scroll.hasVerticalScroller = true; scroll.autohidesScrollers = true
        window.contentView = scroll
        scroll.documentView = root; root.translatesAutoresizingMaskIntoConstraints = false
        root.wantsLayer = true; root.layer?.backgroundColor = window.backgroundColor.cgColor
        root.leadingAnchor.constraint(equalTo: scroll.contentView.leadingAnchor).isActive = true
        root.topAnchor.constraint(equalTo: scroll.contentView.topAnchor).isActive = true
        root.widthAnchor.constraint(equalTo: scroll.contentView.widthAnchor).isActive = true
        root.heightAnchor.constraint(greaterThanOrEqualTo: scroll.contentView.heightAnchor).isActive = true
        buildUI()
        audio.configure(settings)
        if interactive {
            keyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in self?.handleKey(event) ?? event }
            timer = Timer.scheduledTimer(withTimeInterval: 1.0/60, repeats: true) { [weak self] _ in self?.tick() }
            if let screen = NSScreen.main { window.setContentSize(NSSize(width: min(800, screen.visibleFrame.width), height: min(730, screen.visibleFrame.height - 30))) }
            window.center(); window.makeKeyAndOrderFront(nil)
        }
    }
    private func button(_ title: String, _ action: Selector) -> NSButton {
        let b = SolidButton(title: title, target: self, action: action); b.font = textFont(13); fixed(b, height: 34); return b
    }
    private func buildUI() {
        bpmLabel.font = NSFont.monospacedDigitSystemFont(ofSize: 60, weight: .semibold)
        rangeLabel.font = NSFont.monospacedDigitSystemFont(ofSize: 29, weight: .medium)
        let title = stack([label("拍速节拍器", 25, bold: true), label("TAP TEMPO", 11, color: mint, bold: true), label("v\(productVersion)", 11, color: muted)])
        let heading = stack([title, label("跟着音乐打拍，找到你的速度。", 13, color: muted)], vertical: true, spacing: 4)
        let left = makeCard(stack([label("测得拍速", 13, color: muted), stack([bpmLabel, label("BPM", 12, color: muted)]), qualityLabel], vertical: true, spacing: 6))
        let right = makeCard(stack([label("拍速区间", 13, color: muted), stack([rangeLabel, label("BPM", 12, color: muted)]), countLabel, noteLabel], vertical: true, spacing: 9))
        let metrics = stack([left, right]); metrics.distribution = .fillEqually; metrics.alignment = .top
        fixed(metrics, height: 174)
        left.heightAnchor.constraint(equalTo: metrics.heightAnchor).isActive = true
        right.heightAnchor.constraint(equalTo: metrics.heightAnchor).isActive = true
        tapButton.target = self; tapButton.action = #selector(tap); tapButton.setAccessibilityLabel("打拍，或按空格键"); fixed(tapButton, height: 94)
        patternPopup.addItems(withTitles: RhythmLibrary.names); patternPopup.target = self; patternPopup.action = #selector(changePattern); patternPopup.font = textFont(13); fixed(patternPopup, width: 285, height: 32)
        barPopup.addItems(withTitles: beatValues.map { "每小节 \($0) 拍" }); barPopup.selectItem(at: 3); barPopup.target = self; barPopup.action = #selector(changeBar); barPopup.font = textFont(12); fixed(barPopup, width: 140, height: 30)
        tempoInput.font = NSFont.monospacedDigitSystemFont(ofSize: 26, weight: .medium); tempoInput.alignment = .center; tempoInput.delegate = self; tempoInput.target = self; tempoInput.action = #selector(tempoAction); fixed(tempoInput, width: 112, height: 38)
        tempoInput.setAccessibilityLabel("播放速度，20 至 300 BPM")
        playButton.target = self; playButton.action = #selector(toggle); playButton.primary = true; playButton.font = textFont(15, bold: true); fixed(playButton, width: 175, height: 40)
        let minus = button("−", #selector(decrease)), plus = button("+", #selector(increase)); fixed(minus, width: 40); fixed(plus, width: 40)
        follow.state = .on; accent.state = .on
        for b in [follow, accent] { b.font = textFont(12); b.target = self; b.action = #selector(changeSettings) }
        volume.target = self; volume.action = #selector(changeVolume); fixed(volume, width: 150); volume.setAccessibilityLabel("音量")
        let player = stack([
            stack([label("节拍器", 17, bold: true), dots, stateLabel], spacing: 22),
            stack([label("声音 / 节奏", 13, color: muted), patternPopup]), descriptionLabel,
            stack([minus, tempoInput, plus, label("BPM", 12, color: muted), playButton]),
            stack([follow, modeLabel], spacing: 24),
            stack([barPopup, accent, label("音量", 12, color: muted), volume, volumeLabel])
        ], vertical: true, spacing: 11)
        let playerPanel = makeCard(player)
        let footer = stack([button("重新打拍", #selector(resetTaps)), statusLabel])
        let hints = label("空格：打拍   ·   回车：播放 / 停止   ·   Esc：停止   ·   ⌘R：重新打拍", 11, color: muted)
        let content = stack([heading, metrics, tapButton, playerPanel, footer, hints], vertical: true, spacing: 16)
        root.addSubview(content); content.translatesAutoresizingMaskIntoConstraints = false
        NSLayoutConstraint.activate([content.leadingAnchor.constraint(equalTo: root.leadingAnchor, constant: 24), content.trailingAnchor.constraint(equalTo: root.trailingAnchor, constant: -24), content.topAnchor.constraint(equalTo: root.topAnchor, constant: 24), content.bottomAnchor.constraint(lessThanOrEqualTo: root.bottomAnchor, constant: -20)])
        for view in [metrics, tapButton, playerPanel] { view.widthAnchor.constraint(equalTo: content.widthAnchor).isActive = true }
    }
    @objc func tap() {
        guard estimator.tap(ProcessInfo.processInfo.systemUptime) else { return }
        updateEstimate(); flashUntil = ProcessInfo.processInfo.systemUptime + 0.09; tapButton.flashed = true
    }
    func updateEstimate() {
        let r = estimator.result
        bpmLabel.stringValue = r.hasTempo ? String(format: "%.1f", r.bpm) : "—"
        rangeLabel.stringValue = r.hasRange ? String(format: "%.1f – %.1f", r.low, r.high) : "—  –  —"
        countLabel.stringValue = "打拍 \(r.totalTaps) 次 · 有效间隔 \(r.usedCount) 个"
        qualityLabel.stringValue = r.hasRange ? "继续打拍，逐步稳定估计" : "继续打拍，至少打满 4 拍"
        noteLabel.stringValue = r.hasRange ? "实际打拍波动范围 · 自动过滤明显异常间隔" : "至少打 4 拍，显示实际打拍的波动范围"
        if follow.state == .on && r.hasTempo {
            settings.bpm = min(300, max(20, r.bpm)); tempoInput.stringValue = String(format: "%.1f", settings.bpm)
            audio.configure(settings); modeLabel.stringValue = "跟随测得拍速 · 20–300 BPM"
        }
        statusLabel.stringValue = r.hasTempo ? "拍速已更新" : "等待下一拍"
    }
    @objc func resetTaps() { estimator.reset(); bpmLabel.stringValue = "—"; rangeLabel.stringValue = "—  –  —"; countLabel.stringValue = "0 次打拍 · 等待采样"; qualityLabel.stringValue = "按空格键，开始第一次打拍"; noteLabel.stringValue = "至少打 4 拍，显示实际打拍的波动范围"; statusLabel.stringValue = "已清空打拍记录" }
    @discardableResult func commitTempo() -> Bool {
        guard let bpm = Double(tempoInput.stringValue.replacingOccurrences(of: ",", with: ".")), bpm.isFinite, bpm >= 20, bpm <= 300 else {
            statusLabel.stringValue = "请输入 20–300 之间的 BPM"; tempoInput.stringValue = String(format: "%.1f", settings.bpm); return false
        }
        if abs(bpm - settings.bpm) > 0.05 { follow.state = .off; modeLabel.stringValue = "手动速度 · 20–300 BPM" }
        settings.bpm = bpm; tempoInput.stringValue = String(format: "%.1f", bpm); audio.configure(settings); return true
    }
    @objc func tempoAction() { _ = commitTempo() }
    func controlTextDidEndEditing(_ obj: Notification) { _ = commitTempo() }
    @objc func decrease() { adjust(-1) }
    @objc func increase() { adjust(1) }
    private func adjust(_ delta: Double) { tempoInput.stringValue = String(format: "%.1f", min(300, max(20, settings.bpm + delta))); _ = commitTempo() }
    @objc func toggle() {
        if audio.running { stop(); return }
        guard commitTempo() else { return }
        do { try audio.start(); playButton.title = "停止播放"; stateLabel.stringValue = "播放中"; stateLabel.textColor = mint; statusLabel.stringValue = "节拍器正在播放" }
        catch { stop(); statusLabel.stringValue = "无法打开音频设备：\(error.localizedDescription)" }
    }
    @objc func stop() { audio.stop(); playButton.title = "播放节拍器"; stateLabel.stringValue = "已停止"; stateLabel.textColor = muted; statusLabel.stringValue = "节拍器已停止"; drawDots(-1) }
    @objc func changePattern() {
        let playing = audio.running; stop()
        settings.pattern = patternPopup.indexOfSelectedItem
        settings.beats = beatValues[barPopup.indexOfSelectedItem]
        accent.title = RhythmLibrary.hasGrouping(settings.beats) ? "分组重音" : "首拍重音"
        descriptionLabel.stringValue = RhythmLibrary.describe(settings.pattern, settings.beats)
        audio.configure(settings); drawDots(-1); if playing { toggle() }
    }
    @objc func changeBar() {
        let playing = audio.running; if playing { stop() }
        settings.beats = beatValues[barPopup.indexOfSelectedItem]
        accent.title = RhythmLibrary.hasGrouping(settings.beats) ? "分组重音" : "首拍重音"
        descriptionLabel.stringValue = RhythmLibrary.describe(settings.pattern, settings.beats)
        audio.configure(settings); drawDots(-1); if playing { toggle() }
    }
    @objc func changeSettings() { settings.accent = accent.state == .on; if follow.state == .on { updateEstimate() }; audio.configure(settings) }
    @objc func changeVolume() { settings.volume = volume.doubleValue / 100; volumeLabel.stringValue = "\(Int(volume.doubleValue.rounded()))%"; audio.configure(settings) }
    func drawDots(_ active: Int) {
        let text = (0..<settings.beats).map { beat in
            (beat == 0 ? "" : RhythmLibrary.isGroupStart(beat,settings.beats) ? "     " : "  ") + (beat == active ? "●" : "○")
        }.joined()
        dots.stringValue = text; dots.textColor = active < 0 ? muted : mint
    }
    func tick() { tapButton.flashed = ProcessInfo.processInfo.systemUptime < flashUntil; if audio.running { drawDots(audio.pollBeat()) } }
    func handleKey(_ event: NSEvent) -> NSEvent? {
        guard event.window === window else { return event }
        if event.keyCode == 15 && (!event.modifierFlags.intersection([.command, .control]).isEmpty) { if !event.isARepeat { resetTaps() }; return nil }
        guard event.modifierFlags.intersection([.command, .control, .option]).isEmpty else { return event }
        if event.keyCode == 49 { if !event.isARepeat { tap() }; return nil }
        if event.keyCode == 53 { stop(); return nil }
        if event.keyCode == 36 || event.keyCode == 76 { if !event.isARepeat { toggle() }; return nil }
        return event
    }
    func windowWillClose(_ notification: Notification) { stop(); NSApp.terminate(nil) }
    deinit { timer?.invalidate(); if let monitor = keyMonitor { NSEvent.removeMonitor(monitor) } }
}

final class ApplicationDelegate: NSObject, NSApplicationDelegate {
    var controller: AppController?
    func applicationDidFinishLaunching(_ notification: Notification) {
        do {
            let dir = Bundle.main.resourceURL!.appendingPathComponent("Assets")
            controller = try AppController(bank: SampleBank(directory: dir), patterns: RhythmLibrary.load(dir), interactive: true)
            NSApp.activate(ignoringOtherApps: true)
        } catch {
            let alert = NSAlert(); alert.messageText = "无法启动拍速节拍器"; alert.informativeText = error.localizedDescription; alert.runModal(); NSApp.terminate(nil)
        }
    }
    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { true }
}

func installMenu() {
    let main = NSMenu(), item = NSMenuItem(), app = NSMenu()
    app.addItem(withTitle: "关于拍速节拍器", action: #selector(NSApplication.orderFrontStandardAboutPanel(_:)), keyEquivalent: "")
    app.addItem(NSMenuItem.separator())
    app.addItem(withTitle: "退出拍速节拍器", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
    item.submenu = app; main.addItem(item)
    let edit = NSMenuItem(title: "编辑", action: nil, keyEquivalent: ""), menu = NSMenu(title: "编辑")
    menu.addItem(withTitle: "剪切", action: #selector(NSText.cut(_:)), keyEquivalent: "x")
    menu.addItem(withTitle: "复制", action: #selector(NSText.copy(_:)), keyEquivalent: "c")
    menu.addItem(withTitle: "粘贴", action: #selector(NSText.paste(_:)), keyEquivalent: "v")
    menu.addItem(withTitle: "全选", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")
    edit.submenu = menu; main.addItem(edit); NSApp.mainMenu = main
}
