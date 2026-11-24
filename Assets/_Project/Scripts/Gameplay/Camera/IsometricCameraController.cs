using System;
using Beatitude.Gameplay.Rendering;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;
using VContainer;
using RenderMode = Beatitude.Gameplay.Rendering.RenderMode;

namespace Beatitude.Gameplay.Camera
{
    /// <summary>
    /// Isometric / Orthographic camera controller with SmoothDamp follow, maze bounds clamping,
    /// and trauma-based <see cref="CameraShake"/> subscribed to <see cref="WallCollisionEvent"/>
    /// and <see cref="PlayerPositionChangedEvent"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IsometricCameraController : MonoBehaviour, ICameraController
    {
        [SerializeField] private CameraSettings _settings;

        private CameraShake _shake;
        private Vector3 _targetPosition;
        private Vector3 _smoothVelocity;
        private Bounds _mazeBounds = new Bounds(Vector3.zero, new Vector3(100f, 100f, 100f));
        private bool _hasBounds;

        private ISubscriber<PlayerPositionChangedEvent> _positionSubscriber;
        private ISubscriber<WallCollisionEvent> _collisionSubscriber;
        private IDisposable _subscriptions;

        /// <inheritdoc />
        public Vector3 Position => transform.position;

        /// <summary>Gets the underlying trauma shake model.</summary>
        public CameraShake ShakeModel => _shake;

        /// <summary>Gets or sets the active render mode for plane-aware camera follow (XY in Mode2D, XZ in Mode3D).</summary>
        public RenderMode ActiveRenderMode { get; set; } = RenderMode.Mode2D;

        /// <summary>
        /// Injects camera settings and MessagePipe subscribers via VContainer.
        /// </summary>
        [Inject]
        public void Construct(
            CameraSettings settings = null,
            ISubscriber<PlayerPositionChangedEvent> positionSubscriber = null,
            ISubscriber<WallCollisionEvent> collisionSubscriber = null)
        {
            if (settings != null)
            {
                _settings = settings;
            }

            _positionSubscriber = positionSubscriber;
            _collisionSubscriber = collisionSubscriber;
            InitializeState();
        }

        private void Awake()
        {
            InitializeState();
        }

        private void InitializeState()
        {
            if (_settings == null)
            {
                _settings = ScriptableObject.CreateInstance<CameraSettings>();
            }

            _shake = new CameraShake(_settings.MaxShakeOffset, _settings.TraumaDecayPerSecond);

            _subscriptions?.Dispose();
            var bag = DisposableBag.CreateBuilder();
            _positionSubscriber?.Subscribe(OnPlayerPositionChanged).AddTo(bag);
            _collisionSubscriber?.Subscribe(OnWallCollision).AddTo(bag);
            _subscriptions = bag.Build();
        }

        private void LateUpdate()
        {
            StepCamera(Time.deltaTime);
        }

        /// <summary>
        /// Advances camera follow, bounds clamping, and trauma shake by <paramref name="deltaTime"/> seconds.
        /// </summary>
        public void StepCamera(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            Vector3 desired;
            if (ActiveRenderMode == RenderMode.Mode3D)
            {
                float height = Mathf.Abs(_settings.CameraDistance);
                desired = new Vector3(_targetPosition.x, height, _targetPosition.z + _settings.CameraDistance);
                if (_hasBounds)
                {
                    desired.x = Mathf.Clamp(desired.x, _mazeBounds.min.x, _mazeBounds.max.x);
                    desired.z = Mathf.Clamp(desired.z, _mazeBounds.min.z + _settings.CameraDistance, _mazeBounds.max.z + _settings.CameraDistance);
                }
            }
            else
            {
                desired = new Vector3(_targetPosition.x, _targetPosition.y, _settings.CameraDistance);
                if (_hasBounds)
                {
                    desired.x = Mathf.Clamp(desired.x, _mazeBounds.min.x, _mazeBounds.max.x);
                    desired.y = Mathf.Clamp(desired.y, _mazeBounds.min.y, _mazeBounds.max.y);
                }
            }

            Vector3 smoothed = Vector3.SmoothDamp(
                transform.position,
                desired,
                ref _smoothVelocity,
                _settings.FollowSmoothTime,
                Mathf.Infinity,
                deltaTime);

            Vector3 shakeOffset = _shake.SampleOffset(deltaTime);
            transform.position = smoothed + shakeOffset;
        }

        /// <inheritdoc />
        public void SetTargetPosition(Vector3 targetPosition)
        {
            _targetPosition = targetPosition;
        }

        /// <inheritdoc />
        public void SetMazeBounds(Bounds worldBounds)
        {
            _mazeBounds = worldBounds;
            _hasBounds = true;
        }

        /// <inheritdoc />
        public void AddTrauma(float traumaAmount)
        {
            _shake?.AddTrauma(traumaAmount, _settings != null && _settings.ReducedMotion);
        }

        private void OnPlayerPositionChanged(PlayerPositionChangedEvent evt)
        {
            SetTargetPosition(new Vector3(evt.WorldX, evt.WorldY, evt.WorldZ));
        }

        private void OnWallCollision(WallCollisionEvent evt)
        {
            float trauma = Mathf.Clamp01(evt.ImpactForce / 6.0f) * 0.5f;
            AddTrauma(trauma);
        }

        private void OnDestroy()
        {
            _subscriptions?.Dispose();
        }
    }
}
