using UnityEngine;
using VContainer;

namespace Beatitude.Audio
{
    /// <summary>
    /// Component attached to world objects (portals, conveyors, resonant walls) to emit
    /// positional diegetic audio through <see cref="IAudioService"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpatialAudioEmitter : MonoBehaviour
    {
        [SerializeField] private string _eventPath = AudioEvents.World_PortalEnter;
        [SerializeField] private bool _playOnEnable;
        [SerializeField] private float _minRetriggerIntervalSeconds = 0.1f;

        private IAudioService _audioService;
        private float _lastPlayTime = -999f;

        /// <summary>Gets or sets the FMOD event path emitted by this component.</summary>
        public string EventPath
        {
            get => _eventPath;
            set => _eventPath = value;
        }

        /// <summary>
        /// Injects the <see cref="IAudioService"/> dependency via VContainer.
        /// </summary>
        [Inject]
        public void Construct(IAudioService audioService)
        {
            _audioService = audioService;
        }

        private void OnEnable()
        {
            if (_playOnEnable)
            {
                Emit();
            }
        }

        /// <summary>
        /// Emits the configured spatial audio event at this GameObject's current world position,
        /// respecting the minimum retrigger cooldown.
        /// </summary>
        public void Emit()
        {
            if (_audioService == null || string.IsNullOrEmpty(_eventPath))
            {
                return;
            }

            if (Time.time - _lastPlayTime < _minRetriggerIntervalSeconds)
            {
                return;
            }

            _lastPlayTime = Time.time;
            Vector3 pos = transform.position;
            _audioService.PlayOneShot(_eventPath, pos.x, pos.y, pos.z);
        }
    }
}
