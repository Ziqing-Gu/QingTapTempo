import AppKit
import AVFoundation
import CoreText

enum CheckFailure: Error { case failed(String) }
func runSelfTests(_ output: URL) throws {
    try FileManager.default.createDirectory(at: output, withIntermediateDirectories: true)
    var passed = 0
    func check(_ condition: @autoclosure () -> Bool, _ message: String) throws {
        if !condition() { throw CheckFailure.failed(message) }; passed += 1
    }
    let dir = Bundle.main.resourceURL!.appendingPathComponent("Assets")
    let bank = try SampleBank(directory: dir), catalog = try RhythmLibrary.load(dir)
    let patterns = catalog["4"]!
    try check(bank.samples.count == 17, "17 embedded samples")
    try check(patterns.count == 5, "5 sound modes")
    for p in 1...4 {
        try check(!patterns[p].isEmpty, "nonempty pattern")
        for event in patterns[p] { try check(event.beat >= 0 && event.beat < 8 && bank.samples[event.sample] != nil, "valid groove event") }
    }
    let estimator = TempoEstimator()
    for bpm in [20.0, 60, 120, 240, 300] {
        estimator.reset()
        for i in 0..<20 { estimator.tap(Double(i) * 60 / bpm) }
        try check(abs(estimator.result.bpm - bpm) < 1e-7, "constant tempo \(bpm)")
        try check(estimator.result.windowCount == 16 && estimator.result.hasRange, "rolling window")
    }
    estimator.reset(); estimator.tap(0); estimator.tap(0.01)
    try check(estimator.result.totalTaps == 1, "ignore near double tap")
    estimator.tap(5); try check(estimator.result.totalTaps == 1, "pause resets")
    estimator.reset()
    for t in [0.0,0.5,1,1.5,2,3,3.5,4,4.5] { estimator.tap(t) }
    try check(abs(estimator.result.bpm - 120) < 1e-7 && estimator.result.usedCount < estimator.result.windowCount, "outlier filtering")
    try check(!estimator.tap(.nan), "reject nan")
    for p in 0...4 {
        for bpm in [60.0, 120, 240, 300] {
            let synth = RhythmSynth(bank: bank, patterns: catalog)
            synth.settings = AudioSettings(bpm: bpm, volume: 0.55, beats: 4, pattern: p, accent: true)
            var triggers = 0, peak: Float = 0, energy = 0.0, maxTimingError = 0.0
            synth.onTrigger = { beat, _, frame in triggers += 1; maxTimingError = max(maxTimingError, abs(Double(frame) - beat * 60 / bpm * 48000)) }
            let frames = Int((8 * 60 / bpm * 48000).rounded())
            for _ in 0..<frames { let value = synth.frame(); peak = max(peak, max(abs(value.0), abs(value.1))); energy += Double(value.0 * value.0 + value.1 * value.1) }
            try check(peak < 1 && peak > 0.01 && energy.isFinite, "audible unclipped mode \(p) bpm \(bpm)")
            try check(synth.beatCount == 8, "8-beat loop duration")
            if p > 0 { try check(triggers == patterns[p].count && maxTimingError <= 1.01, "sample accurate trigger schedule") }
            synth.settings.volume = 0
            var silent = true
            for _ in 0..<1024 { let v = synth.frame(); if v.0 != 0 || v.1 != 0 { silent = false } }
            try check(silent, "mute")
            synth.settings.volume = 0.55; synth.settings.bpm = 300
            let prior = synth.beatPosition
            for _ in 0..<48000 { _ = synth.frame() }
            try check(abs(synth.beatPosition - prior - 5) < 1e-6, "live tempo change")
        }
    }
    for beats in 1...12 {
        let click = RhythmSynth(bank: bank, patterns: catalog)
        click.settings.beats = beats
        for _ in 0..<(beats*48000) { _ = click.frame() }
        try check(click.beatCount == Int64(2*beats) && click.lastBeat == beats-1, "classic click completes two bars of \(beats) beats")
        for p in 1...4 {
            let events = catalog[String(beats)]![p]
            let context = "pattern \(p), \(beats) beats"
            try check(events.allSatisfy({ $0.beat >= 0 && $0.beat < Double(2*beats) }) && zip(events,events.dropFirst()).allSatisfy({ $0.0.beat <= $0.1.beat }), "sorted bounded events: \(context)")
            try check([0.0,Double(beats)].allSatisfy({ beat in events.contains { $0.beat == beat && $0.sample.contains("kick") } }), "downbeat kicks: \(context)")
            for bpm in [120.0,299.9] {
                let synth = RhythmSynth(bank: bank, patterns: catalog)
                synth.settings = AudioSettings(bpm: bpm, volume: 1, beats: beats, pattern: p, accent: true)
                var hits = 0, error = 0.0, peak: Float = 0
                synth.onTrigger = { beat, _, frame in hits += 1; error = max(error, abs(Double(frame)-beat*60/bpm*48000)) }
                for _ in 0..<Int(ceil(Double(4*beats)*60/bpm*48000-1e-6)) { let v = synth.frame(); peak = max(peak,max(abs(v.0),abs(v.1))) }
                try check(hits == events.count*2 && error <= 1.01 && synth.beatCount == Int64(4*beats) && synth.lastBeat == beats-1, "loop and beat lights: \(context), \(bpm)")
                try check(peak > 0.01 && peak < 1, "audible without clipping: \(context)")
            }
            let changed = RhythmSynth(bank: bank, patterns: catalog)
            changed.settings.pattern = p; changed.settings.beats = beats
            for _ in 0..<11111 { _ = changed.frame() }
            let next = beats%12+1
            changed.settings.beats = next
            let fresh = RhythmSynth(bank: bank, patterns: catalog)
            fresh.settings.pattern = p; fresh.settings.beats = next
            var same = true
            for _ in 0..<30000 { let a = changed.frame(), b = fresh.frame(); if a.0 != b.0 || a.1 != b.1 { same = false } }
            try check(same && changed.lastBeat == fresh.lastBeat, "meter change resets old tails and phase: \(context)")
            let plain = RhythmSynth(bank: bank, patterns: catalog), accented = RhythmSynth(bank: bank, patterns: catalog)
            plain.settings.pattern = p; plain.settings.beats = beats; plain.settings.accent = false
            accented.settings.pattern = p; accented.settings.beats = beats
            var difference = [false,false]
            for frame in 0..<(beats*48000) {
                let a = plain.frame(), b = accented.frame()
                let bar = frame/(beats*24000), offset = frame%(beats*24000)
                if offset < 500 && (a.0 != b.0 || a.1 != b.1) { difference[bar] = true }
            }
            try check(difference.allSatisfy({ $0 }), "accent at both bar starts: \(context)")
            if p == 4 { try check(events.contains { abs($0.beat-2.0/3) < 1e-9 }, "triplet swing: \(context)") }
        }
    }
    let groupingFixtures = [(5,[3,2],[0,3],[0,3]),(7,[4,3],[0,2,4],[0,4]),(9,[3,3,3],[0,3,6],[0,3,6]),(11,[4,4,3],[0,2,4,6,8],[0,4,8])]
    for (beats, groups, kicks, starts) in groupingFixtures {
        try check(RhythmLibrary.groups(beats) == groups, "exported groups match user phrase")
        try check((0..<beats).filter { RhythmLibrary.isGroupStart($0,beats) } == starts, "correct group boundaries")
        for p in 1...4 {
            for bar in 0..<2 {
                let start = bar*beats
                let core = catalog[String(beats)]![p].filter { $0.beat >= Double(start) && $0.beat < Double(start+beats) && abs($0.beat-$0.beat.rounded()) < 1e-8 }
                let actualKicks = core.filter { $0.sample.contains("kick") }.map { Int($0.beat)-start }
                let snares = core.filter { $0.sample.contains("snare") }.map { Int($0.beat)-start }
                try check(actualKicks == kicks && snares == (0..<beats).filter { !kicks.contains($0) }, "exact dong/da phrase: \(beats) / mode \(p) / bar \(bar)")
            }
            let synth = RhythmSynth(bank: bank, patterns: catalog)
            synth.settings.beats = beats; synth.settings.pattern = p
            var triggered: [Int] = []
            synth.onTrigger = { beat, id, _ in if id.contains("kick") && abs(beat-beat.rounded()) < 1e-8 { triggered.append(Int(beat)) } }
            for _ in 0..<(beats*48000) { _ = synth.frame() }
            try check(triggered == kicks + kicks.map { $0+beats }, "rendered kick schedule follows phrase across bar boundary")
        }
        let accented = RhythmSynth(bank: bank, patterns: catalog), plain = RhythmSynth(bank: bank, patterns: catalog)
        accented.settings.beats = beats; plain.settings.beats = beats; plain.settings.accent = false
        var mainTone: [Float] = [], secondaryTone: [Float] = []
        for beat in 0..<beats {
            var changed = false
            for frame in 0..<24000 {
                let a = accented.frame().0, b = plain.frame().0
                if frame < 1400 && a != b { changed = true }
                if frame < 1400 && beat == 0 { mainTone.append(a) }
                if frame < 1400 && beat == starts[1] { secondaryTone.append(a) }
            }
            try check(changed == starts.contains(beat), "click accents only at group heads: \(beats) / \(beat)")
        }
        try check(mainTone != secondaryTone, "bar downbeat and secondary group head are distinct")
    }
    let controller = AppController(bank: bank, patterns: catalog, interactive: false)
    controller.window.orderFrontRegardless()
    RunLoop.current.run(until: Date(timeIntervalSinceNow: 0.1))
    // Render the actual AppKit hierarchy without operating the user's desktop.
    var layoutIssues: [String] = []
    func inspect(_ view: NSView) {
        if let button = view as? SolidButton {
            let size = (button.title as NSString).size(withAttributes: [.font: button.font ?? textFont(13)])
            if size.width + 12 > button.bounds.width || size.height + 4 > button.bounds.height { layoutIssues.append("button does not fit: \(button.title)") }
        }
        if let field = view as? NSTextField, !field.isEditable, !field.stringValue.isEmpty, !field.isHidden {
            let font = field.font ?? textFont(13)
            let rect = (field.stringValue as NSString).boundingRect(with: NSSize(width: max(1, field.bounds.width), height: 1000), options: [.usesLineFragmentOrigin, .usesFontLeading], attributes: [.font: font])
            if field.bounds.width < 1 || rect.height > field.bounds.height + 4 { layoutIssues.append("\(field.stringValue): frame=\(field.bounds) textHeight=\(rect.height)") }
        }
        for child in view.subviews { inspect(child) }
    }
    for width in [800.0,720] {
        controller.window.setContentSize(NSSize(width: width, height: 730))
        for p in 0...4 {
            controller.patternPopup.selectItem(at: p); controller.changePattern()
            controller.barPopup.selectItem(at: 10); controller.changeBar()
            controller.estimator.reset()
            for i in 0..<20 { controller.estimator.tap(Double(i)*0.5) }
            controller.updateEstimate()
            controller.window.contentView!.layoutSubtreeIfNeeded()
            controller.root.layoutSubtreeIfNeeded()
            inspect(controller.root)
            if p == 4 || p == 0 {
                let view = controller.root
                guard let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: Int(view.bounds.width * 2), pixelsHigh: Int(view.bounds.height * 2), bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0) else { throw CheckFailure.failed("create UI bitmap") }
                bitmap.size = view.bounds.size
                view.cacheDisplay(in: view.bounds, to: bitmap)
                if let png = bitmap.representation(using: .png, properties: [:]) { try png.write(to: output.appendingPathComponent("mac-ui-\(Int(width))-\(p).png")) }
            }
        }
    }
    try (layoutIssues.joined(separator: "\n")).write(to: output.appendingPathComponent("layout.txt"), atomically: true, encoding: .utf8)
    try check(layoutIssues.isEmpty, "Chinese text fits: \(layoutIssues.prefix(3))")
    let font = textFont(13)
    let chinese = Array("拍速节拍器声音原声停止播放重音跟随".utf16)
    var glyphs = [CGGlyph](repeating: 0, count: chinese.count)
    let ct = CTFontCreateWithName(font.fontName as CFString, font.pointSize, nil)
    try check(CTFontGetGlyphsForCharacters(ct, chinese, &glyphs, chinese.count) && !glyphs.contains(0), "Chinese glyph coverage")
    controller.tempoInput.stringValue = "301"; try check(!controller.commitTempo(), "reject invalid tempo")
    controller.tempoInput.stringValue = "90.5"; try check(controller.commitTempo() && controller.follow.state == .off, "manual tempo")
    controller.patternPopup.selectItem(at: 0); controller.changePattern(); controller.barPopup.selectItem(at: 2); controller.changeBar()
    try check(controller.barPopup.numberOfItems == 12, "all 12 meter options exist")
    for (index, beats) in controller.beatValues.enumerated() {
        controller.barPopup.selectItem(at: index); controller.changeBar()
        try check(controller.settings.beats == beats && controller.dots.stringValue.filter({ $0 == "○" }).count == beats, "classic click UI selects \(beats) beats")
    }
    controller.barPopup.selectItem(at: 2); controller.changeBar()
    for p in 1...4 {
        controller.patternPopup.selectItem(at: p); controller.changePattern()
        try check(controller.settings.beats == 3 && controller.barPopup.isEnabled, "drums retain three-beat meter")
        for (index, beats) in controller.beatValues.enumerated() {
            controller.barPopup.selectItem(at: index); controller.changeBar()
            try check(controller.settings.beats == beats && controller.descriptionLabel.stringValue == RhythmLibrary.describe(p,beats), "drum UI meter selection")
            if RhythmLibrary.hasGrouping(beats) {
                try check(controller.accent.title == "分组重音" && controller.dots.stringValue.components(separatedBy: "     ").count == RhythmLibrary.groups(beats).count, "group accent control and separated beat indicators")
            }
        }
        controller.barPopup.selectItem(at: 2); controller.changeBar()
    }
    controller.patternPopup.selectItem(at: 0); controller.changePattern(); try check(controller.settings.beats == 3 && controller.barPopup.isEnabled, "restore click meter")
    let report: [String: Any] = ["version":productVersion,"passed":passed,"failed":0,"architecture":ProcessInfo.processInfo.machineArchitecture,"font":font.fontName,"os":ProcessInfo.processInfo.operatingSystemVersionString,"sampleCount":bank.samples.count,"meterGroups":RhythmLibrary.groupings,"realAudioDeviceTest":false,"note":"Offline audio and AppKit layout/glyph tests; actual user hardware listening and Gatekeeper flow require recipient verification."]
    try JSONSerialization.data(withJSONObject: report, options: [.prettyPrinted,.sortedKeys]).write(to: output.appendingPathComponent("test-results.json"))
    print("PASS: \(passed) checks; font=\(font.fontName); version=\(productVersion)")
}
extension ProcessInfo {
    var machineArchitecture: String {
        #if arch(arm64)
        return "arm64"
        #else
        return "x86_64"
        #endif
    }
}
