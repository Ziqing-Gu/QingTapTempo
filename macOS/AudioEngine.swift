import Foundation
import AVFoundation

struct DrumEvent: Decodable { let beat: Double; let sample: String; let velocity: Double; let choke: Int }
typealias RhythmCatalog = [String: [[DrumEvent]]]

enum RhythmLibrary {
    private(set) static var groupings: [String: [Int]] = [:]
    static let names = ["经典节拍音", "电子 01 · 踩拍律动", "电子 02 · 切分碎拍", "原声 01 · 流行摇滚", "原声 02 · Shuffle"]
    static let descriptions = ["清晰的单拍提示，可自由选择每小节拍数。", "合成鼓组 · 每拍底鼓与反拍踩镲", "合成鼓组 · 切分底鼓与十六分踩镲", "川鼓 · 八分踩镲与自然军鼓", "川鼓 · 三连音摇摆与叮叮镲"]
    static func groups(_ beats: Int) -> [Int] { groupings[String(beats)] ?? [beats] }
    static func hasGrouping(_ beats: Int) -> Bool { groups(beats).count > 1 }
    static func isGroupStart(_ beat: Int, _ beats: Int) -> Bool {
        var start = 0
        for size in groups(beats) { if beat == start { return true }; start += size }
        return false
    }
    static func describe(_ pattern: Int, _ beats: Int) -> String {
        let grouping = hasGrouping(beats) ? " · " + groups(beats).map(String.init).joined(separator: "+") : ""
        if pattern == 0 { return hasGrouping(beats) ? "经典节拍音 · 每小节 \(beats) 拍" + grouping + " · 首拍与组首拍重音" : descriptions[0] }
        let sound = pattern == 1 && hasGrouping(beats) ? "合成鼓组 · 分组底鼓与反拍踩镲" : descriptions[pattern]
        return sound + " · 每小节 \(beats) 拍" + grouping + " · 两小节循环"
    }
    static func load(_ directory: URL) throws -> RhythmCatalog {
        let catalog = try JSONDecoder().decode(RhythmCatalog.self, from: Data(contentsOf: directory.appendingPathComponent("patterns.json")))
        let meters = try JSONDecoder().decode([String:[Int]].self, from: Data(contentsOf: directory.appendingPathComponent("meters.json")))
        for beats in 1...12 {
            guard let modes = catalog[String(beats)], modes.count == 5, modes[0].isEmpty,
                  modes.dropFirst().allSatisfy({ !$0.isEmpty && $0.allSatisfy({ $0.beat >= 0 && $0.beat < Double(2*beats) }) }),
                  let groups = meters[String(beats)], !groups.isEmpty, groups.allSatisfy({ $0 > 0 }), groups.reduce(0,+) == beats else { throw AudioError.resource("节奏拍数数据") }
        }
        groupings = meters
        return catalog
    }
}

enum AudioError: LocalizedError {
    case resource(String)
    var errorDescription: String? { switch self { case .resource(let name): return "音色资源无效：\(name)" } }
}

final class SampleBank {
    var samples: [String: [Float]] = [:]
    init(directory: URL) throws {
        let files = try FileManager.default.contentsOfDirectory(at: directory, includingPropertiesForKeys: nil).filter { $0.pathExtension == "wav" }
        for file in files {
            let audio = try AVAudioFile(forReading: file)
            guard audio.processingFormat.sampleRate == 48000, audio.processingFormat.channelCount == 2,
                  let buffer = AVAudioPCMBuffer(pcmFormat: audio.processingFormat, frameCapacity: AVAudioFrameCount(audio.length)) else { throw AudioError.resource(file.lastPathComponent) }
            try audio.read(into: buffer)
            guard let channels = buffer.floatChannelData, buffer.frameLength > 0 else { throw AudioError.resource(file.lastPathComponent) }
            var values = [Float](repeating: 0, count: Int(buffer.frameLength) * 2)
            for i in 0..<Int(buffer.frameLength) { values[2*i] = channels[0][i]; values[2*i+1] = channels[1][i] }
            samples[file.deletingPathExtension().lastPathComponent] = values
        }
        guard samples.count == 17 else { throw AudioError.resource("缺少鼓组文件") }
    }
}

struct AudioSettings { var bpm = 120.0, volume = 0.55; var beats = 4, pattern = 0; var accent = true }

// Sample positions advance at 48 kHz irrespective of tempo. Only event timing changes.
final class RhythmSynth {
    struct Voice { var data: [Float]; var position = 0, choke = 0, release = -1; var gain = 1.0 }
    let bank: SampleBank
    let patterns: RhythmCatalog
    var settings = AudioSettings()
    private var voices: [Voice] = []
    private var eventIndex = 0, cycle = 0, clickAge = 3000
    private var stress = 0
    private var activeBeats = 0, activePattern = -1
    private var events: [DrumEvent] = []
    private(set) var beatPosition = 0.0, sampleCount: Int64 = 0, beatCount: Int64 = 0
    private(set) var lastBeat = -1, limitedSamples: Int64 = 0
    var onTrigger: ((Double, String, Int64) -> Void)?
    init(bank: SampleBank, patterns: RhythmCatalog) { self.bank = bank; self.patterns = patterns; voices.reserveCapacity(64) }
    func reset() { voices.removeAll(keepingCapacity: true); eventIndex = 0; cycle = 0; clickAge = 3000; beatPosition = 0; sampleCount = 0; beatCount = 0; lastBeat = -1; limitedSamples = 0 }
    private func limit(_ value: Double) -> Float {
        if abs(value) <= 0.9 { return Float(value) }
        limitedSamples += 1
        let excess = abs(value) - 0.9
        return Float((value < 0 ? -1 : 1) * (0.9 + excess / (1 + excess / 0.099)))
    }
    func frame() -> (Float, Float) {
        let s = settings
        let pattern = s.pattern
        let beats = min(12, max(1, s.beats))
        if activeBeats != beats || activePattern != pattern {
            reset(); activeBeats = beats; activePattern = pattern; events = patterns[String(beats)]![pattern]
        }
        let increment = min(300, max(20, s.bpm)) / (60 * 48000)
        if beatPosition + 1e-9 >= Double(beatCount) {
            lastBeat = Int(beatCount % Int64(beats))
            stress = !s.accent ? 0 : lastBeat == 0 ? 2 : RhythmLibrary.isGroupStart(lastBeat,beats) ? 1 : 0
            beatCount += 1; clickAge = 0
        }
        defer { beatPosition += increment; sampleCount += 1 }
        if pattern == 0 {
            var value = 0.0
            if clickAge < 2400 {
                let t = Double(clickAge) / 48000, f = stress == 2 ? 1760.0 : stress == 1 ? 1440.0 : 1120.0
                let envelope = min(1, Double(clickAge) / 48) * exp(-t * 180)
                value = (sin(2 * .pi * f * t) * 0.78 + sin(2 * .pi * f * 2.37 * t) * 0.22) * envelope
                value *= (stress == 2 ? 0.9 : stress == 1 ? 0.78 : 0.66) * min(1, max(0, s.volume)) * 28000 / 32768
                clickAge += 1
            }
            return (Float(value), Float(value))
        }
        while beatPosition + 1e-9 >= Double(cycle * 2 * beats) + events[eventIndex].beat {
            let hit = events[eventIndex]
            if hit.choke > 0 {
                for i in voices.indices where voices[i].choke == hit.choke && voices[i].release < 0 { voices[i].release = 96 }
            }
            let local = hit.beat.truncatingRemainder(dividingBy: Double(beats))
            let grouped = abs(local-local.rounded()) < 1e-8 && RhythmLibrary.isGroupStart(Int(local.rounded()),beats)
            let accent = !s.accent ? 1 : abs(local) < 1e-8 ? 1.06 : grouped ? 1.04 : 1
            if let data = bank.samples[hit.sample] { voices.append(Voice(data: data, choke: hit.choke, gain: hit.velocity * accent)) }
            onTrigger?(Double(cycle*2*beats) + hit.beat, hit.sample, sampleCount)
            eventIndex += 1
            if eventIndex == events.count { eventIndex = 0; cycle += 1 }
        }
        var left = 0.0, right = 0.0
        for i in voices.indices.reversed() {
            let pos = voices[i].position
            let gain = voices[i].gain * (voices[i].release < 0 ? 1 : Double(voices[i].release) / 96)
            left += Double(voices[i].data[pos]) * gain; right += Double(voices[i].data[pos+1]) * gain
            voices[i].position += 2
            if voices[i].release > 0 { voices[i].release -= 1 }
            if voices[i].position >= voices[i].data.count || voices[i].release == 0 { voices.remove(at: i) }
        }
        let balance = [1.0, 0.50, 0.57, 1.25, 1.28][pattern]
        let gain = min(1, max(0, s.volume)) * 0.70 * balance
        return (limit(left * gain), limit(right * gain))
    }
}

final class MetronomeEngine {
    private let engine = AVAudioEngine()
    private let lock = NSLock()
    private let synth: RhythmSynth
    private var source: AVAudioSourceNode?
    private var markers: [(Double, Int)] = []
    private(set) var running = false
    var visualBeat = -1
    init(bank: SampleBank, patterns: RhythmCatalog) { synth = RhythmSynth(bank: bank, patterns: patterns); markers.reserveCapacity(16) }
    func configure(_ settings: AudioSettings) { lock.lock(); synth.settings = settings; lock.unlock() }
    func start() throws {
        stop(); lock.lock(); synth.reset(); markers.removeAll(keepingCapacity: true); lock.unlock()
        let format = AVAudioFormat(standardFormatWithSampleRate: 48000, channels: 2)!
        let latency = engine.outputNode.presentationLatency
        let node = AVAudioSourceNode(format: format) { [weak self] _, timestamp, count, audioData -> OSStatus in
            guard let self = self else { return noErr }
            let buffers = UnsafeMutableAudioBufferListPointer(audioData)
            guard buffers.count >= 2, let leftData = buffers[0].mData, let rightData = buffers[1].mData else { return noErr }
            let left = leftData.assumingMemoryBound(to: Float.self), right = rightData.assumingMemoryBound(to: Float.self)
            self.lock.lock(); defer { self.lock.unlock() }
            let host = AVAudioTime.seconds(forHostTime: timestamp.pointee.mHostTime)
            for i in 0..<Int(count) {
                let prior = self.synth.beatCount
                let pair = self.synth.frame(); left[i] = pair.0; right[i] = pair.1
                if self.synth.beatCount != prior {
                    if self.markers.count == 16 { self.markers.removeFirst() }
                    self.markers.append((host + Double(i)/48000 + latency, self.synth.lastBeat))
                }
            }
            return noErr
        }
        engine.attach(node); engine.connect(node, to: engine.mainMixerNode, format: format); source = node
        engine.prepare()
        do { try engine.start(); running = true }
        catch { engine.detach(node); source = nil; throw error }
    }
    func pollBeat() -> Int {
        lock.lock(); defer { lock.unlock() }
        let now = AVAudioTime.seconds(forHostTime: mach_absolute_time())
        while let first = markers.first, first.0 <= now { visualBeat = first.1; markers.removeFirst() }
        return visualBeat
    }
    func stop() {
        engine.stop()
        if let node = source { engine.detach(node); source = nil }
        running = false; visualBeat = -1
        lock.lock(); markers.removeAll(keepingCapacity: true); lock.unlock()
    }
    deinit { stop() }
}
