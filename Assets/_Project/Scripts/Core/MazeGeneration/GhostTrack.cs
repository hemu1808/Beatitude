using System;

namespace Beatitude.Core.MazeGeneration
{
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

        public GhostTrack() => _points = new byte[MaxBytes];

        private GhostTrack(byte[] points)
        {
            _readOnly = true;
            _points = points;
            _count = points.Length / 2;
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

        // Align the final quantized sample with the actual crossing even between 12 Hz ticks.
        public string Finish(float x, float y)
        {
            if (_readOnly || _count < 2) return null;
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
            return new GhostTrack(points);
        }

        public float FirstVisit(MazeCell cell)
        {
            for (int i = 0; i < _count; i++)
                if (_points[2 * i] / 16 == cell.X && _points[2 * i + 1] / 16 == cell.Y)
                    return (float)i / Rate;
            return float.PositiveInfinity;
        }

        public (float x, float y) At(float seconds)
        {
            if (_count == 0) return default;
            float frame = Math.Max(0f, Math.Min(_count - 1, seconds * Rate));
            int a = (int)frame;
            int b = Math.Min(a + 1, _count - 1);
            float dx = (_points[2 * b] - _points[2 * a]) / 16f;
            float dy = (_points[2 * b + 1] - _points[2 * a + 1]) / 16f;
            // Portal jumps are discontinuous. Do not glide through intervening walls.
            float t = IsJump(dx, dy) ? 0f : frame - a;
            return (_points[2 * a] / 16f - 0.5f + dx * t, _points[2 * a + 1] / 16f - 0.5f + dy * t);
        }
    }
}
