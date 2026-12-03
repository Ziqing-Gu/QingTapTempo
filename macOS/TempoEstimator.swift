import Foundation

struct TempoResult {
    var bpm = 0.0, low = 0.0, high = 0.0
    var totalTaps = 0, windowCount = 0, usedCount = 0
    var hasTempo: Bool { windowCount > 0 }
    var hasRange: Bool { usedCount >= 3 }
}

final class TempoEstimator {
    private var intervals: [Double] = []
    private var previous: Double?
    private(set) var result = TempoResult()
    func reset() { intervals.removeAll(keepingCapacity: true); previous = nil; result = TempoResult() }
    @discardableResult func tap(_ seconds: Double) -> Bool {
        guard seconds.isFinite else { return false }
        if let prior = previous {
            let delta = seconds - prior
            if delta < 0.08 { return false }
            if delta > 4 { reset() }
            else { intervals.append(delta); if intervals.count > 16 { intervals.removeFirst() } }
        }
        previous = seconds
        result.totalTaps += 1
        result.windowCount = intervals.count
        guard !intervals.isEmpty else { return true }
        let sorted = intervals.sorted()
        let center = Self.quantile(sorted, 0.5)
        let deviations = sorted.map { abs($0 - center) }.sorted()
        let threshold = max(0.025, max(center * 0.15, Self.quantile(deviations, 0.5) * 3))
        let kept = sorted.count < 5 ? sorted : sorted.filter { abs($0 - center) <= threshold }
        result.usedCount = kept.count
        result.bpm = 60 / Self.quantile(kept, 0.5)
        result.low = 60 / Self.quantile(kept, 0.9)
        result.high = 60 / Self.quantile(kept, 0.1)
        return true
    }
    static func quantile(_ sorted: [Double], _ q: Double) -> Double {
        precondition(!sorted.isEmpty)
        let index = Double(sorted.count - 1) * q
        let lower = Int(index.rounded(.down)), upper = Int(index.rounded(.up))
        return sorted[lower] + (sorted[upper] - sorted[lower]) * (index - Double(lower))
    }
}
