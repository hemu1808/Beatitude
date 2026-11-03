using UnityEngine;

namespace Beatitude.VFX
{
    /// <summary>
    /// Controls the soft violet (#C77DFF) harmonic vortex rotation and teleportation burst
    /// for portal tiles.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PortalVFX : MonoBehaviour
    {
        [SerializeField] private float _angularSpeedDegreesPerSec = 45f;
        [SerializeField] private ParticleSystem _teleportBurst;
        [SerializeField] private int _teleportBurstCount = 24;

        /// <summary>Gets the number of times the portal burst has been triggered.</summary>
        public int BurstCount { get; private set; }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        /// <summary>
        /// Rotates the portal vortex by <paramref name="deltaTime"/> seconds.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            transform.Rotate(0f, 0f, _angularSpeedDegreesPerSec * deltaTime);
        }

        /// <summary>
        /// Emits a violet shimmer burst when the player enters or exits the portal.
        /// </summary>
        public void PlayTeleportBurst()
        {
            BurstCount++;
            if (_teleportBurst != null)
            {
                _teleportBurst.Emit(_teleportBurstCount);
            }
        }
    }
}
