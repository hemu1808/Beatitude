namespace Beatitude.Audio
{
    /// <summary>
    /// FMOD Studio event paths, parameter names, and VCA bus constants.
    /// Every sound in Beatitude is diegetic or procedural — no arbitrary string literals in game code.
    /// </summary>
    public static class AudioEvents
    {
        // =====================================================================
        // Adaptive Music Events
        // =====================================================================

        /// <summary>Primary adaptive ambient score driven by Tension, Progress, Biome, and Speed.</summary>
        public const string Music_Ambient = "event:/Music/Ambient";

        /// <summary>High-intensity rhythmic layer used during timed challenges.</summary>
        public const string Music_Chase = "event:/Music/Chase";

        // =====================================================================
        // World & Physics Diegetic Events
        // =====================================================================

        /// <summary>Continuous marble rolling loop modulated by velocity and tile material.</summary>
        public const string World_Roll = "event:/World/PlayerRoll";

        /// <summary>Resonant tonal chime/thud when the orb impacts a maze wall.</summary>
        public const string World_WallHit = "event:/World/WallHit";

        /// <summary>Harmonic shimmer triggered when entering a portal tile.</summary>
        public const string World_PortalEnter = "event:/World/PortalEnter";

        /// <summary>Low melodic hum emitted by active conveyor tiles.</summary>
        public const string World_ConveyorHum = "event:/World/ConveyorHum";

        /// <summary>Three-note answer when both ends of the Garden bridge latch.</summary>
        public const string World_BridgeLock = "event:/World/BridgeLock";

        // =====================================================================
        // Collectibles
        // =====================================================================

        /// <summary>Harmonic bell tone when picking up a light orb collectible.</summary>
        public const string Collect_Orb = "event:/Collect/Orb";

        /// <summary>Last pickup on the board, with a second answering note.</summary>
        public const string Collect_FullSet = "event:/Collect/FullSet";

        /// <summary>Crystalline chord triggered when unlocking a mechanism key.</summary>
        public const string Collect_Key = "event:/Collect/Key";

        // =====================================================================
        // Level Lifecycle
        // =====================================================================

        /// <summary>Ascending resolution chord played when reaching the end tile.</summary>
        public const string Level_Complete = "event:/Level/Complete";

        /// <summary>Warm introductory swell played when a maze materializes.</summary>
        public const string Level_Start = "event:/Level/Start";

        // =====================================================================
        // Diegetic UI
        // =====================================================================

        /// <summary>Soft stone-slide sound when opening a menu overlay.</summary>
        public const string UI_MenuOpen = "event:/UI/MenuOpen";

        /// <summary>Gentle ceramic tap on interactive UI buttons.</summary>
        public const string UI_ButtonTap = "event:/UI/ButtonTap";

        /// <summary>Airy whoosh played during screen transitions.</summary>
        public const string UI_Transition = "event:/UI/Transition";

        // =====================================================================
        // FMOD Global Parameters
        // =====================================================================

        /// <summary>Normalized tension parameter [0.0 = calm, 1.0 = deep dead-end / time pressure].</summary>
        public const string Param_Tension = "Tension";

        /// <summary>Normalized maze progress parameter [0.0 = start, 1.0 = exit].</summary>
        public const string Param_Progress = "Progress";

        /// <summary>Discrete biome index parameter [0=Stone, 1=Garden, 2=Crystal, 3=Void, 4=Cloud].</summary>
        public const string Param_Biome = "Biome";

        /// <summary>Normalized player speed parameter [0.0 = stationary, 1.0 = max velocity].</summary>
        public const string Param_Speed = "Speed";
        public const string Param_Surface = "PearlSurface";
        public const string Param_WallSlide = "WallSlide";
        public const string Param_Pan = "PearlPan";

        // Horizontal projection onto the isometric camera's right axis.
        public static float BoardPan(int x, int y, int width, int height) =>
            UnityEngine.Mathf.Clamp(.82f * (x / UnityEngine.Mathf.Max(1f, width - 1) - .5f)
                - .57f * (y / UnityEngine.Mathf.Max(1f, height - 1) - .5f), -.6f, .6f);

        // =====================================================================
        // FMOD VCA Paths
        // =====================================================================

        /// <summary>Master VCA path.</summary>
        public const string Vca_Master = "vca:/Master";

        /// <summary>Music VCA path.</summary>
        public const string Vca_Music = "vca:/Music";

        /// <summary>Sound Effects VCA path.</summary>
        public const string Vca_Sfx = "vca:/SFX";
    }
}
