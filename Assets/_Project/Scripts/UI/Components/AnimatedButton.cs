using System;
using Beatitude.Audio;
using UnityEngine;
using VContainer;

namespace Beatitude.UI.Components
{
    /// <summary>
    /// Tactile UI button component with spring-scale press feedback, diegetic ceramic tap audio
    /// (<see cref="AudioEvents.UI_ButtonTap"/>), and light haptic pulse.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnimatedButton : MonoBehaviour
    {
        [SerializeField] private float _pressedScale = 0.92f;
        [SerializeField] private float _recoverySpeed = 12.0f;

        private IAudioService _audioService;
        private IHapticFeedbackService _hapticService;
        private Vector3 _baseScale = Vector3.one;
        private float _currentScaleFactor = 1.0f;

        public event Action Clicked;

        [Inject]
        public void Construct(IAudioService audioService = null, IHapticFeedbackService hapticService = null)
        {
            _audioService = audioService;
            _hapticService = hapticService;
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        /// <summary>
        /// Simulates or handles a user tap on this button.
        /// </summary>
        public void Press()
        {
            _currentScaleFactor = _pressedScale;
            transform.localScale = _baseScale * _currentScaleFactor;

            _audioService?.PlayOneShot(AudioEvents.UI_ButtonTap);
            _hapticService?.Trigger(HapticIntensity.Light);
            Clicked?.Invoke();
        }

        /// <summary>Advances spring-scale recovery by <paramref name="deltaTime"/> seconds.</summary>
        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            _currentScaleFactor = Mathf.MoveTowards(_currentScaleFactor, 1.0f, _recoverySpeed * deltaTime);
            transform.localScale = _baseScale * _currentScaleFactor;
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }
    }
}
