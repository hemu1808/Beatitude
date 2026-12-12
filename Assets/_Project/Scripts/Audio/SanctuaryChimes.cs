using System.Collections.Generic;
using UnityEngine;

namespace Beatitude.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SanctuaryChimes : MonoBehaviour
    {
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private AudioSource _source;
        private static readonly float[] RootNotes = { 1f, 1.12246f, 1.33484f, 0.74915f, 1.49831f };
        public void SetBiome(int biome) => _source.pitch = RootNotes[Mathf.Clamp(biome, 0, RootNotes.Length - 1)];
        private float _lastImpact = -1f;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _clips[AudioEvents.World_PortalEnter] = Bell("Passage", 659.25f, 0.85f);
            _clips[AudioEvents.World_WallHit] = Bell("Stone", 196f, 0.12f);
            _clips[AudioEvents.Collect_Orb] = Bell("Crystal", 784f, 0.5f);
            _clips[AudioEvents.Level_Start] = Bell("Arrival", 392f, 0.6f);
            _clips[AudioEvents.Level_Complete] = Bell("Sanctuary", 523.25f, 1.25f);
        }

        public void PlayCue(string cue, float volume)
        {
            if (volume <= 0f || !_clips.TryGetValue(cue, out AudioClip clip)) return;
            if (cue == AudioEvents.World_WallHit)
            {
                if (Time.unscaledTime - _lastImpact < 0.15f) return;
                _lastImpact = Time.unscaledTime;
            }
            _source.PlayOneShot(clip, 0.36f * volume);
        }

        public void Stop() => _source.Stop();

        private static AudioClip Bell(string name, float pitch, float seconds)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(seconds * rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float phase = 2f * Mathf.PI * pitch * t;
                float envelope = Mathf.Min(t / 0.009f, 1f) * Mathf.Exp(-7f * t / seconds);
                samples[i] = envelope * (0.72f * Mathf.Sin(phase) + 0.24f * Mathf.Sin(phase * 2.01f));
            }
            if (name == "Sanctuary")
            {
                // A rising major triad, struck in sequence and allowed to overlap.
                for (int voice = 1; voice <= 2; voice++)
                for (int i = rate * voice / 8; i < samples.Length; i++)
                {
                    float t = (float)i / rate - voice * 0.125f;
                    float hz = pitch * (voice == 1 ? 1.25f : 1.5f);
                    samples[i] += 0.29f * Mathf.Min(t * 100f, 1f) * Mathf.Exp(-6f * t) * Mathf.Sin(2f * Mathf.PI * hz * t);
                }
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            foreach (var clip in _clips.Values) Destroy(clip);
        }
    }
}
