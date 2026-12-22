using Beatitude.Core.Sound;
using Beatitude.Systems.Save;
using UnityEngine;

namespace Beatitude.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SanctuaryChimes : MonoBehaviour
    {
        private volatile SanctuaryScore _score;
        private AudioSource _source;
        private AudioClip _carrier;
        private Mastery _music;
        private int _biome, _preview = -1;
        public int CurrentStep => _score?.CurrentStep ?? -1;

        public void LoadMusic(Mastery music)
        {
            _music = music;
            Listen(-1);
        }

        public void Listen(int world, int audition = 0)
        {
            _preview = world;
            if (_score == null) return;
            int active = _preview < 0 ? _biome : _preview;
            _score.Biome = active;
            _score.SetMelody(_music?.Melody(active), _preview >= 0);
            _score.Audition(audition);
        }

        private void Awake()
        {
#if !FMOD_LIVE
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0;
            _source.loop = true;
            _source.priority = 0;
            AudioSettings.OnAudioConfigurationChanged += Configure;
            Configure(false);
#endif
        }

        private void Configure(bool deviceChanged)
        {
            int rate = AudioSettings.outputSampleRate;
            if (rate < 8000) return;
            var old = _score;
            var next = new SanctuaryScore(rate);
            if (old != null)
            {
                next.Biome = old.Biome;
                next.RestoreArrangement(old);
                next.Master = old.Master;
                next.Music = old.Music;
                next.Effects = old.Effects;
                next.Presence = old.Presence;
                next.Speed = old.Speed;
                next.WallSlide = old.WallSlide;
                next.Surface = old.Surface;
                next.Pan = old.Pan;
                next.Progress = old.Progress;
                next.Tension = old.Tension;
            }
            _source.Stop();
            if (_carrier != null) Destroy(_carrier);
            _score = next;
            Listen(_preview);
            _carrier = AudioClip.Create("Sanctuary stream", rate, 2, rate, false);
            _source.clip = _carrier;
            _source.Play();
        }

        private void OnAudioFilterRead(float[] data, int channels) => _score?.Render(data, channels);

        public void Mix(float master, float music, float effects)
        {
            if (_score == null) return;
            _score.Master = master;
            _score.Music = music;
            _score.Effects = effects;
        }

        public void Parameter(string name, float value)
        {
            if (_score == null) return;
            switch (name)
            {
                case AudioEvents.Param_Biome:
                    _biome = (int)value;
                    Listen(-1);
                    break;
                case AudioEvents.Param_Tension: _score.Tension = value; break;
                case AudioEvents.Param_Speed: _score.Speed = value; break;
                case AudioEvents.Param_WallSlide: _score.WallSlide = value; break;
                case AudioEvents.Param_Surface: _score.Surface = (PearlSurface)(int)value; break;
                case AudioEvents.Param_Pan: _score.Pan = value; break;
                case AudioEvents.Param_Progress: _score.Progress = value; break;
                case "AmbienceIntensity": _score.Presence = value; break;
            }
        }

        public void SetFinale(bool enabled) => _score?.SetFinale(enabled);

        public void RestorePractice(int collected, int total, bool plate) =>
            _score?.RestorePractice(collected, total, plate);

        public void PlayCue(string cue, float pan, float strength)
        {
            if (_score == null) return;
            switch (cue)
            {
                case AudioEvents.UI_MenuOpen:
                case AudioEvents.UI_ButtonTap: _score.Play(Strike.Touch); break;
                case AudioEvents.UI_Transition:
                case AudioEvents.World_PortalEnter: _score.Play(Strike.Passage); break;
                case AudioEvents.World_WallHit: _score.Play(Strike.Stone, pan, strength); break;
                case AudioEvents.Collect_Key: _score.Play(Strike.Turn); break;
                case AudioEvents.World_ConveyorHum: _score.Play(Strike.Wind); break;
                case AudioEvents.World_BridgeLock: _score.Play(Strike.Bridge); break;
                case AudioEvents.Collect_FullSet: _score.Play(Strike.FullSet, pan); break;
                case AudioEvents.Collect_Orb: _score.Play(Strike.Gem, pan); break;
                case AudioEvents.Level_Start: _score.Play(Strike.Arrive); break;
                case AudioEvents.Level_Complete: _score.Play(Strike.Resolve); break;
            }
        }

        public void Stop()
        {
            AudioSettings.OnAudioConfigurationChanged -= Configure;
            if (_source != null) _source.Stop();
        }

        private void OnDestroy()
        {
            Stop();
            if (_carrier != null) Destroy(_carrier);
        }
    }
}
