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
        private bool _warned;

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
        public void PlayOneShot(string eventPath, float x, float y, float z) => WarnOnce();

        /// <inheritdoc />
        public void SetGlobalParameter(string name, float value) { }

        /// <inheritdoc />
        public void SetMasterVolume(float volume) { }

        /// <inheritdoc />
        public void SetMusicVolume(float volume) { }

        /// <inheritdoc />
        public void SetSfxVolume(float volume) { }

        /// <inheritdoc />
        public void StopAll() { }
    }
}
