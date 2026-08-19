namespace Beatitude.Audio
{
    /// <summary>
    /// Service for playing audio and setting audio parameters.
    /// </summary>
    public interface IAudioService
    {
        /// <summary>
        /// Plays a sound one shot.
        /// </summary>
        void PlayOneShot(string eventPath);

        /// <summary>
        /// Plays a sound one shot at a specific 3D location.
        /// </summary>
        void PlayOneShot(string eventPath, float x, float y, float z);

        /// <summary>
        /// Sets a global audio parameter.
        /// </summary>
        void SetGlobalParameter(string name, float value);

        /// <summary>
        /// Sets the master volume level.
        /// </summary>
        void SetMasterVolume(float volume);

        /// <summary>
        /// Sets the music volume level.
        /// </summary>
        void SetMusicVolume(float volume);

        /// <summary>
        /// Sets the sound effects volume level.
        /// </summary>
        void SetSfxVolume(float volume);

        /// <summary>
        /// Stops all currently playing audio.
        /// </summary>
        void StopAll();
    }
}
