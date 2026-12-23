using Beatitude.Audio;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Input;
using Beatitude.Gameplay.Rendering;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;
using VContainer;
using RenderMode = Beatitude.Gameplay.Rendering.RenderMode;

namespace Beatitude.Gameplay.Player
{
    /// <summary>
    /// Wires <see cref="IMotionInputProvider"/> tilt readings into <see cref="PlayerPhysicsBody"/>,
    /// syncs the Transform / optional <see cref="Rigidbody2D"/>, tracks cell transitions,
    /// and publishes <see cref="PlayerPositionChangedEvent"/> and <see cref="WallCollisionEvent"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour, IPlayerController
    {
        [SerializeField] private float _cellSize = 1.0f;

        private readonly PlayerPhysicsBody _physics = new PlayerPhysicsBody();
        private IMotionInputProvider _input;
        private bool _wasRolling;
        private float _lastSlide;
        private IAudioService _audio;
        private IPublisher<PlayerPositionChangedEvent> _positionPublisher;
        private IPublisher<WallCollisionEvent> _collisionPublisher;
        private Rigidbody2D _rigidbody2D;
        private PlayerVisuals _visuals;
        private Beatitude.Systems.Settings.ISettingsService _preferences;

        private MazeCell _currentCell;
        private int _movesCount;

        /// <inheritdoc />
        public Vector3 WorldPosition => transform.position;

        /// <inheritdoc />
        public MazeCell CurrentCell => _currentCell;

        /// <inheritdoc />
        public float Speed => _physics.Speed;

        /// <summary>Gets the underlying pure physics simulation model.</summary>
        public PlayerPhysicsBody PhysicsBody => _physics;

        /// <summary>Gets the total number of discrete cell transitions made by the player.</summary>
        internal System.Action<float, float> RecordInput { get; set; }
        public int MovesCount => _movesCount;

        /// <summary>Gets or sets the active coordinate plane mode (XY for Mode2D, XZ for Mode3D).</summary>
        public RenderMode ActiveRenderMode { get; set; } = RenderMode.Mode2D;

        /// <summary>
        /// Injects dependencies via VContainer.
        /// </summary>
        [Inject]
        public void Construct(
            IMotionInputProvider input,
            IAudioService audio = null,
            IPublisher<PlayerPositionChangedEvent> positionPublisher = null,
            IPublisher<WallCollisionEvent> collisionPublisher = null,
            Beatitude.Systems.Settings.ISettingsService preferences = null)
        {
            _preferences = preferences;
            _input = input;
            _audio = audio;
            _positionPublisher = positionPublisher;
            _collisionPublisher = collisionPublisher;
        }

        // The controller and collision events always expose the authoritative physics position.
        public Vector3 Present(float blend) =>
            _visuals != null && ActiveRenderMode == RenderMode.Mode3D
                ? _visuals.Present(blend) : WorldPosition;

        private void OnDisable()
        {
            _visuals?.Snap(transform.position);
            SetSlide(0f);
        }

        private void SetSlide(float slide)
        {
            if (_lastSlide == slide) return;
            _lastSlide = slide;
            _audio?.SetGlobalParameter(AudioEvents.Param_WallSlide, slide);
        }

        internal void PresentCheckpoint(MazeCell cell, int moves)
        {
            _currentCell = cell;
            _movesCount = moves;
            _wasRolling = false;
            SetSlide(0f);
            var p = _physics.Position;
            transform.position = ActiveRenderMode == RenderMode.Mode3D
                ? new Vector3(p.x, transform.position.y, p.y)
                : new Vector3(p.x, p.y, transform.position.z);
            _visuals?.Snap(transform.position);
        }

        private void Awake()
        {
            _visuals = GetComponent<PlayerVisuals>();
            _rigidbody2D = GetComponent<Rigidbody2D>();
            _physics.ResetAt(new Vector2(transform.position.x, transform.position.y));
        }

        /// <summary>
        /// Binds the active <see cref="MazeGrid"/> to enforce corridor wall collisions.
        /// </summary>
        public void BindMazeGrid(MazeGrid grid)
        {
            _movesCount = 0;
            _physics.BindMazeGrid(grid, _cellSize);
        }

        /// <summary>
        /// Advances player movement by <paramref name="deltaTime"/> seconds.
        /// Exposed for deterministic EditMode and PlayMode testing.
        /// </summary>
        public void StepPhysics(float deltaTime)
        {
            // Keep cell entry events ordered even on a frame spanning several fixed steps.
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            while (deltaTime > 0.025f)
            {
                StepPhysics(0.02f);
                if (!enabled) return;
                deltaTime -= 0.02f;
            }
            if (_input == null || deltaTime <= 0f)
            {
                return;
            }

            Vector2 tilt = _input.GetTiltVector();
            if (ActiveRenderMode == RenderMode.Mode3D && UnityEngine.Camera.main is UnityEngine.Camera camera)
            {
                var aligned = Quaternion.Euler(0f, camera.transform.eulerAngles.y, 0f) * new Vector3(tilt.x, 0f, tilt.y);
                tilt = new Vector2(aligned.x, aligned.z);
            }
            RecordInput?.Invoke(tilt.x, tilt.y);
            Vector2 nextPos = _physics.Step(tilt, deltaTime, out bool hitWall, out Vector2 wallNormal, out float impactSpeed);

            Vector3 worldPos;
            if (ActiveRenderMode == RenderMode.Mode3D)
            {
                worldPos = new Vector3(nextPos.x, transform.position.y, nextPos.y);
                _visuals?.RecordStep(transform.position, worldPos, _preferences?.ReducedMotion != true);
                transform.position = worldPos;
            }
            else
            {
                worldPos = new Vector3(nextPos.x, nextPos.y, transform.position.z);
                if (_rigidbody2D != null && Application.isPlaying)
                {
                    _rigidbody2D.MovePosition(nextPos);
                }
                else
                {
                    transform.position = worldPos;
                }
            }

            int cellX = Mathf.RoundToInt(nextPos.x / Mathf.Max(0.1f, _cellSize));
            int cellY = Mathf.RoundToInt(nextPos.y / Mathf.Max(0.1f, _cellSize));
            var newCell = new MazeCell(cellX, cellY);
            bool cellChanged = newCell != _currentCell;

            if (cellChanged)
            {
                _currentCell = newCell;
                _movesCount++;
            }

            SetSlide(_physics.WallSlideSpeed / _physics.MaxSpeed);
            if (hitWall && impactSpeed > 0.25f)
            {
                _collisionPublisher?.Publish(new WallCollisionEvent
                {
                    CellX = _currentCell.X,
                    CellY = _currentCell.Y,
                    NormalX = wallNormal.x,
                    NormalY = wallNormal.y,
                    ImpactForce = impactSpeed
                });
            }

            // One final sample tells the music engine the pearl has stopped.
            bool rolling = _physics.Speed > .001f;
            if (cellChanged || rolling || _wasRolling)
            {
                _positionPublisher?.Publish(new PlayerPositionChangedEvent
                {
                    CellX = _currentCell.X,
                    CellY = _currentCell.Y,
                    WorldX = worldPos.x,
                    WorldY = worldPos.y,
                    WorldZ = worldPos.z,
                    Velocity = _physics.Speed
                });
            }

            _wasRolling = rolling;
            if (_positionPublisher == null) _audio?.SetMusicSpeed(_physics.Speed / _physics.MaxSpeed);
        }

        /// <inheritdoc />
        public void TeleportTo(Vector3 worldPosition, MazeCell cell)
        {
            Vector2 physicsPos = ActiveRenderMode == RenderMode.Mode3D
                ? new Vector2(worldPosition.x, worldPosition.z)
                : new Vector2(worldPosition.x, worldPosition.y);

            SetSlide(0f);
            _physics.ResetAt(physicsPos);
            transform.position = worldPosition;
            _visuals?.Snap(worldPosition);
            _currentCell = cell;
        }

        /// <inheritdoc />
        public void ApplyExternalForce(Vector2 force)
        {
            _physics.AddImpulse(force);
        }

        /// <inheritdoc />
        public void SetSurfaceModifiers(float frictionMultiplier, float dragMultiplier)
        {
            _physics.SetSurfaceModifiers(frictionMultiplier, dragMultiplier);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision == null || collision.contactCount == 0)
            {
                return;
            }

            ContactPoint2D contact = collision.GetContact(0);
            float impact = collision.relativeVelocity.magnitude;

            _collisionPublisher?.Publish(new WallCollisionEvent
            {
                CellX = _currentCell.X,
                CellY = _currentCell.Y,
                NormalX = contact.normal.x,
                NormalY = contact.normal.y,
                ImpactForce = impact
            });
        }
    }
}
