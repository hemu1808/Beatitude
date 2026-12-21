using System;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Scoring;
using Beatitude.Core.Sound;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Mechanisms;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Tiles.SpecialTiles;

namespace Beatitude.Gameplay.Level
{
    /// <summary>One in-memory checkpoint, scoped to the board instance that created it.</summary>
    public sealed class PracticeSession
    {
        private readonly LevelController _level;
        private readonly MazeGrid _grid;
        private readonly PlayerPhysicsBody _body;
        private readonly MazeRace _race;
        private readonly Action _onRestore;

        internal PracticeSession(LevelController level, PlayerPhysicsBody body, MazeRace race, Action onRestore)
        {
            _level = level;
            _grid = level.CurrentGrid;
            _body = body;
            _race = race;
            _onRestore = onRestore;
        }

        private bool _ended;
        internal void End() => _ended = true;

        private bool Current => !_ended && _level.OwnsGrid(_grid);
        public bool CanMark => Current && !_level.IsCompleted;
        public bool Active => Current && _level.HasCheckpoint;
        public int Ticks => Active ? _level.CheckpointTicks : 0;

        public bool Mark()
        {
            if (!CanMark) return false;
            _level.CaptureCheckpoint(_body);
            _race.BeginPractice();
            return true;
        }

        public bool Retry()
        {
            if (!Active) return false;
            _level.RestoreCheckpoint(_body);
            var position = _body.Position;
            _race.Sample(_level.ElapsedTimeSeconds, position.x, position.y);
            _onRestore?.Invoke();
            return true;
        }
    }

    public sealed partial class LevelController
    {
        internal bool OwnsGrid(MazeGrid grid) => !_disposed && grid != null && grid == CurrentGrid;

        private sealed class Checkpoint
        {
            public int Ticks, Moves, Optimal;
            public MazeCell Cell;
            public PlayerPhysicsBody.Motion Motion;
            public ComboMultiplier Combo;
            public bool[] Pickups;
            public PortalTile[] Portals;
            public bool GateActive;
            public float GateProgress;
            public (Direction direction, double angle, float target, double hold) Wind;
            public (GardenDuet.Stage phase, int ticks) Duet;
        }

        private Checkpoint _checkpoint;
        internal bool HasCheckpoint => _checkpoint != null && !_disposed;
        internal int CheckpointTicks => _checkpoint.Ticks;
        internal MazeCell CheckpointCell => _checkpoint.Cell;
        internal int CheckpointMoves => _checkpoint.Moves;

        internal void CaptureCheckpoint(PlayerPhysicsBody body)
        {
            var point = new Checkpoint
            {
                Ticks = ElapsedTicks, Moves = _movesUsed, Optimal = _optimalLength, Cell = _lastPlayerCell,
                Motion = new PlayerPhysicsBody.Motion(body), Combo = _combo.Snapshot(),
                Pickups = new bool[_crystals.Count], Portals = new PortalTile[_portals.Count],
                GateActive = Gate?.IsActive == true, GateProgress = Gate?.OpenProgress ?? 0,
                Wind = Wind?.Capture() ?? default, Duet = Duet?.Capture() ?? default
            };
            for (int i = 0; i < _crystals.Count; i++) point.Pickups[i] = _crystals[i].IsCollected;
            int index = 0;
            foreach (var portal in _portals.Values) point.Portals[index++] = portal.Snapshot();
            _checkpoint = point;
        }

        // Restore the existing graph in place so collision, route previews and the view agree.
        // Do not replay the cell-entry events. They would trigger sounds and count moves twice.
        internal void RestoreCheckpoint(PlayerPhysicsBody body)
        {
            var point = _checkpoint;
            ElapsedTicks = point.Ticks;
            _movesUsed = point.Moves;
            _optimalLength = point.Optimal;
            _lastPlayerCell = point.Cell;
            _isCompleted = false;
            _combo = point.Combo.Snapshot();
            for (int i = 0; i < _crystals.Count; i++)
                ((CollectibleInstance)_crystals[i]).RestoreCollected(point.Pickups[i]);
            _portals.Clear();
            foreach (var portal in point.Portals) RegisterPortal(portal.Snapshot());
            if (Gate != null)
            {
                foreach (var mechanism in _mechanisms)
                    if (mechanism is PressurePlateMechanism plate)
                    {
                        if (point.GateActive) plate.Activate();
                        else plate.Deactivate();
                    }
                Gate.RestoreProgress(point.GateProgress);
            }
            Wind?.Restore(point.Wind);
            Duet?.Restore(point.Duet);
            _crystalRoute = null;
            _crystalHint.Clear();
            body.Restore(point.Motion);
            var cell = point.Cell;
            Contact(cell, _iceCells.Contains(cell) ? PearlSurface.Ice : _sandCells.Contains(cell) ? PearlSurface.Sand :
                Wind?.Pivot == cell ? PearlSurface.Wind : PearlSurface.Stone);
        }
    }
}
