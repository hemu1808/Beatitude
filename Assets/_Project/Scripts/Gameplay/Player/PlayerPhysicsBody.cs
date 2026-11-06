using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using UnityEngine;

namespace Beatitude.Gameplay.Player
{
    /// <summary>
    /// Pure physics simulation model for the marble orb.
    /// Integrates tilt acceleration, surface drag/friction modifiers, external conveyor impulses,
    /// corridor wall constraints against <see cref="MazeGrid"/>, and max-speed clamping so player
    /// movement can be tested deterministically without requiring Rigidbody2D in EditMode.
    /// </summary>
    public sealed class PlayerPhysicsBody
    {
        private Vector2 _position;
        private Vector2 _velocity;
        private float _forceMultiplier = 18.0f;
        private float _maxSpeed = 8.0f;
        private float _baseDrag = 3.2f;
        private float _frictionMultiplier = 1.0f;
        private float _dragMultiplier = 1.0f;
        private MazeGrid _mazeGrid;
        private float _cellSize = 1.0f;
        private float _orbRadius = 0.25f;

        /// <summary>Gets or sets the current 2D position.</summary>
        public Vector2 Position
        {
            get => _position;
            set => _position = value;
        }

        /// <summary>Gets the current 2D velocity vector.</summary>
        public Vector2 Velocity => _velocity;

        /// <summary>Gets the current scalar speed.</summary>
        public float Speed => _velocity.magnitude;

        /// <summary>Gets or sets the base force multiplier applied to tilt input.</summary>
        public float ForceMultiplier
        {
            get => _forceMultiplier;
            set => _forceMultiplier = Mathf.Max(0.1f, value);
        }

        /// <summary>Gets or sets the maximum allowed speed.</summary>
        public float MaxSpeed
        {
            get => _maxSpeed;
            set => _maxSpeed = Mathf.Max(0.5f, value);
        }

        /// <summary>
        /// Binds a <see cref="MazeGrid"/> so <see cref="Step(Vector2,float,out bool,out Vector2,out float)"/>
        /// enforces corridor wall collisions at missing cell connections.
        /// </summary>
        public void BindMazeGrid(MazeGrid grid, float cellSize = 1.0f, float orbRadius = 0.25f)
        {
            _mazeGrid = grid;
            _cellSize = Mathf.Max(0.1f, cellSize);
            _orbRadius = Mathf.Clamp(orbRadius, 0.05f, _cellSize * 0.45f);
        }

        /// <summary>
        /// Steps the physics simulation by <paramref name="deltaTime"/> using the normalized <paramref name="tiltVector"/>.
        /// </summary>
        public Vector2 Step(Vector2 tiltVector, float deltaTime)
        {
            return Step(tiltVector, deltaTime, out _, out _, out _);
        }

        /// <summary>
        /// Steps the physics simulation by <paramref name="deltaTime"/> and outputs wall collision telemetry if a corridor wall was hit.
        /// </summary>
        public Vector2 Step(
            Vector2 tiltVector,
            float deltaTime,
            out bool hitWall,
            out Vector2 wallNormal,
            out float impactSpeed)
        {
            hitWall = false;
            wallNormal = Vector2.zero;
            impactSpeed = 0f;

            if (deltaTime <= 0f)
            {
                return _position;
            }

            Vector2 acceleration = tiltVector * (_forceMultiplier * _frictionMultiplier);
            _velocity += acceleration * deltaTime;

            // Apply linear damping modulated by surface drag (e.g., low on Ice, high on Sand)
            float effectiveDrag = Mathf.Max(0.05f, _baseDrag * _dragMultiplier);
            _velocity *= Mathf.Clamp01(1f - effectiveDrag * deltaTime);

            if (_velocity.sqrMagnitude > _maxSpeed * _maxSpeed)
            {
                _velocity = _velocity.normalized * _maxSpeed;
            }

            Vector2 candidatePos = _position + (_velocity * deltaTime);

            if (_mazeGrid != null)
            {
                int cellX = Mathf.Clamp(Mathf.RoundToInt(_position.x / _cellSize), 0, _mazeGrid.Width - 1);
                int cellY = Mathf.Clamp(Mathf.RoundToInt(_position.y / _cellSize), 0, _mazeGrid.Height - 1);
                var currentCell = new MazeCell(cellX, cellY);

                float centerX = cellX * _cellSize;
                float centerY = cellY * _cellSize;
                float maxOffset = (_cellSize * 0.5f) - _orbRadius;

                if (candidatePos.x > centerX + maxOffset && !_mazeGrid.IsConnected(currentCell, Direction.East))
                {
                    impactSpeed = Mathf.Max(impactSpeed, Mathf.Abs(_velocity.x));
                    candidatePos.x = centerX + maxOffset;
                    _velocity.x = 0f;
                    hitWall = true;
                    wallNormal = Vector2.left;
                }
                else if (candidatePos.x < centerX - maxOffset && !_mazeGrid.IsConnected(currentCell, Direction.West))
                {
                    impactSpeed = Mathf.Max(impactSpeed, Mathf.Abs(_velocity.x));
                    candidatePos.x = centerX - maxOffset;
                    _velocity.x = 0f;
                    hitWall = true;
                    wallNormal = Vector2.right;
                }

                if (candidatePos.y > centerY + maxOffset && !_mazeGrid.IsConnected(currentCell, Direction.North))
                {
                    impactSpeed = Mathf.Max(impactSpeed, Mathf.Abs(_velocity.y));
                    candidatePos.y = centerY + maxOffset;
                    _velocity.y = 0f;
                    hitWall = true;
                    wallNormal = Vector2.down;
                }
                else if (candidatePos.y < centerY - maxOffset && !_mazeGrid.IsConnected(currentCell, Direction.South))
                {
                    impactSpeed = Mathf.Max(impactSpeed, Mathf.Abs(_velocity.y));
                    candidatePos.y = centerY - maxOffset;
                    _velocity.y = 0f;
                    hitWall = true;
                    wallNormal = Vector2.up;
                }
            }

            _position = candidatePos;
            return _position;
        }

        /// <summary>Applies an instantaneous velocity impulse or conveyor push.</summary>
        public void AddImpulse(Vector2 impulse)
        {
            _velocity += impulse;
            if (_velocity.sqrMagnitude > _maxSpeed * _maxSpeed)
            {
                _velocity = _velocity.normalized * _maxSpeed;
            }
        }

        /// <summary>Sets surface friction and drag multipliers from the current tile.</summary>
        public void SetSurfaceModifiers(float frictionMultiplier, float dragMultiplier)
        {
            _frictionMultiplier = Mathf.Max(0.05f, frictionMultiplier);
            _dragMultiplier = Mathf.Max(0.05f, dragMultiplier);
        }

        /// <summary>Halts velocity immediately and snaps to <paramref name="newPosition"/>.</summary>
        public void ResetAt(Vector2 newPosition)
        {
            _position = newPosition;
            _velocity = Vector2.zero;
        }
    }
}
