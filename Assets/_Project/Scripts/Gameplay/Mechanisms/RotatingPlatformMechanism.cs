using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using UnityEngine;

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
            _currentAngleDegrees = Mathf.MoveTowards(_currentAngleDegrees, _targetAngleDegrees, 180f * deltaTime);
        }
    }
}
