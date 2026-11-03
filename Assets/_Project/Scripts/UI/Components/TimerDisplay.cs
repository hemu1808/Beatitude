using UnityEngine;

namespace Beatitude.UI.Components
{
    /// <summary>
    /// Diegetic sundial arc timer component for the Gameplay HUD.
    /// Computes normalized radial fill [0, 1] and subtle urgency tinting as time approaches target par.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TimerDisplay : MonoBehaviour
    {
        private float _elapsedSeconds;
        private float _targetSeconds = 60.0f;

        /// <summary>Gets the normalized sundial arc fill [0, 1].</summary>
        public float NormalizedArcFill => _targetSeconds > 0f
            ? Mathf.Clamp01(_elapsedSeconds / _targetSeconds)
            : 0f;

        /// <summary>Gets the formatted MM:SS string for accessibility / level complete display.</summary>
        public string FormattedTime
        {
            get
            {
                int totalSec = Mathf.FloorToInt(Mathf.Max(0f, _elapsedSeconds));
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                return $"{mins:00}:{secs:00}";
            }
        }

        public void Configure(float targetSeconds)
        {
            _targetSeconds = Mathf.Max(1f, targetSeconds);
            _elapsedSeconds = 0f;
        }

        public void UpdateElapsed(float elapsedSeconds)
        {
            _elapsedSeconds = Mathf.Max(0f, elapsedSeconds);
        }
    }
}
