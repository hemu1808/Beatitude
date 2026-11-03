namespace Beatitude.Gameplay.Rendering
{
    /// <summary>
    /// Selects between the 2D orthographic/isometric tile renderer and the 3D procedural mesh renderer.
    /// </summary>
    public enum RenderMode
    {
        /// <summary>2D XY-plane tile renderer.</summary>
        Mode2D = 0,

        /// <summary>3D XZ-plane procedural low-poly mesh renderer.</summary>
        Mode3D = 1
    }

    /// <summary>
    /// Visual state of a single cell in the rendered maze (e.g., fog-of-war reveal or path hints).
    /// </summary>
    public enum CellVisualState
    {
        /// <summary>Standard unvisited floor state.</summary>
        Default = 0,

        /// <summary>Obscured by fog-of-war.</summary>
        Hidden = 1,

        /// <summary>Revealed by the player orb's point light.</summary>
        Revealed = 2,

        /// <summary>Highlighted by the hint pathfinder.</summary>
        Highlighted = 3,

        /// <summary>Previously traversed by the player.</summary>
        Visited = 4
    }
}
