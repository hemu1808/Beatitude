#if DEVELOPMENT_BUILD && (UNITY_ANDROID || UNITY_IOS)
using System;
using Beatitude.Core.Utilities;
using UnityEngine;

namespace Beatitude.Gameplay.Level
{
    // Device logs only. Do not use the simulation clock to measure real frame stalls.
    internal sealed class MobileFrameReport : IDisposable
    {
        private readonly FrameBudget _minute = new FrameBudget();
        private readonly FrameBudget _session = new FrameBudget();
        private double _previous;
        private int _number;

        public MobileFrameReport() => Application.focusChanged += FocusChanged;
        private void FocusChanged(bool focused) => _previous = 0;
        public void Dispose() => Application.focusChanged -= FocusChanged;

        public void Sample(bool playing)
        {
            if (!playing || !Application.isFocused)
            {
                _previous = 0;
                return;
            }
            double time = Time.realtimeSinceStartupAsDouble;
            if (_previous > 0)
            {
                double dt = time - _previous;
                _minute.Record(dt);
                _session.Record(dt);
                if (_minute.Seconds >= 60)
                {
                    Log(_minute, ++_number);
                    _minute.Reset();
                }
                if (_session.Seconds >= 1200)
                {
                    Log(_session, 0);
                    _session.Reset();
                }
            }
            _previous = time;
        }

        private static void Log(FrameBudget sample, int minute)
        {
            var hz = Screen.currentResolution.refreshRateRatio.value;
            var label = minute > 0 ? $"minute={minute}" : "window=20min";
            Debug.Log(FormattableString.Invariant(
                $"BeatitudeFrames {label} hz={hz:F2} seconds={sample.Seconds:F2} frames={sample.Frames} fps={sample.FramesPerSecond:F2} p50ms={sample.PercentileMs(50):F2} p95ms={sample.PercentileMs(95):F2} p99ms={sample.PercentileMs(99):F2} maxMs={sample.WorstMs:F2} over16ms67={sample.OverBudget}"));
        }
    }
}
#endif
