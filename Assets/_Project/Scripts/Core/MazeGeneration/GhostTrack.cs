using System;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>Timing contract for new personal bests. Older ghosts keep their recorded duration.</summary>
    public static class RaceClock
    {
        public const int Version = 1;
        public const int StepsPerSecond = 50;
        public const float StepSeconds = 1f / StepsPerSecond;

        public static float Seconds(int ticks) => ticks / (float)StepsPerSecond;

        // Render one step behind the simulation. Never extrapolate during a stall.
        public static float Blend(double now, double lastStep) =>
            (float)Math.Max(0d, Math.Min(1d, (now - lastStep) * StepsPerSecond));

        public static float PresentationSeconds(int ticks, float blend) =>
            Math.Max(0f, (ticks - 1 + blend) / StepsPerSecond);
    }

    /// <summary>Position samples in board coordinates. Playback never drives the simulation.</summary>
    public sealed class GhostTrack
    {
        public const int MaxSeconds = 180;
        public const int Rate = 12;
        private const int MaxBytes = (MaxSeconds * Rate + 1) * 2;
        private readonly byte[] _points;
        private readonly bool _readOnly;
        private int _count;
        private float _lastTime, _lastX, _lastY;

        public float Duration => _lastTime;

        public GhostTrack() => _points = new byte[MaxBytes];

        private GhostTrack(byte[] points, float seconds)
        {
            _readOnly = true;
            _points = points;
            _count = points.Length / 2;
            _lastTime = seconds;
        }

        // One byte per axis at 1/16-cell precision, with room for movement near the outer wall.
        private static byte Pack(float coordinate) =>
            (byte)Math.Min(255, Math.Max(0, Math.Round((coordinate + 0.5f) * 16f)));

        public void Record(float seconds, float x, float y)
        {
            if (_readOnly || !(seconds >= _lastTime && seconds <= MaxSeconds)) return;
            bool jump = IsJump(x - _lastX, y - _lastY);
            while (_count <= seconds * Rate && _count < MaxBytes / 2)
            {
                float time = (float)_count / Rate;
                float blend = seconds <= _lastTime || _count == 0 ? 1f :
                    Math.Min(1f, Math.Max(0f, (time - _lastTime) / (seconds - _lastTime)));
                if (jump && _count != 0 && time < seconds) blend = 0f;
                _points[2 * _count] = Pack(_lastX + (x - _lastX) * blend);
                _points[2 * _count + 1] = Pack(_lastY + (y - _lastY) * blend);
                _count++;
            }
            _lastTime = seconds;
            _lastX = x;
            _lastY = y;
        }

        private static bool IsJump(float dx, float dy) => dx * dx + dy * dy > 1f;

        // Keep the last regular tick. B1 already allows one extra pair for a partial tick.
        public string Finish(float x, float y)
        {
            if (_readOnly || _count == 0 || _lastTime <= 0) return null;
            if (_count < MaxBytes / 2 && _lastTime > (float)(_count - 1) / Rate) _count++;
            _points[2 * _count - 2] = Pack(x);
            _points[2 * _count - 1] = Pack(y);
            return Encode();
        }

        public string Encode() => _count < 2 ? null : Convert.ToBase64String(_points, 0, _count * 2);

        public static GhostTrack Decode(string text, float seconds, int size)
        {
            if (string.IsNullOrEmpty(text) || text.Length > ((MaxBytes + 2) / 3) * 4 ||
                !(seconds > 0f && seconds <= MaxSeconds)) return null;
            byte[] points;
            try { points = Convert.FromBase64String(text); }
            catch (FormatException) { return null; }
            if (points.Length < 4 || points.Length % 2 != 0 || points.Length > MaxBytes ||
                Math.Abs(points.Length / 2 - (1 + (int)(seconds * Rate))) > 1) return null;
            foreach (byte position in points)
                if (position > size * 16) return null;
            return new GhostTrack(points, seconds);
        }

        public float FirstVisit(MazeCell cell)
        {
            for (int i = 0; i < _count; i++)
                if (_points[2 * i] / 16 == cell.X && _points[2 * i + 1] / 16 == cell.Y)
                    return _readOnly && i == _count - 1 ? _lastTime : (float)i / Rate;
            return float.PositiveInfinity;
        }

        public (float x, float y) At(float seconds)
        {
            if (_count == 0) return default;
            if (!(seconds > 0)) seconds = 0;
            int last = _count - 1;
            float end = _readOnly ? _lastTime : (float)last / Rate;
            if (seconds >= end)
                return (_points[2 * last] / 16f - .5f, _points[2 * last + 1] / 16f - .5f);
            // Older recordings overwrote the last tick. Their final interval can be
            // longer than 1/12 s, while a newly appended finish can be shorter.
            int a = Math.Min(last - 1, (int)(seconds * Rate));
            int b = a + 1;
            float dx = (_points[2 * b] - _points[2 * a]) / 16f;
            float dy = (_points[2 * b + 1] - _points[2 * a + 1]) / 16f;
            // Portal jumps are discontinuous. Do not glide through intervening walls.
            float start = (float)a / Rate;
            float stop = b == last ? end : (float)b / Rate;
            float t = seconds <= start || IsJump(dx, dy) ? 0f : (seconds - start) / (stop - start);
            return (_points[2 * a] / 16f - 0.5f + dx * t, _points[2 * a + 1] / 16f - 0.5f + dy * t);
        }
    }
}
