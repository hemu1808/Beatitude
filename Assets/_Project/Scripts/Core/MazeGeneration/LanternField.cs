using System;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>Light travels along passages, even around corners. Each board owns its exploration history.</summary>
    public sealed class LanternField
    {
        public enum Light : byte { Unknown, Remembered, Lit }

        // The entire four-step hint stays legible.
        public const int Reach = 4;
        private readonly MazeGrid _grid;
        private readonly Light[] _light;
        private readonly MazeCell[] _queue;
        private int _count;

        public LanternField(MazeGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _light = new Light[grid.CellCount];
            _queue = new MazeCell[grid.CellCount];
        }

        public Light this[MazeCell cell] => _light[Index(cell)];
        private int Index(MazeCell cell) => cell.Y * _grid.Width + cell.X;

        /// <summary>Return true when the renderer needs a new light map. The Void has static passages.</summary>
        public bool MoveTo(MazeCell origin)
        {
            if (!_grid.IsInBounds(origin.X, origin.Y)) return false;
            if (_count > 0 && _queue[0] == origin) return false;

            for (int i = 0; i < _count; i++)
                _light[Index(_queue[i])] = Light.Remembered;

            _queue[0] = origin;
            _count = 1;
            _light[Index(origin)] = Light.Lit;
            int head = 0;
            for (int step = 0; step < Reach && head < _count; step++)
            {
                int stop = _count;
                while (head < stop)
                {
                    var cell = _queue[head++];
                    foreach (var direction in DirectionExtensions.All())
                    {
                        if (!_grid.IsConnected(cell, direction)) continue;
                        var offset = direction.ToVector();
                        var next = new MazeCell(cell.X + offset.X, cell.Y + offset.Y);
                        if (this[next] == Light.Lit) continue;
                        _light[Index(next)] = Light.Lit;
                        _queue[_count++] = next;
                    }
                }
            }
            return true;
        }
    }
}
