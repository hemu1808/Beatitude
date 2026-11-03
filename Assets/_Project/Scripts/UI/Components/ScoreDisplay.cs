using UnityEngine;

namespace Beatitude.UI.Components
{
    /// <summary>
    /// Smoothly interpolates displayed score values for end-of-level presentation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScoreDisplay : MonoBehaviour
    {
        [SerializeField] private float _countUpDurationSeconds = 1.2f;

        private float _displayedValue;
        private float _targetValue;
        private float _elapsedSeconds;

        /// <summary>Gets the currently interpolated integer score string.</summary>
        public string FormattedScore => Mathf.RoundToInt(_displayedValue).ToString("N0");

        /// <summary>Gets the current numeric displayed score.</summary>
        public float DisplayedValue => _displayedValue;

        public void SetTargetScore(float targetScore)
        {
            _targetValue = Mathf.Max(0f, targetScore);
            _elapsedSeconds = 0f;
        }

        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            _elapsedSeconds += deltaTime;
            float t = _countUpDurationSeconds > 0f
                ? Mathf.Clamp01(_elapsedSeconds / _countUpDurationSeconds)
                : 1f;
            float smoothT = t * t * (3f - 2f * t);
            _displayedValue = Mathf.Lerp(0f, _targetValue, smoothT);
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }
    }
}
