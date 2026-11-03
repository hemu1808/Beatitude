using Beatitude.VFX;
using UnityEngine;

namespace Beatitude.Gameplay.Player
{
    /// <summary>
    /// Bridges <see cref="IPlayerController"/> speed and teleport events to <see cref="TrailRenderer2D"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerTrailEffect : MonoBehaviour
    {
        [SerializeField] private TrailRenderer2D _trail;
        [SerializeField] private float _referenceMaxSpeed = 8.0f;

        private IPlayerController _player;

        private void Awake()
        {
            _player = GetComponent<IPlayerController>();
            if (_trail == null)
            {
                _trail = GetComponentInChildren<TrailRenderer2D>();
            }
        }

        private void LateUpdate()
        {
            if (_player != null && _trail != null)
            {
                float normalized = Mathf.Clamp01(_player.Speed / Mathf.Max(0.1f, _referenceMaxSpeed));
                _trail.UpdateVelocity(normalized);
            }
        }
    }
}
