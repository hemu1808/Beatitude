using UnityEngine;

namespace Beatitude.VFX
{
    /// <summary>
    /// Controls the luminous 2D ribbon trail behind the player orb.
    /// Dynamically modulates trail time and width based on normalized orb velocity.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TrailRenderer))]
    public sealed class TrailRenderer2D : MonoBehaviour
    {
        [SerializeField] private float _minTrailTime = 0.08f;
        [SerializeField] private float _maxTrailTime = 0.42f;
        [SerializeField] private float _baseWidth = 0.28f;
        [SerializeField] private Color _orbTrailColor = new Color(0.66f, 0.87f, 0.94f, 0.75f); // #A8DFEF

        private TrailRenderer _trailRenderer;

        private void Awake()
        {
            _trailRenderer = GetComponent<TrailRenderer>();
            ApplyColor(_orbTrailColor);
        }

        /// <summary>
        /// Updates the trail's persistence and width from the player's normalized speed [0, 1].
        /// </summary>
        /// <param name="normalizedSpeed">Normalized player velocity in [0, 1].</param>
        public void UpdateVelocity(float normalizedSpeed)
        {
            if (_trailRenderer == null) return;

            float clamped = Mathf.Clamp01(normalizedSpeed);
            _trailRenderer.time = Mathf.Lerp(_minTrailTime, _maxTrailTime, clamped);
            _trailRenderer.startWidth = _baseWidth * Mathf.Lerp(0.6f, 1.0f, clamped);
            _trailRenderer.endWidth = 0.0f;
        }

        /// <summary>
        /// Applies a new biome glow color to the trail gradient.
        /// </summary>
        public void ApplyColor(Color glowColor)
        {
            _orbTrailColor = glowColor;
            if (_trailRenderer == null) return;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(glowColor, 0.0f),
                    new GradientColorKey(glowColor, 1.0f)
                },
                new[]
                {
                    new GradientAlphaKey(glowColor.a, 0.0f),
                    new GradientAlphaKey(0.0f, 1.0f)
                });
            _trailRenderer.colorGradient = gradient;
        }

        /// <summary>
        /// Clears all existing trail points (e.g., when teleporting through a portal).
        /// </summary>
        public void ClearTrail()
        {
            if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
            }
        }
    }
}
