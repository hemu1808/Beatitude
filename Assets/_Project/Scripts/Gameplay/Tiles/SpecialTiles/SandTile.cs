using Beatitude.Gameplay.Player;

namespace Beatitude.Gameplay.Tiles.SpecialTiles
{
    /// <summary>
    /// High-drag, heavy-damping surface tile that slows the player orb for precision control.
    /// </summary>
    public sealed class SandTile
    {
        public const float DefaultSandFriction = 0.65f;
        public const float DefaultSandDrag = 2.6f;

        public void OnEnter(IPlayerController player)
        {
            player?.SetSurfaceModifiers(DefaultSandFriction, DefaultSandDrag);
        }

        public void OnExit(IPlayerController player)
        {
            player?.SetSurfaceModifiers(1.0f, 1.0f);
        }
    }
}
