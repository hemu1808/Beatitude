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
        private readonly int _openingTicks;
        private int _elapsedTicks;
        private bool _isActive;

        /// <inheritdoc />
        public string Id { get; }

        /// <inheritdoc />
        public bool IsActive => _isActive;

        /// <summary>Gets the normalized slide progress [0 = closed, 1 = fully open].</summary>
        public bool Passable => _grid != null && _grid.IsConnected(_cellA, _cellB);
        public float OpenProgress => _openProgress;

        internal void RestoreProgress(float progress)
        {
            _openProgress = progress;
            _elapsedTicks = Mathf.RoundToInt(progress * _openingTicks);
            if (_isActive && _elapsedTicks >= _openingTicks) _grid.Connect(_cellA, _cellB);
            else _grid.Disconnect(_cellA, _cellB);
        }

        public MovingWallMechanism(
            string id,
            MazeGrid grid,
            MazeCell cellA,
            MazeCell cellB,
            float slideDurationSeconds = 0.5f, int openingTicks = 0)
        {
            Id = id ?? "MovingWall";
            _grid = grid;
            _cellA = cellA;
            _cellB = cellB;
            _slideDurationSeconds = Mathf.Max(0.05f, slideDurationSeconds);
            _openingTicks = Mathf.Max(0, openingTicks);
        }

        /// <inheritdoc />
        public void Activate()
        {
            _isActive = true;
            // B1 boards retain their original immediate opening. Authored doors wait for the final tick.
            if (_elapsedTicks >= _openingTicks) _grid?.Connect(_cellA, _cellB);
        }

        /// <inheritdoc />
        public void Deactivate()
        {
            _isActive = false;
            if (_openingTicks > 0) _grid?.Disconnect(_cellA, _cellB);
        }

        /// <inheritdoc />
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (_openingTicks > 0)
            {
                if (_isActive && _elapsedTicks < _openingTicks)
                {
                    _elapsedTicks++;
                    if (_elapsedTicks == _openingTicks) _grid?.Connect(_cellA, _cellB);
                }
                else if (!_isActive && _elapsedTicks > 0) _elapsedTicks--;
                _openProgress = _elapsedTicks / (float)_openingTicks;
                return;
            }
            float target = _isActive ? 1f : 0f;
            _openProgress = Mathf.MoveTowards(_openProgress, target, deltaTime / _slideDurationSeconds);
        }
    }
}
