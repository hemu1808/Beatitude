using UnityEngine;

namespace Beatitude.Gameplay.Player
{
    /// <summary>
    /// Drives procedural squash-and-stretch on wall impacts and subtle velocity-based rotation
    /// for the player orb.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private float _recoverySpeed = 8.0f;
        [SerializeField] private float _maxSquashFactor = 0.22f;

        private Vector3 _baseScale = Vector3.one;
        private float _currentDeformation;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        /// <summary>
        /// Triggers a squash deformation proportional to <paramref name="impactForce"/>.
        /// </summary>
        public void TriggerImpactSquash(float impactForce)
        {
            float normalized = Mathf.Clamp01(impactForce / 6.0f);
            _currentDeformation = normalized * _maxSquashFactor;
            ApplyScale();
        }

        /// <summary>
        /// Advances elastic scale recovery by <paramref name="deltaTime"/> seconds.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f || _currentDeformation <= 0.0001f)
            {
                return;
            }

            _currentDeformation = Mathf.MoveTowards(_currentDeformation, 0f, _recoverySpeed * deltaTime);
            ApplyScale();
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        private void ApplyScale()
        {
            transform.localScale = new Vector3(
                _baseScale.x * (1f + _currentDeformation),
                _baseScale.y * (1f - _currentDeformation),
                _baseScale.z);
        }
    }
}
