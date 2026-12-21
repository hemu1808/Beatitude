using Beatitude.Core.MazeGeneration;
using UnityEngine;

namespace Beatitude.Gameplay.Mechanisms
{
    /// <summary>
    /// Architectural sliding wall mechanism that dynamically opens a passage between two adjacent
    /// <see cref="MazeCell"/> coordinates on a <see cref="MazeGrid"/> when activated.
    /// </summary>
    public sealed class MovingWallMechanism : IMechanism
    {
        private readonly MazeGrid _grid;
        private readonly MazeCell _cellA;
        private readonly MazeCell _cellB;
        private readonly float _slideDurationSeconds;
        private float _openProgress;
        private bool _isActive;

        /// <inheritdoc />
        public string Id { get; }

        /// <inheritdoc />
        public bool IsActive => _isActive;

        /// <summary>Gets the normalized slide progress [0 = closed, 1 = fully open].</summary>
        public float OpenProgress => _openProgress;

        internal void RestoreProgress(float progress)
        {
            _openProgress = progress;
            if (!_isActive) _grid.Disconnect(_cellA, _cellB);
        }

        public MovingWallMechanism(
            string id,
            MazeGrid grid,
            MazeCell cellA,
            MazeCell cellB,
            float slideDurationSeconds = 0.5f)
        {
            Id = id ?? "MovingWall";
            _grid = grid;
            _cellA = cellA;
            _cellB = cellB;
            _slideDurationSeconds = Mathf.Max(0.05f, slideDurationSeconds);
        }

        /// <inheritdoc />
        public void Activate()
        {
            _isActive = true;
            _grid?.Connect(_cellA, _cellB);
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
            float target = _isActive ? 1f : 0f;
            _openProgress = Mathf.MoveTowards(_openProgress, target, deltaTime / _slideDurationSeconds);
        }
    }
}
