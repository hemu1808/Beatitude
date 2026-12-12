namespace Beatitude.Audio
{
    /// <summary>
    /// Service contract for playing diegetic audio and driving adaptive FMOD parameters.
    /// Nothing in the codebase calls FMOD directly except the concrete implementation of this interface.
    /// </summary>
    public interface IAudioService
    {
        /// <summary>Gets the current master volume in [0, 1].</summary>
        float MasterVolume { get; }

        /// <summary>Gets the current music volume in [0, 1].</summary>
        float MusicVolume { get; }

        /// <summary>Gets the current SFX volume in [0, 1].</summary>
        float SfxVolume { get; }

        /// <summary>
        /// Plays a one-shot audio event (2D / non-positional).
        /// </summary>
        /// <param name="eventPath">FMOD event path constant from <see cref="AudioEvents"/>.</param>
        void PlayOneShot(string eventPath);

        /// <summary>
        /// Plays a one-shot audio event at a specific 3D world position.
        /// </summary>
        /// <param name="eventPath">FMOD event path constant from <see cref="AudioEvents"/>.</param>
        /// <param name="x">World X coordinate.</param>
        /// <param name="y">World Y coordinate.</param>
        /// <param name="z">World Z coordinate.</param>
        /// <param name="pan">Horizontal screen position, from -1 to 1.</param>
        /// <param name="strength">Normalized impact strength.</param>
        void PlayOneShot(string eventPath, float x, float y, float z, float pan = 0f, float strength = 1f);

        /// <summary>
        /// Sets a global FMOD parameter by name.
        /// </summary>
        /// <param name="name">Parameter name.</param>
        /// <param name="value">Parameter value.</param>
        void SetGlobalParameter(string name, float value);

        /// <summary>
        /// Gets the last set value of a global FMOD parameter, or 0 if unset.
        /// </summary>
        /// <param name="name">Parameter name.</param>
        /// <returns>Current parameter value.</returns>
        float GetGlobalParameter(string name);

        /// <summary>
        /// Convenience wrapper to set the adaptive music "Tension" parameter [0, 1].
        /// </summary>
        /// <param name="tension">Normalized tension value [0, 1].</param>
        void SetMusicTension(float tension);

        /// <summary>
        /// Convenience wrapper to set the adaptive music "Progress" parameter [0, 1].
        /// </summary>
        /// <param name="progress">Normalized maze completion progress [0, 1].</param>
        void SetMusicProgress(float progress);

        /// <summary>
        /// Convenience wrapper to set the adaptive music "Speed" parameter [0, 1].
        /// </summary>
        /// <param name="speed">Normalized player roll speed [0, 1].</param>
        void SetMusicSpeed(float speed);

        /// <summary>
        /// Convenience wrapper to set the active biome parameter (0=Stone, 1=Garden, 2=Crystal, 3=Void, 4=Cloud).
        /// </summary>
        /// <param name="biomeIndex">Biome index [0, 4].</param>
        void SetBiome(int biomeIndex);

        /// <summary>
        /// Sets the master volume level [0, 1].
        /// </summary>
        void SetMasterVolume(float volume);

        /// <summary>
        /// Sets the music volume level [0, 1].
        /// </summary>
        void SetMusicVolume(float volume);

        /// <summary>
        /// Sets the sound effects volume level [0, 1].
        /// </summary>
        void SetSfxVolume(float volume);

        /// <summary>
        /// Stops all currently playing audio instances.
        /// </summary>
        void StopAll();
    }
}
