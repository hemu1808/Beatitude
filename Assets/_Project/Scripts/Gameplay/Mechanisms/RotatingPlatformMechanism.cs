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
        private float _currentAngleDegrees;
        private float _targetAngleDegrees;
        private bool _isActive;
        private bool _wind;
        private float _hold;
        private ConveyorTile _push;
        public MazeCell Pivot => _pivotCell;

        // The Cloud platform only rotates between existing exits. It never cuts through a wall.
        public static RotatingPlatformMechanism Wind(MazeGrid grid, MazeCell pivot, Direction direction)
        {
            return new RotatingPlatformMechanism("wind", grid, pivot, direction)
            {
                _wind = true, _isActive = true, _hold = 1.6f, _push = new ConveyorTile(direction),
                _targetAngleDegrees = 90f * (int)direction, _currentAngleDegrees = 90f * (int)direction
            };
        }

        public void Carry(IPlayerController player, float deltaTime)
        {
            if (_isActive && _hold > 0 && player?.CurrentCell == _pivotCell)
                _push?.ApplyStay(player, deltaTime);
        }

        /// <inheritdoc />
        public string Id { get; }

        /// <inheritdoc />
        public bool IsActive => _isActive;

        /// <summary>Gets the current cardinal orientation of the bridge.</summary>
        public Direction CurrentOrientation => _currentOrientation;

        /// <summary>Gets the current interpolated rotation angle in degrees.</summary>
        public float CurrentAngleDegrees => _currentAngleDegrees;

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
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (_wind)
            {
                if (!_isActive) return;
                if (_hold > 0)
                {
                    _hold -= deltaTime;
                    if (_hold <= 0) Activate();
                    return;
                }
                _currentAngleDegrees = Mathf.MoveTowards(_currentAngleDegrees, _targetAngleDegrees, 360 * deltaTime);
                if (_currentAngleDegrees == _targetAngleDegrees)
                {
                    _currentAngleDegrees = _targetAngleDegrees = _targetAngleDegrees % 360;
                    _hold = 1.6f;
                }
                return;
            }
            _currentAngleDegrees = Mathf.MoveTowards(_currentAngleDegrees, _targetAngleDegrees, 180f * deltaTime);
        }
    }
}
