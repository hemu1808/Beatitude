using System;
using System.Collections.Generic;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;

namespace Beatitude.Audio
{
    /// <summary>
    /// Production FMOD wrapper implementing <see cref="IAudioService"/>.
    /// All game audio goes through this service — nothing calls FMODUnity.RuntimeManager directly except this class.
    /// Maintains deterministic state tracking so audio parameters, volumes, and triggered events can be verified in EditMode tests.
    /// </summary>
    public sealed class FMODAudioService : IAudioService, IDisposable
    {
        private readonly Dictionary<string, float> _globalParameters = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly List<string> _playedEventsHistory = new List<string>();
        private readonly IPublisher<MusicParameterChangedEvent> _parameterPublisher;
        private readonly IPublisher<AudioVolumeChangedEvent> _volumePublisher;
        private readonly IDisposable _volumeSubscription;

        private readonly SanctuaryChimes _chimes;
        private float _masterVolume = 1.0f;
        private float _musicVolume = 0.8f;
        private float _sfxVolume = 1.0f;
        private bool _suppressVolumePublish;
        private bool _disposed;

        /// <summary>Gets the current master volume in [0, 1].</summary>
        public float MasterVolume => _masterVolume;

        /// <summary>Gets the current music volume in [0, 1].</summary>
        public float MusicVolume => _musicVolume;

        /// <summary>Gets the current SFX volume in [0, 1].</summary>
        public float SfxVolume => _sfxVolume;

        /// <summary>Gets a read-only history of played one-shot event paths (for diagnostics and testing).</summary>
        public IReadOnlyList<string> PlayedEventsHistory => _playedEventsHistory;

        /// <summary>
        /// Initializes a new instance of the <see cref="FMODAudioService"/> class.
        /// </summary>
        /// <param name="parameterPublisher">Optional MessagePipe publisher for parameter changes.</param>
        /// <param name="volumePublisher">Optional MessagePipe publisher for volume changes.</param>
        /// <param name="volumeSubscriber">Optional MessagePipe subscriber for volume changes from settings.</param>
        public FMODAudioService(
            IPublisher<MusicParameterChangedEvent> parameterPublisher = null,
            IPublisher<AudioVolumeChangedEvent> volumePublisher = null,
            ISubscriber<AudioVolumeChangedEvent> volumeSubscriber = null,
            SanctuaryChimes chimes = null)
        {
            _chimes = chimes;
            _parameterPublisher = parameterPublisher;
            _volumePublisher = volumePublisher;

            _globalParameters[AudioEvents.Param_Tension] = 0f;
            _globalParameters[AudioEvents.Param_Progress] = 0f;
            _globalParameters[AudioEvents.Param_Biome] = 0f;
            _globalParameters[AudioEvents.Param_Speed] = 0f;

            if (volumeSubscriber != null)
            {
                _volumeSubscription = volumeSubscriber.Subscribe(OnAudioVolumeChanged);
            }
        }

        /// <inheritdoc />
        public void PlayOneShot(string eventPath)
        {
            PlayOneShot(eventPath, 0f, 0f, 0f);
        }

        /// <inheritdoc />
        public void PlayOneShot(string eventPath, float x, float y, float z, float pan = 0f, float strength = 1f)
        {
            if (_disposed || string.IsNullOrEmpty(eventPath))
            {
                return;
            }

            if (_playedEventsHistory.Count == 128) _playedEventsHistory.RemoveAt(0);
            _playedEventsHistory.Add(eventPath);

#if FMOD_LIVE
            // Use existing bank cues for procedural variations.
            string path = eventPath switch
            {
                AudioEvents.Collect_FullSet => AudioEvents.Collect_Orb,
                AudioEvents.World_BridgeLock => AudioEvents.World_ConveyorHum,
                _ => eventPath
            };
            FMODUnity.RuntimeManager.PlayOneShot(path, new Vector3(x, y, z));
#else
            if (_chimes != null) _chimes.PlayCue(eventPath, pan, strength);
#endif
        }

        /// <inheritdoc />
        public void SetGlobalParameter(string name, float value)
        {
            if (_disposed || string.IsNullOrEmpty(name))
            {
                return;
            }

            _globalParameters[name] = value;
            if (_chimes != null) _chimes.Parameter(name, value);

#if FMOD_LIVE
            if (name != AudioEvents.Param_Surface && name != AudioEvents.Param_Pan && name != AudioEvents.Param_WallSlide)
                FMODUnity.RuntimeManager.StudioSystem.setParameterByName(name, value);
#endif

            _parameterPublisher?.Publish(new MusicParameterChangedEvent
            {
                ParameterName = name,
                Value = value
            });
        }

        /// <inheritdoc />
        public float GetGlobalParameter(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return 0f;
            }

            return _globalParameters.TryGetValue(name, out float value) ? value : 0f;
        }

        /// <inheritdoc />
        public void SetMusicTension(float tension)
        {
            SetGlobalParameter(AudioEvents.Param_Tension, Mathf.Clamp01(tension));
        }

        /// <inheritdoc />
        public void SetMusicProgress(float progress)
        {
            SetGlobalParameter(AudioEvents.Param_Progress, Mathf.Clamp01(progress));
        }

        /// <inheritdoc />
        public void SetMusicSpeed(float speed)
        {
            SetGlobalParameter(AudioEvents.Param_Speed, Mathf.Clamp01(speed));
        }

        /// <inheritdoc />
        public void SetBiome(int biomeIndex)
        {
            SetGlobalParameter(AudioEvents.Param_Biome, Mathf.Clamp(biomeIndex, 0, 4));
        }

        /// <inheritdoc />
        public void SetMasterVolume(float volume)
        {
            if (_disposed) return;
            _masterVolume = Mathf.Clamp01(volume);
            if (_chimes != null) _chimes.Mix(_masterVolume, _musicVolume, _sfxVolume);

#if FMOD_LIVE
            FMODUnity.RuntimeManager.GetVCA(AudioEvents.Vca_Master).setVolume(_masterVolume);
#endif

            if (!_suppressVolumePublish)
            {
                _volumePublisher?.Publish(new AudioVolumeChangedEvent
                {
                    Channel = "Master",
                    Volume = _masterVolume
                });
            }
        }

        /// <inheritdoc />
        public void SetMusicVolume(float volume)
        {
            if (_disposed) return;
            _musicVolume = Mathf.Clamp01(volume);
            if (_chimes != null) _chimes.Mix(_masterVolume, _musicVolume, _sfxVolume);

#if FMOD_LIVE
            FMODUnity.RuntimeManager.GetVCA(AudioEvents.Vca_Music).setVolume(_musicVolume);
#endif

            if (!_suppressVolumePublish)
            {
                _volumePublisher?.Publish(new AudioVolumeChangedEvent
                {
                    Channel = "Music",
                    Volume = _musicVolume
                });
            }
        }

        /// <inheritdoc />
        public void SetSfxVolume(float volume)
        {
            if (_disposed) return;
            _sfxVolume = Mathf.Clamp01(volume);
            if (_chimes != null) _chimes.Mix(_masterVolume, _musicVolume, _sfxVolume);

#if FMOD_LIVE
            FMODUnity.RuntimeManager.GetVCA(AudioEvents.Vca_Sfx).setVolume(_sfxVolume);
#endif

            if (!_suppressVolumePublish)
            {
                _volumePublisher?.Publish(new AudioVolumeChangedEvent
                {
                    Channel = "SFX",
                    Volume = _sfxVolume
                });
            }
        }

        private void OnAudioVolumeChanged(AudioVolumeChangedEvent evt)
        {
            if (_disposed || _suppressVolumePublish) return;

            _suppressVolumePublish = true;
            try
            {
                if (string.Equals(evt.Channel, "Master", StringComparison.OrdinalIgnoreCase))
                {
                    SetMasterVolume(evt.Volume);
                }
                else if (string.Equals(evt.Channel, "Music", StringComparison.OrdinalIgnoreCase))
                {
                    SetMusicVolume(evt.Volume);
                }
                else if (string.Equals(evt.Channel, "SFX", StringComparison.OrdinalIgnoreCase))
                {
                    SetSfxVolume(evt.Volume);
                }
            }
            finally
            {
                _suppressVolumePublish = false;
            }
        }

        /// <inheritdoc />
        public void StopAll()
        {
            if (_disposed) return;

#if FMOD_LIVE
            if (FMODUnity.RuntimeManager.GetBus("bus:/").isValid())
            {
                FMODUnity.RuntimeManager.GetBus("bus:/").stopAllEvents(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            }
#else
            if (_chimes != null) _chimes.Stop();
#endif
        }

        /// <summary>Clears the recorded history of played one-shot events.</summary>
        public void ClearHistory()
        {
            _playedEventsHistory.Clear();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _volumeSubscription?.Dispose();
            StopAll();
            _disposed = true;
        }
    }
}
