using UnityEngine;

namespace Beatitude.Gameplay.Camera
{
    /// <summary>
    /// ScriptableObject configuration for <see cref="IsometricCameraController"/>.
    /// Supports both 2D orthographic follow and 3D isometric perspective (30° pitch, 45° yaw).
    /// </summary>
    [CreateAssetMenu(fileName = "CameraSettings", menuName = "Beatitude/Camera/Camera Settings")]
    public sealed class CameraSettings : ScriptableObject
    {
        [SerializeField] private float _followSmoothTime = 0.18f;
        [SerializeField] private float _orthographicSize = 6.5f;
        [SerializeField] private Vector3 _isometricEulerAngles = new Vector3(30f, 45f, 0f);
        [SerializeField] private float _cameraDistance = -12f;
        [SerializeField] private float _maxShakeOffset = 0.28f;
        [SerializeField] private float _traumaDecayPerSecond = 1.6f;
        [SerializeField] private bool _reducedMotion;

        public float FollowSmoothTime => _followSmoothTime;
        public float OrthographicSize => _orthographicSize;
        public Vector3 IsometricEulerAngles => _isometricEulerAngles;
        public float CameraDistance => _cameraDistance;
        public float MaxShakeOffset => _maxShakeOffset;
        public float TraumaDecayPerSecond => _traumaDecayPerSecond;

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set => _reducedMotion = value;
        }
    }
}
