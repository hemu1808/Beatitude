using Beatitude.Audio;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Player;
using UnityEngine;

namespace Beatitude.Gameplay.Tiles.SpecialTiles
{
    /// <summary>
    /// Teleports the player orb between paired portal cells with a brief cooldown to prevent ping-pong loops.
    /// </summary>
    public sealed class PortalTile
    {
        private readonly float _cooldownSeconds;
        private float _lastTeleportTime = -999f;

        internal PortalTile Snapshot() => (PortalTile)MemberwiseClone();

        public MazeCell SourceCell { get; }
        public MazeCell DestinationCell { get; }
        public Vector3 DestinationWorldPosition { get; }

        public PortalTile(
            MazeCell sourceCell,
            MazeCell destinationCell,
            Vector3 destinationWorldPosition,
            float cooldownSeconds = 0.75f)
        {
            SourceCell = sourceCell;
            DestinationCell = destinationCell;
            DestinationWorldPosition = destinationWorldPosition;
            _cooldownSeconds = Mathf.Max(0.1f, cooldownSeconds);
        }

        /// <summary>
        /// Attempts to teleport <paramref name="player"/> if the cooldown has elapsed.
        /// </summary>
        public bool TryEnter(IPlayerController player, float currentTimeSeconds, IAudioService audio = null)
        {
            if (player == null || currentTimeSeconds - _lastTeleportTime < _cooldownSeconds)
            {
                return false;
            }

            _lastTeleportTime = currentTimeSeconds;
            player.TeleportTo(DestinationWorldPosition, DestinationCell);
            audio?.PlayOneShot(AudioEvents.World_PortalEnter, DestinationWorldPosition.x, DestinationWorldPosition.y, DestinationWorldPosition.z);
            return true;
        }
    }
}
