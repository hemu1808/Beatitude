using System;
using System.Collections.Generic;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Unranked Garden puzzles. South notes and an optional switch arm the bridge.</summary>
    public sealed class GardenDuet
    {
        public enum Stage { Collect, Armed, Turning, Open, Switch }

        // Coordinates of the original Duet. Other layouts use the instance properties below.
        public static readonly MazeCell Plate = new MazeCell(2, 1);
        public static readonly MazeCell Pivot = new MazeCell(2, 2);
        public static readonly MazeCell Landing = new MazeCell(2, 3);
        public const int TurnTicks = 37;
        public const int GateTicks = 25;
        private readonly GardenBoard _board;
        private MazeGrid _grid;
        private ICollectible[] _notes;
        private int _ticks;
        public string Title { get; }
        public Stage Phase { get; private set; }
        public int Par { get; }
        public int CollectionPar { get; }
        public int NoteCount => _board.Notes.Count;
        public (float x, float y) Lily(int index) => _board.Lily(index);
        public int CollectedMask
        {
            get
            {
                int bits = 0;
                if (_notes != null)
                    for (int i = 0; i < _notes.Length; i++)
                        if (_notes[i].IsCollected) bits |= 1 << i;
                return bits;
            }
        }
        public float Progress => _ticks / (float)TurnTicks;
        public MazeCell BridgePlate => _board.Cell(_board.Plate);
        public MazeCell BridgePivot => _board.Cell(_board.Pivot);
        public MazeCell BridgeLanding => _board.Cell(_board.Landing);
        public (MazeCell trigger, MazeCell a, MazeCell b)? Door => _board.Switch < 0 ? null :
            (_board.Cell(_board.Switch), _board.Cell(_board.GateA), _board.Cell(_board.GateB));

        public GardenDuet() : this(GardenBoard.Duet(), CampaignPuzzle.Duet.Title) { }

        internal GardenDuet(GardenBoard board, string title)
        {
            var report = board.Analyze();
            if (!report.Valid) throw new ArgumentException(report.Error, nameof(board));
            _board = board.Copy();
            Title = title;
            Par = report.Direct.Count - 1;
            CollectionPar = report.Collection.Count - 1;
        }

        internal LevelData Level(CampaignPuzzle chapter = null) => new LevelData
        {
            IsChallenge = chapter == null, LevelIndex = chapter?.Index ?? 0,
            Duet = this, Biome = BiomeType.Garden, Width = _board.Size, Height = _board.Size,
            CollectibleCount = _board.Notes.Count, RouteTiming = true, Seed = 20261220
        };

        internal MazeGrid Reset()
        {
            Phase = Door.HasValue ? Stage.Switch : Stage.Collect;
            _ticks = 0;
            _grid = _board.BuildGrid();
            _notes = new ICollectible[_board.Notes.Count];
            for (int i = 0; i < _notes.Length; i++)
                _notes[i] = new CollectibleInstance(new CollectibleData("garden-" + i,
                    CollectibleType.ResonantKey), _board.Cell(_board.Notes[i]));
            return _grid;
        }

        internal IReadOnlyList<ICollectible> RegisterNotes(CollectibleRegistry registry)
        {
            registry.Clear();
            foreach (var note in _notes) registry.Register(note);
            return _notes;
        }

        internal IReadOnlyList<MazeCell> Hint(MazeCell from, bool viaCrystals)
        {
            var path = GardenReport.Solve(_board, from, CollectedMask, Phase != Stage.Switch, viaCrystals);
            // Never paint a hint through an edge while the actual wall or bridge is moving.
            var visible = new List<MazeCell> { from };
            for (int i = 1; i < path.Count; i++)
            {
                if (!_grid.IsConnected(path[i - 1], path[i])) break;
                visible.Add(path[i]);
                if (Phase == Stage.Switch && path[i] == Door.Value.trigger) break;
                if (HasNote(path[i])) break;
            }
            return visible;

            bool HasNote(MazeCell cell)
            {
                foreach (var note in _notes)
                    if (note.Cell == cell && !note.IsCollected) return true;
                return false;
            }
        }

        internal bool Enter(MazeCell cell)
        {
            if (Phase == Stage.Switch && cell == Door.Value.trigger) Phase = Stage.Collect;
            if (Phase == Stage.Collect)
            {
                foreach (var note in _notes)
                    if (note.Cell.Y < _board.River && !note.IsCollected) return false;
                Phase = Stage.Armed;
            }
            if (Phase != Stage.Armed || cell != BridgePlate) return false;
            Phase = Stage.Turning;
            return true;
        }

        internal (Stage phase, int ticks) Capture() => (Phase, _ticks);

        internal void Restore((Stage phase, int ticks) state)
        {
            (Phase, _ticks) = state;
            if (Phase == Stage.Open)
            {
                _grid.Connect(BridgePlate, BridgePivot);
                _grid.Connect(BridgePivot, BridgeLanding);
            }
            else
            {
                _grid.Disconnect(BridgePlate, BridgePivot);
                _grid.Disconnect(BridgePivot, BridgeLanding);
            }
        }

        internal bool Tick()
        {
            if (Phase != Stage.Turning || ++_ticks < TurnTicks) return false;
            Restore((Stage.Open, TurnTicks));
            return true;
        }
    }
}
