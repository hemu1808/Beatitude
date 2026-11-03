using System;
using System.Collections.Generic;
using UnityEngine;

namespace Beatitude.VFX
{
    /// <summary>
    /// Catalog of Addressable VFX keys and procedural particle presets.
    /// Ensures zero hardcoded string literals when spawning visual effects.
    /// </summary>
    [CreateAssetMenu(fileName = "ParticleLibrary", menuName = "Beatitude/VFX/Particle Library")]
    public sealed class ParticleLibrary : ScriptableObject
    {
        public const string KeyCollectOrb = "VFX/Collect_Orb";
        public const string KeyLevelComplete = "VFX/Level_Complete";
        public const string KeyPortalShimmer = "VFX/Portal_Shimmer";
        public const string KeyWallImpact = "VFX/Wall_Impact";

        /// <summary>
        /// Serializable descriptor for a particle effect preset.
        /// </summary>
        [Serializable]
        public struct ParticlePreset
        {
            public string Key;
            public string AddressablePath;
            public Color PrimaryColor;
            public int BurstCount;
            public float LifetimeSeconds;
        }

        [SerializeField]
        private List<ParticlePreset> _presets = new List<ParticlePreset>
        {
            new ParticlePreset
            {
                Key = KeyCollectOrb,
                AddressablePath = KeyCollectOrb,
                PrimaryColor = new Color(1.0f, 0.82f, 0.4f, 1.0f), // #FFD166 Warm Gold
                BurstCount = 16,
                LifetimeSeconds = 0.75f
            },
            new ParticlePreset
            {
                Key = KeyLevelComplete,
                AddressablePath = KeyLevelComplete,
                PrimaryColor = new Color(0.96f, 0.64f, 0.35f, 1.0f), // #F4A259 Warm Amber
                BurstCount = 48,
                LifetimeSeconds = 1.8f
            },
            new ParticlePreset
            {
                Key = KeyPortalShimmer,
                AddressablePath = KeyPortalShimmer,
                PrimaryColor = new Color(0.78f, 0.49f, 1.0f, 1.0f), // #C77DFF Soft Violet
                BurstCount = 24,
                LifetimeSeconds = 1.1f
            },
            new ParticlePreset
            {
                Key = KeyWallImpact,
                AddressablePath = KeyWallImpact,
                PrimaryColor = new Color(0.66f, 0.87f, 0.94f, 0.85f), // #A8DFEF Light Cyan
                BurstCount = 8,
                LifetimeSeconds = 0.35f
            }
        };

        /// <summary>Gets all configured particle presets.</summary>
        public IReadOnlyList<ParticlePreset> Presets => _presets;

        /// <summary>
        /// Looks up a <see cref="ParticlePreset"/> by its key.
        /// </summary>
        public bool TryGetPreset(string key, out ParticlePreset preset)
        {
            for (int i = 0; i < _presets.Count; i++)
            {
                if (string.Equals(_presets[i].Key, key, StringComparison.Ordinal))
                {
                    preset = _presets[i];
                    return true;
                }
            }

            preset = default;
            return false;
        }
    }
}
