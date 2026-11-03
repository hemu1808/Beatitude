using Beatitude.Gameplay.Player;

namespace Beatitude.Gameplay.Tiles.SpecialTiles
{
    /// <summary>
    /// Low-drag, slippery surface tile that reduces linear damping while the player orb traverses it.
    /// </summary>
    public sealed class IceTile
    {
        public const float DefaultIceFriction = 1.15f;
        public const float DefaultIceDrag = 0.15f;

        public void OnEnter(IPlayerController player)
        {
            player?.SetSurfaceModifiers(DefaultIceFriction, DefaultIceDrag);
        }

        public void OnExit(IPlayerController player)
        {
            player?.SetSurfaceModifiers(1.0f, 1.0f);
        }
    }
}
