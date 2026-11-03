using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Beatitude.UI.Components
{
    /// <summary>
    /// Full-screen warm parchment / obsidian fade overlay used during scene and biome transitions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TransitionOverlay : MonoBehaviour
    {
        [SerializeField] private float _defaultDurationSeconds = 0.35f;

        private float _alpha;
        private float _targetAlpha;

        /// <summary>Gets the current overlay opacity in [0, 1].</summary>
        public float Alpha => _alpha;

        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            float speed = _defaultDurationSeconds > 0f ? 1f / _defaultDurationSeconds : 10f;
            _alpha = Mathf.MoveTowards(_alpha, _targetAlpha, speed * deltaTime);
        }

        public UniTask FadeInAsync(float durationSeconds = 0.35f)
        {
            _defaultDurationSeconds = Mathf.Max(0.01f, durationSeconds);
            _targetAlpha = 1.0f;
            _alpha = 1.0f;
            return UniTask.CompletedTask;
        }

        public UniTask FadeOutAsync(float durationSeconds = 0.35f)
        {
            _defaultDurationSeconds = Mathf.Max(0.01f, durationSeconds);
            _targetAlpha = 0.0f;
            _alpha = 0.0f;
            return UniTask.CompletedTask;
        }
    }
}
