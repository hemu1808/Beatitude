using Beatitude.Gameplay.Level;
using UnityEngine;

namespace Beatitude.Gameplay.Player
{
    /// <summary>
    /// Manages the player orb's visual appearance, biome tinting (#7EC8E3 soft cyan default),
    /// and point-light halo intensity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerVisuals : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _orbRenderer;
        [SerializeField] private Color _orbColor = new Color(0.494f, 0.784f, 0.890f, 1.0f); // #7EC8E3
        [SerializeField] private Color _glowColor = new Color(0.659f, 0.875f, 0.937f, 1.0f); // #A8DFEF

        private Material _pearlMaterial;
        private Transform _marble;

        private Vector3 _from, _to;
        private Quaternion _previousRoll = Quaternion.identity, _roll = Quaternion.identity;

        public void RecordStep(Vector3 from, Vector3 to, bool roll)
        {
            _from = from;
            _to = to;
            _previousRoll = _roll;
            Vector3 motion = to - from;
            if (!roll || motion.sqrMagnitude < .0000001f) return;
            float angle = motion.magnitude * Mathf.Rad2Deg / PlayerPhysicsBody.PearlRadius;
            _roll = (Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, motion).normalized) * _roll).normalized;
        }

        public Vector3 Present(float blend)
        {
            Vector3 position = Vector3.Lerp(_from, _to, blend);
            if (_marble != null)
                _marble.SetPositionAndRotation(position + Vector3.up * .28f,
                    Quaternion.Slerp(_previousRoll, _roll, blend));
            return position;
        }

        // Portal jumps, restarts and pauses must never blend across a discontinuity.
        public void Snap(Vector3 position)
        {
            _from = _to = position;
            _previousRoll = _roll;
            Present(1f);
        }

        public void ShowMarble(BiomeColorPalette palette, int skin = 0)
        {
            if (_orbRenderer != null) _orbRenderer.enabled = false;
            if (_pearlMaterial == null)
            {
                var pearl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pearl.name = "Pearl";
                _marble = pearl.transform;
                pearl.transform.SetParent(transform, false);
                pearl.transform.localScale = Vector3.one * (2f * PlayerPhysicsBody.PearlRadius);
                pearl.transform.localPosition = Vector3.up * 0.28f;
                if (pearl.TryGetComponent<SphereCollider>(out var collider))
                {
                    collider.enabled = false;
                    Destroy(collider);
                }
                _pearlMaterial = new Material(Resources.Load<Shader>("Sanctuary/Stone"));
                _pearlMaterial.SetFloat("_Pearl", 1f);
                pearl.GetComponent<MeshRenderer>().sharedMaterial = _pearlMaterial;
            }
            Snap(transform.position);
            _pearlMaterial.SetColor("_Tint", skin switch
            {
                1 => new Color(.15f, .95f, .63f),
                2 => new Color(1f, .46f, .63f),
                3 => new Color(1f, .72f, .18f),
                4 => new Color(.58f, .82f, 1f),
                _ => palette.PlayerOrb
            });
        }

        private void OnDestroy()
        {
            if (_pearlMaterial != null) Destroy(_pearlMaterial);
        }

        /// <summary>Gets the currently applied orb base color.</summary>
        public Color OrbColor => _orbColor;

        /// <summary>Gets the currently applied orb glow color.</summary>
        public Color GlowColor => _glowColor;

        /// <summary>
        /// Applies the orb and glow colors from a <see cref="BiomeColorPalette"/>.
        /// </summary>
        public void ApplyBiomePalette(BiomeColorPalette palette)
        {
            _orbColor = palette.PlayerOrb;
            _glowColor = palette.PlayerGlow;

            if (_orbRenderer != null)
            {
                _orbRenderer.color = _orbColor;
            }
        }
    }
}
