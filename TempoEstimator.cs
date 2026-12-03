using System;
using System.Collections.Generic;
using System.Linq;

namespace QingTapTempo
{
    public sealed class TempoResult
    {
        public double Bpm, Low, High;
        public int TotalTaps, WindowCount, UsedCount;
        public bool HasTempo { get { return WindowCount > 0; } }
        public bool HasRange { get { return UsedCount >= 3; } }
    }

    public enum TapOutcome { First, Accepted, Ignored, Restarted }

    public sealed class TempoEstimator
    {
        public const int WindowSize = 16;
        private readonly List<double> intervals = new List<double>();
        private double? previous;
        private int totalTaps;
        public TempoResult Result { get; private set; }
        public TempoEstimator() { Reset(); }
        public void Reset()
        {
            intervals.Clear(); previous = null; totalTaps = 0;
            Result = new TempoResult();
        }
        public TapOutcome Tap(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds)) return TapOutcome.Ignored;
            if (!previous.HasValue)
            {
                previous = seconds; totalTaps = 1; Recompute(); return TapOutcome.First;
            }
            double delta = seconds - previous.Value;
            if (delta < 0.08) return TapOutcome.Ignored;
            if (delta > 4.0)
            {
                Reset(); previous = seconds; totalTaps = 1; Recompute(); return TapOutcome.Restarted;
            }
            previous = seconds; totalTaps++;
            intervals.Add(delta);
            if (intervals.Count > WindowSize) intervals.RemoveAt(0);
            Recompute(); return TapOutcome.Accepted;
        }
        private void Recompute()
        {
            TempoResult result = new TempoResult { TotalTaps = totalTaps, WindowCount = intervals.Count };
            if (intervals.Count == 0) { Result = result; return; }
            double[] sorted = intervals.OrderBy(x => x).ToArray();
            double center = Quantile(sorted, 0.5);
            double[] deviations = sorted.Select(x => Math.Abs(x - center)).OrderBy(x => x).ToArray();
            double threshold = Math.Max(0.025, Math.Max(center * 0.15, Quantile(deviations, 0.5) * 3.0));
            double[] kept = sorted.Length < 5 ? sorted : sorted.Where(x => Math.Abs(x - center) <= threshold).ToArray();
            result.UsedCount = kept.Length;
            result.Bpm = 60.0 / Quantile(kept, 0.5);
            result.Low = 60.0 / Quantile(kept, 0.9);
            result.High = 60.0 / Quantile(kept, 0.1);
            Result = result;
        }
        public static double Quantile(double[] sorted, double q)
        {
            if (sorted.Length == 0) throw new ArgumentException("Empty sample");
            double index = (sorted.Length - 1) * q;
            int lower = (int)Math.Floor(index), upper = (int)Math.Ceiling(index);
            return sorted[lower] + (sorted[upper] - sorted[lower]) * (index - lower);
        }
    }
}
