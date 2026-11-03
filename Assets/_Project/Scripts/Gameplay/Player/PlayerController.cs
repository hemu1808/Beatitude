using Beatitude.Audio;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Input;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;
using VContainer;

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
        private IAudioService _audio;
        private IPublisher<PlayerPositionChangedEvent> _positionPublisher;
        private IPublisher<WallCollisionEvent> _collisionPublisher;
        private Rigidbody2D _rigidbody2D;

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
        public int MovesCount => _movesCount;

        /// <summary>
        /// Injects dependencies via VContainer.
        /// </summary>
        [Inject]
        public void Construct(
            IMotionInputProvider input,
            IAudioService audio = null,
            IPublisher<PlayerPositionChangedEvent> positionPublisher = null,
            IPublisher<WallCollisionEvent> collisionPublisher = null)
        {
            _input = input;
            _audio = audio;
            _positionPublisher = positionPublisher;
            _collisionPublisher = collisionPublisher;
        }

        private void Awake()
        {
            _rigidbody2D = GetComponent<Rigidbody2D>();
            _physics.ResetAt(new Vector2(transform.position.x, transform.position.y));
        }

        private void FixedUpdate()
        {
            StepPhysics(Time.fixedDeltaTime);
        }

        /// <summary>
        /// Advances player movement by <paramref name="deltaTime"/> seconds.
        /// Exposed for deterministic EditMode and PlayMode testing.
        /// </summary>
        public void StepPhysics(float deltaTime)
        {
            if (_input == null || deltaTime <= 0f)
            {
                return;
            }

            Vector2 tilt = _input.GetTiltVector();
            Vector2 nextPos = _physics.Step(tilt, deltaTime);

            if (_rigidbody2D != null && Application.isPlaying)
            {
                _rigidbody2D.MovePosition(nextPos);
            }

            transform.position = new Vector3(nextPos.x, nextPos.y, transform.position.z);

            int cellX = Mathf.RoundToInt(nextPos.x / Mathf.Max(0.1f, _cellSize));
            int cellY = Mathf.RoundToInt(nextPos.y / Mathf.Max(0.1f, _cellSize));
            var newCell = new MazeCell(cellX, cellY);

            if (newCell != _currentCell)
            {
                _currentCell = newCell;
                _movesCount++;
            }

            _positionPublisher?.Publish(new PlayerPositionChangedEvent
            {
                CellX = _currentCell.X,
                CellY = _currentCell.Y,
                WorldX = nextPos.x,
                WorldY = nextPos.y,
                WorldZ = transform.position.z,
                Velocity = _physics.Speed
            });

            _audio?.SetMusicSpeed(_physics.Speed / _physics.MaxSpeed);
        }

        /// <inheritdoc />
        public void TeleportTo(Vector3 worldPosition, MazeCell cell)
        {
            _physics.ResetAt(new Vector2(worldPosition.x, worldPosition.y));
            transform.position = worldPosition;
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
