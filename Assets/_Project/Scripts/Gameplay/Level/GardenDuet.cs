using System;
using System.Collections.Generic;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Standalone Garden puzzle. Two notes arm the gold plate on the south bank.</summary>
    public sealed class GardenDuet
    {
        public enum Stage { Collect, Armed, Turning, Open }

        public static readonly MazeCell Plate = new MazeCell(2, 1);
        public static readonly MazeCell Pivot = new MazeCell(2, 2);
        public static readonly MazeCell Landing = new MazeCell(2, 3);
        public const int TurnTicks = 37; // 740 ms at 50 Hz, one untensioned Garden pulse.
        private const int Size = 5;
        private readonly MazeSolver _solver = new MazeSolver();
        private MazeGrid _grid;
        private ICollectible[] _notes;
        private int _ticks;
        public Stage Phase { get; private set; }
        public int Par { get; private set; }
        public float Progress => _ticks / (float)TurnTicks;

        internal LevelData Level() => new LevelData
        {
            Duet = this, Biome = BiomeType.Garden, Width = Size, Height = Size,
            CollectibleCount = 2, RouteTiming = true, Seed = 20261220
        };

        internal MazeGrid Reset()
        {
            Phase = Stage.Collect;
            _ticks = 0;
            _grid = new MazeGrid(Size, Size);
            _grid.SetStart(2, 0);
            _grid.SetEnd(2, 4);
            // Two loops along the banks. The water row has no edges until the deck locks.
            for (int x = 0; x < Size - 1; x++)
                for (int y = 0; y < Size; y++)
                    if (y != Pivot.Y) _grid.Connect(new MazeCell(x, y), Direction.East);
            foreach (int x in new[] { 0, 4 })
            {
                _grid.Connect(new MazeCell(x, 0), Direction.North);
                _grid.Connect(new MazeCell(x, 3), Direction.North);
            }
            _grid.Connect(new MazeCell(2, 0), Plate);
            _notes = new ICollectible[]
            {
                new CollectibleInstance(new CollectibleData("garden-west", CollectibleType.ResonantKey), new MazeCell(0, 1)),
                new CollectibleInstance(new CollectibleData("garden-east", CollectibleType.ResonantKey), new MazeCell(4, 1))
            };
            var start = _grid.StartCell.GetOrElse(default);
            var exit = _grid.EndCell.GetOrElse(default);
            Par = Math.Min(Via(start, 0), Via(start, 1)) + 2 + Moves(Landing, exit);
            return _grid;
        }

        internal IReadOnlyList<ICollectible> RegisterNotes(CollectibleRegistry registry)
        {
            registry.Clear();
            foreach (var note in _notes) registry.Register(note);
            return _notes;
        }

        private int Moves(MazeCell from, MazeCell to)
        {
            int length = _solver.GetPathLength(_grid, from, to);
            if (length == 0) throw new InvalidOperationException("A Garden Duet objective is unreachable.");
            return length - 1;
        }

        private int Via(MazeCell from, int first)
        {
            var a = _notes[first].Cell;
            var b = _notes[1 - first].Cell;
            return Moves(from, a) + Moves(a, b) + Moves(b, Plate);
        }

        internal IReadOnlyList<MazeCell> Hint(MazeCell from)
        {
            MazeCell goal;
            if (Phase == Stage.Open) goal = _grid.EndCell.GetOrElse(default);
            else if (Phase != Stage.Collect) goal = Plate;
            else if (_notes[0].IsCollected) goal = _notes[1].Cell;
            else if (_notes[1].IsCollected) goal = _notes[0].Cell;
            else goal = _notes[Via(from, 0) <= Via(from, 1) ? 0 : 1].Cell;
            return _solver.SolveFrom(_grid, from, goal).GetOrElse(Array.Empty<MazeCell>());
        }

        internal bool Enter(MazeCell cell)
        {
            if (Phase == Stage.Collect && _notes[0].IsCollected && _notes[1].IsCollected)
                Phase = Stage.Armed;
            if (Phase != Stage.Armed || cell != Plate) return false;
            Phase = Stage.Turning;
            return true;
        }

        internal (Stage phase, int ticks) Capture() => (Phase, _ticks);

        internal void Restore((Stage phase, int ticks) state)
        {
            (Phase, _ticks) = state;
            if (Phase == Stage.Open)
            {
                _grid.Connect(Plate, Pivot);
                _grid.Connect(Pivot, Landing);
            }
            else
            {
                _grid.Disconnect(Plate, Pivot);
                _grid.Disconnect(Pivot, Landing);
            }
        }

        internal bool Tick()
        {
            if (Phase != Stage.Turning || ++_ticks < TurnTicks) return false;
            _grid.Connect(Plate, Pivot);
            _grid.Connect(Pivot, Landing);
            Phase = Stage.Open;
            return true;
        }
    }
}
