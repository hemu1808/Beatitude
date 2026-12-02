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

        public void ShowMarble(BiomeColorPalette palette)
        {
            if (_orbRenderer != null) _orbRenderer.enabled = false;
            if (_pearlMaterial == null)
            {
                var pearl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pearl.name = "Pearl";
                pearl.transform.SetParent(transform, false);
                pearl.transform.localScale = Vector3.one * 0.55f;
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
            _pearlMaterial.SetColor("_Tint", palette.PlayerOrb);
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
