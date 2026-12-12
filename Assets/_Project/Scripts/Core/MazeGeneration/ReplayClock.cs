using System;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>One playhead for two recordings, independent of the simulation clock.</summary>
    public sealed class ReplayClock
    {
        public float Duration { get; }
        public float Cursor { get; private set; }
        public bool Playing { get; private set; }
        public float Speed { get; private set; } = 1;

        public ReplayClock(float duration, bool autoplay)
        {
            if (!(duration > 0 && duration <= GhostTrack.MaxSeconds)) throw new ArgumentOutOfRangeException(nameof(duration));
            Duration = duration;
            Playing = autoplay;
        }

        public void Seek(float seconds)
        {
            Playing = false;
            Cursor = seconds > 0 ? Math.Min(Duration, seconds) : 0;
        }

        public void CycleSpeed() => Speed = Speed == 2 ? .5f : Speed * 2;

        public void Toggle()
        {
            if (Cursor >= Duration) Cursor = 0;
            Playing = !Playing;
        }

        public void Step(float delta)
        {
            if (!Playing || !(delta > 0)) return;
            Cursor = Math.Min(Duration, Cursor + delta * Speed);
            if (Cursor >= Duration) Playing = false;
        }
    }
}
