using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using UnityEngine;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Tiles.SpecialTiles;

namespace Beatitude.Gameplay.Mechanisms
{
    /// <summary>
    /// Monument Valley-inspired rotating bridge platform that rotates 90 degrees upon activation
    /// and connects the pivot cell along its new orientation.
    /// </summary>
    public sealed class RotatingPlatformMechanism : IMechanism
    {
        private readonly MazeGrid _grid;
        private readonly MazeCell _pivotCell;
        private Direction _currentOrientation;
        private double _currentAngleDegrees;
        private float _targetAngleDegrees;
        private bool _isActive;
        private bool _wind;
        private const double HoldSeconds = 1.6;
        private double _hold;
        private ConveyorTile _push;
        public MazeCell Pivot => _pivotCell;

        internal (Direction direction, double angle, float target, double hold) Capture() =>
            (_currentOrientation, _currentAngleDegrees, _targetAngleDegrees, _hold);

        internal void Restore((Direction direction, double angle, float target, double hold) state)
        {
            (_currentOrientation, _currentAngleDegrees, _targetAngleDegrees, _hold) = state;
            _push = new ConveyorTile(_currentOrientation);
        }

        // The Cloud platform only rotates between existing exits. It never cuts through a wall.
        public static RotatingPlatformMechanism Wind(MazeGrid grid, MazeCell pivot, Direction direction)
        {
            return new RotatingPlatformMechanism("wind", grid, pivot, direction)
            {
                _wind = true, _isActive = true, _hold = HoldSeconds, _push = new ConveyorTile(direction),
                _targetAngleDegrees = 90f * (int)direction, _currentAngleDegrees = 90f * (int)direction
            };
        }

        /// <inheritdoc />
        public string Id { get; }

        /// <inheritdoc />
        public bool IsActive => _isActive;

        /// <summary>Gets the current cardinal orientation of the bridge.</summary>
        public Direction CurrentOrientation => _currentOrientation;

        /// <summary>Gets the current interpolated rotation angle in degrees.</summary>
        public float CurrentAngleDegrees => (float)_currentAngleDegrees;

        public RotatingPlatformMechanism(
            string id,
            MazeGrid grid,
            MazeCell pivotCell,
            Direction initialOrientation = Direction.North)
        {
            Id = id ?? "RotatingPlatform";
            _grid = grid;
            _pivotCell = pivotCell;
            _currentOrientation = initialOrientation;
        }

        /// <inheritdoc />
        public void Activate()
        {
            _isActive = true;
            if (_wind)
            {
                _hold = 0;
                for (int i = 0; i < 4; i++)
                {
                    _currentOrientation = _currentOrientation.TurnRight();
                    _targetAngleDegrees += 90;
                    if (_grid.IsConnected(_pivotCell, _currentOrientation)) break;
                }
                _push = new ConveyorTile(_currentOrientation);
                return;
            }
            _currentOrientation = _currentOrientation.TurnRight();
            _targetAngleDegrees += 90f;

            _grid?.Connect(_pivotCell, _currentOrientation);
            _grid?.Connect(_pivotCell, _currentOrientation.Opposite());
        }

        /// <inheritdoc />
        public void Deactivate()
        {
            _isActive = false;
        }

        /// <inheritdoc />
        public void Tick(float deltaTime) => Tick(deltaTime, null);

        public void Tick(float deltaTime, IPlayerController player)
        {
            if (!(deltaTime > 0f) || float.IsInfinity(deltaTime)) return;
            if (!_wind)
            {
                _currentAngleDegrees = Mathf.MoveTowards(CurrentAngleDegrees, _targetAngleDegrees, 180f * deltaTime);
                return;
            }
            if (!_isActive) return;

            // A quarter turn takes 12.5 simulation ticks. Split the boundary tick so
            // neither the turn nor the push gains a full tick on each transition.
            double remaining = deltaTime;
            while (remaining > 0)
            {
                if (_hold > 0)
                {
                    double held = System.Math.Min(_hold, remaining);
                    if (player?.CurrentCell == _pivotCell) _push.ApplyStay(player, (float)held);
                    _hold -= held;
                    remaining -= held;
                    if (_hold <= 0) Activate();
                }
                else
                {
                    double turn = (_targetAngleDegrees - _currentAngleDegrees) / 360;
                    if (remaining < turn)
                    {
                        _currentAngleDegrees += remaining * 360;
                        break;
                    }
                    remaining -= turn;
                    _targetAngleDegrees %= 360;
                    _currentAngleDegrees = _targetAngleDegrees;
                    _hold = HoldSeconds;
                }
            }
        }
    }
}
