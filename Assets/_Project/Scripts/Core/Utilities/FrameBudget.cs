using System;

namespace Beatitude.Core.Utilities
{
    /// <summary>Fixed memory histogram for active gameplay. Durations are measured in seconds.</summary>
    public sealed class FrameBudget
    {
        private const int BinsPerMs = 4;
        private readonly int[] _counts = new int[1001];
        public int Frames { get; private set; }
        public double Seconds { get; private set; }
        public int OverBudget { get; private set; }
        public double WorstMs { get; private set; }
        public double FramesPerSecond => Seconds > 0 ? Frames / Seconds : 0;

        public void Record(double seconds)
        {
            if (!(seconds > 0) || double.IsInfinity(seconds)) return;
            Frames++;
            Seconds += seconds;
            if (seconds > 1.0 / 60) OverBudget++;
            double ms = seconds * 1000;
            WorstMs = Math.Max(WorstMs, ms);
            _counts[(int)Math.Min(_counts.Length - 1, Math.Ceiling(ms * BinsPerMs))]++;
        }

        // Upper edge of the nearest rank bin. The overflow bin conservatively reports the maximum.
        public double PercentileMs(int percent)
        {
            if (percent < 1 || percent > 100) throw new ArgumentOutOfRangeException(nameof(percent));
            if (Frames == 0) return 0;
            int rank = (int)Math.Ceiling(Frames * (percent / 100.0));
            for (int i = 0; i < _counts.Length - 1; i++)
                if ((rank -= _counts[i]) <= 0) return i / (double)BinsPerMs;
            return WorstMs;
        }

        public void Reset()
        {
            Array.Clear(_counts, 0, _counts.Length);
            Frames = OverBudget = 0;
            Seconds = WorstMs = 0;
        }
    }

    /// <summary>Sample decorative mesh animation once per 30 Hz interval on constrained devices.</summary>
    public struct EffectCadence
    {
        private int _interval;
        private bool _valid;

        public bool Due(float seconds, bool limit, bool changed)
        {
            int interval = (int)(seconds * 30);
            if (limit && !changed && _valid && interval == _interval) return false;
            _interval = interval;
            _valid = limit;
            return true;
        }
    }
}
