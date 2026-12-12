using System.Collections.Generic;
using Beatitude.Audio;
using UnityEngine;

namespace Beatitude.Infrastructure.Stubs
{
    /// <summary>
    /// Stub implementation of <see cref="IAudioService"/> for development and testing.
    /// All audio operations are no-ops that log warnings on first call.
    /// </summary>
    public sealed class StubAudioService : IAudioService
    {
        private readonly Dictionary<string, float> _parameters = new Dictionary<string, float>();
        private bool _warned;

        /// <inheritdoc />
        public float MasterVolume { get; private set; } = 1f;

        /// <inheritdoc />
        public float MusicVolume { get; private set; } = 0.8f;

        /// <inheritdoc />
        public float SfxVolume { get; private set; } = 1f;

        private void WarnOnce()
        {
            if (!_warned)
            {
                Debug.LogWarning("[StubAudioService] Using stub audio service. No audio will play.");
                _warned = true;
            }
        }

        /// <inheritdoc />
        public void PlayOneShot(string eventPath) => WarnOnce();

        /// <inheritdoc />
        public void PlayOneShot(string eventPath, float x, float y, float z, float pan = 0f, float strength = 1f) => WarnOnce();

        /// <inheritdoc />
        public void SetGlobalParameter(string name, float value)
        {
            if (!string.IsNullOrEmpty(name))
            {
                _parameters[name] = value;
            }
        }

        /// <inheritdoc />
        public float GetGlobalParameter(string name)
        {
            return !string.IsNullOrEmpty(name) && _parameters.TryGetValue(name, out float val) ? val : 0f;
        }

        /// <inheritdoc />
        public void SetMusicTension(float tension) => SetGlobalParameter("Tension", Mathf.Clamp01(tension));

        /// <inheritdoc />
        public void SetMusicProgress(float progress) => SetGlobalParameter("Progress", Mathf.Clamp01(progress));

        /// <inheritdoc />
        public void SetMusicSpeed(float speed) => SetGlobalParameter("Speed", Mathf.Clamp01(speed));

        /// <inheritdoc />
        public void SetBiome(int biomeIndex) => SetGlobalParameter("Biome", Mathf.Clamp(biomeIndex, 0, 4));

        /// <inheritdoc />
        public void SetMasterVolume(float volume) => MasterVolume = Mathf.Clamp01(volume);

        /// <inheritdoc />
        public void SetMusicVolume(float volume) => MusicVolume = Mathf.Clamp01(volume);

        /// <inheritdoc />
        public void SetSfxVolume(float volume) => SfxVolume = Mathf.Clamp01(volume);

        /// <inheritdoc />
        public void StopAll() { }
    }
}
