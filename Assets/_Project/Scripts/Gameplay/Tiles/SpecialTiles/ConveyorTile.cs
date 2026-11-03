using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Player;
using UnityEngine;

namespace Beatitude.Gameplay.Tiles.SpecialTiles
{
    /// <summary>
    /// Applies a continuous directional push force to the player orb while on the conveyor cell.
    /// </summary>
    public sealed class ConveyorTile
    {
        public Direction PushDirection { get; }
        public float PushSpeed { get; }

        public ConveyorTile(Direction pushDirection, float pushSpeed = 3.5f)
        {
            PushDirection = pushDirection;
            PushSpeed = Mathf.Max(0.1f, pushSpeed);
        }

        /// <summary>
        /// Applies the conveyor impulse scaled by <paramref name="deltaTime"/> to <paramref name="player"/>.
        /// </summary>
        public void ApplyStay(IPlayerController player, float deltaTime)
        {
            if (player == null || deltaTime <= 0f) return;

            Int2 dirVec = PushDirection.ToVector();
            Vector2 force = new Vector2(dirVec.X, dirVec.Y) * (PushSpeed * deltaTime);
            player.ApplyExternalForce(force);
        }
    }
}
