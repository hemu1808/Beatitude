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
        public const float PearlRadius = 0.275f;
        public const float WallThickness = 0.14f;
        private float _orbRadius = PearlRadius;

        // Track the four face normals independently so sliding into a corner can still strike a second wall.
        private const float Separation = 0.002f;
        private int _contacts, _sweepContacts;

        /// <summary>Gets or sets the current 2D position.</summary>
        public Vector2 Position
        {
            get => _position;
            set
            {
                _position = value;
                _contacts = 0;
            }
        }

        /// <summary>Gets the current 2D velocity vector.</summary>
        public Vector2 Velocity => _velocity;

        // The body holds value state plus a reference to the live grid. Copy motion only.
        internal readonly struct Motion
        {
            internal readonly Vector2 Position, Velocity;
            internal readonly float Friction, Drag;
            internal readonly int Contacts;

            internal Motion(PlayerPhysicsBody body)
            {
                Position = body._position;
                Velocity = body._velocity;
                Friction = body._frictionMultiplier;
                Drag = body._dragMultiplier;
                Contacts = body._contacts;
            }
        }

        internal void Restore(Motion motion)
        {
            _position = motion.Position;
            _velocity = motion.Velocity;
            _frictionMultiplier = motion.Friction;
            _dragMultiplier = motion.Drag;
            _contacts = motion.Contacts;
            _sweepContacts = 0;
        }

        /// <summary>Gets the current scalar speed.</summary>
        public float Speed => _velocity.magnitude;

        /// <summary>Only motion along a touching face can produce a sustained scrape.</summary>
        public float WallSlideSpeed => Mathf.Max(
            (_contacts & 3) != 0 ? Mathf.Abs(_velocity.y) : 0f,
            (_contacts & 12) != 0 ? Mathf.Abs(_velocity.x) : 0f);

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
        public void BindMazeGrid(MazeGrid grid, float cellSize = 1.0f, float orbRadius = PearlRadius)
        {
            _mazeGrid = grid;
            _contacts = 0;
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
        /// Steps the physics simulation by <paramref name="deltaTime"/> and reports the strongest new wall impact. Sustained pressure still resolves velocity.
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

            if (_mazeGrid == null)
            {
                _position += _velocity * deltaTime;
                return _position;
            }

            // Keep each sweep shorter than the radius, even during slow frames.
            int steps = Mathf.Max(1, Mathf.CeilToInt(Speed * deltaTime / (_orbRadius * 0.4f)));
            float dt = deltaTime / steps;
            for (int i = 0; i < steps; i++)
            {
                _sweepContacts = 0;
                var next = _position + _velocity * dt;
                int cx = Mathf.RoundToInt(next.x / _cellSize);
                int cy = Mathf.RoundToInt(next.y / _cellSize);
                float half = _cellSize * 0.5f;
                float edge = WallThickness * 0.5f;
                var horizontal = new Vector2(half + edge, edge);
                var vertical = new Vector2(edge, half + edge);
                // Include adjacent wall ends at open intersections. Each segment is owned once.
                for (int y = Mathf.Max(0, cy - 1); y <= Mathf.Min(cy + 1, _mazeGrid.Height - 1); y++)
                for (int x = Mathf.Max(0, cx - 1); x <= Mathf.Min(cx + 1, _mazeGrid.Width - 1); x++)
                {
                    var cell = new MazeCell(x, y);
                    var center = new Vector2(x * _cellSize, y * _cellSize);
                    if (!_mazeGrid.IsConnected(cell, Direction.East))
                        Resolve(center + Vector2.right * half, vertical, ref next, ref hitWall, ref wallNormal, ref impactSpeed);
                    if (!_mazeGrid.IsConnected(cell, Direction.North))
                        Resolve(center + Vector2.up * half, horizontal, ref next, ref hitWall, ref wallNormal, ref impactSpeed);
                    if (x == 0) Resolve(center - Vector2.right * half, vertical, ref next, ref hitWall, ref wallNormal, ref impactSpeed);
                    if (y == 0) Resolve(center - Vector2.up * half, horizontal, ref next, ref hitWall, ref wallNormal, ref impactSpeed);
                }
                _contacts = _sweepContacts;
                _position = next;
            }
            return _position;
        }

        private void Resolve(Vector2 center, Vector2 half, ref Vector2 point, ref bool hit,
            ref Vector2 normal, ref float impact)
        {
            var delta = point - center;
            var offset = delta - new Vector2(Mathf.Clamp(delta.x, -half.x, half.x),
                Mathf.Clamp(delta.y, -half.y, half.y));
            float squared = offset.sqrMagnitude;
            float release = _orbRadius + Separation;
            if (squared > release * release || squared <= 0f) return;
            float distance = Mathf.Sqrt(squared);
            var outward = offset / distance;
            int face = Mathf.Abs(outward.x) > Mathf.Abs(outward.y)
                ? (outward.x > 0 ? 1 : 2)
                : (outward.y > 0 ? 4 : 8);
            if (distance >= _orbRadius)
            {
                // Only retain existing contacts within the tolerance. A near miss must not mute the first hit.
                _sweepContacts |= _contacts & face;
                return;
            }
            point += outward * (_orbRadius - distance);
            float speed = -Vector2.Dot(_velocity, outward);
            if (speed <= 0f)
            {
                _sweepContacts |= _contacts & face;
                return;
            }
            _velocity += speed * outward;
            _sweepContacts |= face;
            if ((_contacts & face) != 0) return;
            hit = true;
            if (speed <= impact) return;
            impact = speed;
            normal = outward;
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
            Position = newPosition;
            _velocity = Vector2.zero;
        }
    }
}
