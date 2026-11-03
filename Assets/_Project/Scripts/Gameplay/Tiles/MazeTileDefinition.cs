using Beatitude.Audio;
using UnityEngine;

namespace Beatitude.Gameplay.Tiles
{
    /// <summary>
    /// Semantic types of maze tiles.
    /// </summary>
    public enum TileKind
    {
        Floor,
        Wall,
        Start,
        End,
        Portal,
        Ice,
        Sand,
        Conveyor
    }

    /// <summary>
    /// Defines a single maze tile's Addressable asset keys, physical surface properties,
    /// and diegetic audio event fingerprint.
    /// </summary>
    [CreateAssetMenu(fileName = "MazeTileDefinition", menuName = "Beatitude/Tiles/Maze Tile Definition")]
    public sealed class MazeTileDefinition : ScriptableObject
    {
        [SerializeField] private TileKind _kind = TileKind.Floor;
        [SerializeField] private string _addressableKey2D = "Tiles/Tile_Stone_Floor";
        [SerializeField] private string _addressableKey3D = "Tiles/Mesh_Stone_Floor";
        [SerializeField] private float _frictionMultiplier = 1.0f;
        [SerializeField] private float _dragMultiplier = 1.0f;
        [SerializeField] private float _speedBoostMultiplier = 1.0f;
        [SerializeField] private string _surfaceAudioEvent = AudioEvents.World_Roll;
        [SerializeField] private bool _emitsLight;
        [SerializeField] private float _lightRadiusTiles = 1.5f;

        /// <summary>Gets the semantic tile category.</summary>
        public TileKind Kind => _kind;

        /// <summary>Gets the Addressable key for the 2D sprite/tile asset.</summary>
        public string AddressableKey2D => _addressableKey2D;

        /// <summary>Gets the Addressable key for the 3D mesh/material asset.</summary>
        public string AddressableKey3D => _addressableKey3D;

        /// <summary>Gets the surface friction multiplier (e.g., 0.15 for Ice, 1.8 for Sand).</summary>
        public float FrictionMultiplier => _frictionMultiplier;

        /// <summary>Gets the linear drag multiplier applied when the player orb rolls over this tile.</summary>
        public float DragMultiplier => _dragMultiplier;

        /// <summary>Gets the speed multiplier applied by directional tiles (e.g., Conveyor).</summary>
        public float SpeedBoostMultiplier => _speedBoostMultiplier;

        /// <summary>Gets the FMOD event path triggered when interacting with this tile.</summary>
        public string SurfaceAudioEvent => _surfaceAudioEvent;

        /// <summary>Gets a value indicating whether this tile emits a 2D point/area light.</summary>
        public bool EmitsLight => _emitsLight;

        /// <summary>Gets the light radius in grid tile units if <see cref="EmitsLight"/> is true.</summary>
        public float LightRadiusTiles => _lightRadiusTiles;

        /// <summary>
        /// Configures this tile definition at runtime or in tests.
        /// </summary>
        public void Configure(
            TileKind kind,
            string addressableKey2D,
            float frictionMultiplier = 1.0f,
            float dragMultiplier = 1.0f,
            string surfaceAudioEvent = AudioEvents.World_Roll,
            bool emitsLight = false)
        {
            _kind = kind;
            _addressableKey2D = addressableKey2D;
            _frictionMultiplier = frictionMultiplier;
            _dragMultiplier = dragMultiplier;
            _surfaceAudioEvent = surfaceAudioEvent;
            _emitsLight = emitsLight;
        }
    }
}
