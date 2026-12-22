using System;
using System.Threading;

namespace Beatitude.Core.Sound
{
    public enum Strike { Touch, Arrive, Stone, Gem, Passage, Turn, Resolve, FullSet, Wind, Bridge }

    /// <summary>Single producer (game) and one consumer (audio callback). All clocks count samples.</summary>
    public sealed class SanctuaryScore
    {
        private struct Gesture
        {
            public Strike Cue;
            public int Key, Pickup;
            public float Pan, Strength;
        }

        private struct Voice
        {
            public float Phase, Step, Partial, Ratio, Harmonic, Attack, Decay, Gain, Left, Right;
            public float BrightnessDecay, MalletPhase, MalletStep, MalletGain, MalletDecay;
            public int Age, Duration;
            public bool Bed;
        }

        // One eight-beat answer per island. Each has five sounding beats, one per possible pickup.
        private static readonly string[] Themes = { "10403201", "20350401", "30540201", "40105201", "50420301" };
        public static string IslandTheme(int biome) => biome >= 0 && biome < Themes.Length ? Themes[biome] : null;

        // The full phrase can be played back in the map composer after a campaign clear.
        private static readonly string[] Finales = { "13054001", "50234001", "34051002", "20401305", "45301002" };
        public static string FinaleTheme(int biome) => biome >= 0 && biome < Finales.Length ? Finales[biome] : null;
        private volatile bool _finale;
        private string Answer => _finale ? Finales[_world] : Themes[_world];

        public void SetFinale(bool enabled)
        {
            if (_finale == enabled) return;
            _finale = enabled;
            Interlocked.Exchange(ref _restart, 1);
        }

        // Open fifths underneath an irregular pentatonic phrase, with space for the player.
        private static readonly int[] Bass = { 0, -5, -3, 0, 5, -3, -5, 0 };
        private static readonly int[] Phrase = { 19, -1, 14, -1, -1, 16, 12, -1, 9, -1, -1, 19, 21, -1, 14, -1 };
        private static readonly int[] Steps = { 12, 14, 16, 19, 21, 24 };
        private static readonly float[] Tonic = { 196f, 220f, 261.626f, 146.832f, 246.942f };
        private static readonly float[] Overtones = { 2.007f, 3.006f, 3.987f, 1.499f, 2.994f };
        private static readonly float[] Decay = { .77f, .63f, .86f, .91f, .81f };
        private static readonly float[] Pulse = { .91f, .74f, .85f, 1.12f, .79f };
        private static readonly float[] Table = MakeTable();
        private static float[] MakeTable()
        {
            var table = new float[4097];
            for (int i = 0; i < table.Length; i++) table[i] = (float)Math.Sin(i * Math.PI / 2048);
            return table;
        }

        // Separate polyphony budgets keep repeated taps from cancelling a cadence or its accompaniment.
        private const int ScoreVoices = 18, EffectEnd = ScoreVoices + 20, CadenceVoices = 8;
        private readonly Voice[] _voices = new Voice[EffectEnd + CadenceVoices];
        private readonly PearlFoley _foley;
        private readonly Gesture[] _queue = new Gesture[32];
        private readonly Space _hall, _room;
        private readonly int _rate;
        private readonly float _slew;
        private int _write, _read, _world = -1, _beat, _countdown, _pickup, _impactDelay;
        private float _roll, _master, _music, _fx, _ambience, _duck, _duckTarget;
        private int _duckHold, _touchDelay;
        public volatile PearlSurface Surface;
        public volatile float Pan;
        // Immutable strings cross the thread boundary as one value. Only the consumer owns the beat clock.
        private volatile string _melody;
        // The producer updates musical progress independently of the bounded one-shot queue.
        private volatile int _revealed = -1;
        private volatile bool _plateOpen;
        private volatile bool _preview;
        private int _restart;
        private volatile int _step = -1;
        public int CurrentStep => _step;
        public volatile int Biome;

        public static bool IsMelody(string notes)
        {
            if (notes?.Length != 8) return false;
            foreach (char note in notes) if (note < '0' || note > '5') return false;
            return true;
        }

        public void SetMelody(string notes, bool preview = false)
        {
            _melody = IsMelody(notes) ? notes : null;
            if (preview != _preview)
            {
                _preview = preview;
                Interlocked.Exchange(ref _restart, 1);
            }
        }

        public void Audition(int key)
        {
            if (key >= 1 && key <= 5) Enqueue(new Gesture { Key = key });
        }
        public volatile float Master = 1, Music = .8f, Effects = 1, Presence = .65f, Speed, WallSlide, Progress, Tension;

        public SanctuaryScore(int rate)
        {
            if (rate < 8000 || rate > 384000) throw new ArgumentOutOfRangeException(nameof(rate));
            // Initialize the table on the producer thread before Unity requests samples.
            _ = Table.Length;
            _rate = rate;
            _slew = 90f / rate;
            _foley = new PearlFoley(rate);
            _hall = new Space(rate, .84f);
            _room = new Space(rate, .76f);
        }

        public void RestoreArrangement(SanctuaryScore previous)
        {
            _finale = previous._finale;
            _pickup = previous._pickup;
            _revealed = previous._revealed;
            _plateOpen = previous._plateOpen;
        }

        // Only the game thread writes the pickup index. Each queued strike carries its note.
        public void RestorePractice(int collected, int total, bool plate)
        {
            _pickup = Math.Max(0, collected);
            _revealed = total > 0 && _pickup == total ? 5 : Math.Min(5, _pickup);
            _plateOpen = plate;
        }

        public void Play(Strike cue, float pan = 0, float strength = 1)
        {
            if (cue == Strike.Arrive)
            {
                RestorePractice(0, 0, false);
            }
            else if (_revealed >= 0)
            {
                if (cue == Strike.Gem) _revealed = Math.Min(5, _revealed + 1);
                if (cue == Strike.FullSet || cue == Strike.Resolve) _revealed = 5;
                if (cue == Strike.Turn) _plateOpen = true;
            }
            int pickup = cue == Strike.Gem || cue == Strike.FullSet ? _pickup++ % 5 : 0;
            Enqueue(new Gesture { Cue = cue, Pickup = pickup, Pan = Unit((pan + 1) * .5f) - .5f, Strength = Unit(strength) });
        }

        private void Enqueue(Gesture gesture)
        {
            int next = (_write + 1) % _queue.Length;
            int free = (Volatile.Read(ref _read) - next + _queue.Length) % _queue.Length;
            if (free == 0 || (free <= 2 && gesture.Cue != Strike.Resolve && gesture.Cue != Strike.Arrive)) return;
            _queue[_write] = gesture;
            Volatile.Write(ref _write, next);
        }

        internal static float Sine(float x)
        {
            float index = x * 4096;
            int i = (int)index;
            return Table[i] + (index - i) * (Table[i + 1] - Table[i]);
        }

        private static float Unit(float x) => x > 0 ? Math.Min(x, 1) : 0;
        private static float Limit(float x) => x / (1 + Math.Abs(x));

        // Snap the inaudible end of ramps to the target, avoiding subnormal values on a muted bus.
        internal static float Smooth(float value, float target, float amount)
        {
            float delta = target - value;
            return Math.Abs(delta) < 1e-12f ? target : value + amount * delta;
        }

        private void Note(int semitones, float gain, float seconds, float pan, float delay = 0,
            bool music = false, bool pad = false, float attack = .006f, bool cadence = false)
        {
            int first = music ? 0 : cadence ? EffectEnd : ScoreVoices;
            int end = music ? ScoreVoices : cadence ? _voices.Length : EffectEnd;
            for (int i = first; i < end; i++)
            {
                ref Voice v = ref _voices[i];
                if (v.Duration != 0) continue;
                v = new Voice {
                    Step = Tonic[_world] * (float)Math.Pow(2, semitones / 12.0) / _rate,
                    Ratio = pad ? 1.004f : Overtones[_world],
                    Harmonic = pad ? .58f : _world == 2 ? .43f : .30f,
                    BrightnessDecay = pad ? 1 : (float)Math.Exp(-11 / (_rate * seconds)),
                    MalletDecay = (float)Math.Exp(-48.0 / _rate),
                    Age = -(int)(_rate * delay), Duration = (int)(seconds * _rate),
                    Attack = 1f / (_rate * attack), Decay = (float)Math.Exp(-7 / (_rate * seconds)),
                    Gain = gain, Left = 1 - pan, Right = 1 + pan, Bed = music
                };
                // A short, slightly inharmonic attack melts into a warmer fundamental.
                v.MalletStep = v.Step * (_world == 2 ? 6.17f : _world == 1 ? 4.23f : 3.11f);
                if (!pad && v.MalletStep < .46f) v.MalletGain = music ? .09f : .22f;
                if (v.Ratio * v.Step >= .48f) v.Harmonic = 0;
                return;
            }
        }

        private void MakeRoom(float amount, float hold)
        {
            if (_duckHold > 0 && _duckTarget >= amount) return;
            _duckTarget = amount;
            _duckHold = (int)(_rate * hold);
        }

        private int ThemePitch(int ordinal)
        {
            foreach (char note in Answer)
                if (note != '0' && ordinal-- == 0) return Steps[note - '1'];
            return Steps[0];
        }

        private void Respond(Gesture hit)
        {
            if (hit.Key > 0)
            {
                Note(Steps[hit.Key - 1], .16f, 1.8f, 0, music: true);
                return;
            }
            float pan = hit.Pan;
            switch (hit.Cue)
            {
                case Strike.Touch:
                    if (_touchDelay > 0) break;
                    _touchDelay = _rate / 16;
                    Note(19, .066f, .44f, .09f);
                    break;
                case Strike.Stone:
                    if (_impactDelay > 0) break;
                    _impactDelay = _rate / 6;
                    float weight = hit.Strength;
                    Note(-5, .037f + .072f * weight, .14f + .15f * weight, pan, attack: .002f);
                    Note(19, .026f * weight, .08f, pan + .12f, attack: .001f);
                    break;
                case Strike.FullSet:
                case Strike.Gem:
                    MakeRoom(.20f, .23f);
                    if (hit.Cue == Strike.FullSet)
                    {
                        // The final pickup answers the pearl with an open fifth in the opposite ear.
                        Note(7, .077f, 3.6f, -pan, .16f, attack: .025f);
                        Note(24, .069f, 3.2f, -pan * .6f, .34f, attack: .024f);
                    }
                    // Each pickup introduces its part of the repeating answer immediately.
                    int key = ThemePitch(hit.Pickup);
                    Note(key, .145f, 2.9f, pan - .14f);
                    Note(key + 12, .054f, 1.7f, pan + .29f, .068f);
                    break;
                case Strike.Passage:
                    MakeRoom(.26f, .39f);
                    for (int i = 0; i < Steps.Length; i++)
                        Note(Steps[i], .064f, 2.7f, i * .24f - .6f, i * .065f, attack: .032f);
                    break;
                case Strike.Bridge:
                    // Answer the first two collected notes with the rest of the island phrase.
                    float spacing = Pulse[_world] * .25f;
                    Note(ThemePitch(2), .105f, 1.8f, -.28f, attack: .012f);
                    Note(ThemePitch(3), .094f, 2f, .28f, spacing, attack: .018f);
                    Note(ThemePitch(4), .11f, 2.8f, 0, spacing * 2f, attack: .022f);
                    break;
                case Strike.Wind:
                    Note(7, .084f, 1.35f, -.36f, attack: .062f);
                    Note(19, .079f, 1.82f, .19f, .115f, attack: .082f);
                    Note(21, .057f, 1.23f, .43f, .265f, attack: .056f);
                    break;
                case Strike.Turn:
                    Note(0, .11f, .65f, -.32f);
                    Note(7, .092f, 1.2f, .32f, .096f);
                    break;
                case Strike.Arrive:
                    Note(7, .111f, 3.9f, -.2f, attack: .035f);
                    Note(14, .08f, 3.6f, .3f, .31f, attack: .024f);
                    break;
                case Strike.Resolve:
                    MakeRoom(.38f, .87f);
                    // Play the collected phrase in miniature over the arch chord. Preserve its rests.
                    if (_finale && !_preview)
                    {
                        string phrase = Answer;
                        for (int i = 0; i < phrase.Length; i++)
                            if (phrase[i] != '0')
                                Note(Steps[phrase[i] - '1'], .088f, 1.7f, .08f * (i - 3),
                                    .46f + i * Pulse[_world] * .25f, music: true, attack: .018f);
                    }
                    Note(-12, .21f, 5.4f, 0, attack: .09f, cadence: true);
                    Note(7, .14f, 4.8f, -.25f, .115f, cadence: true);
                    Note(16, .136f, 4.5f, .27f, .29f, cadence: true);
                    Note(24, .101f, 5.3f, -.12f, .63f, cadence: true);
                    break;
            }
        }

        private void PulseScore()
        {
            int beat = _beat++ & 63;
            _countdown = (int)(_rate * Pulse[_world] * (1 - .13f * Unit(Tension)));
            int revealed = _preview ? -1 : _revealed;
            if ((beat & 3) == 0)
            {
                int bass = Bass[(beat >> 2) & 7];
                Note(bass - 12, .39f, 10, -.09f, music: true, pad: true, attack: 1.26f);
                // The plate opens the interval from a fifth to a ninth on the next downbeat.
                int harmony = revealed >= 0 && _plateOpen ? 2 : -5;
                Note(bass + harmony, .189f, 9, .25f, .28f, true, true, 1.41f);
            }
            // During play, let the original phrase answer the player's eight notes.
            _step = beat % 8;
            string melody = _melody;
            if (melody != null && (_preview || (beat & 8) == 0))
            {
                int key = melody[_step] - '0';
                if (key > 0)
                    Note(Steps[key - 1], _preview ? .153f : .092f, 3.1f, (beat & 1) == 0 ? -.27f : .27f,
                        music: true, attack: .012f);
                return;
            }
            // Bring in the island answer an octave below the lead. Let custom phrases
            // play alone for eight beats before the answer returns.
            if (revealed > 0)
            {
                string theme = Answer;
                int key = theme[_step] - '0';
                int earlier = 0;
                for (int i = 0; i < _step; i++)
                    if (theme[i] != '0') earlier++;
                if (key > 0 && earlier < revealed)
                {
                    // After the last crystal, a high voice answers each sounding step half a beat later.
                    if (_finale && revealed == 5)
                        Note(Steps[key - 1], .049f, 1.6f, (beat & 1) == 0 ? .31f : -.31f,
                            .5f * _countdown / _rate, music: true, attack: .026f);
                    Note(Steps[key - 1] - 12, .098f, 2.8f, (beat & 1) == 0 ? -.23f : .23f,
                        music: true, attack: .035f);
                }
            }
            int pitch = Phrase[(beat + _world * 3 + (beat >> 4) * 5) % Phrase.Length];
            if (pitch >= 0)
                Note(pitch, .045f + .029f * Unit(Progress), 3.6f, (beat & 1) == 0 ? .39f : -.37f,
                    music: true, attack: .022f);
            else if (_roll > .18f && (beat & 1) == 1)
                Note(Steps[beat % 5] + (Progress > .72f ? 12 : 0), .043f * _roll, 2.25f, -.29f, .16f, true);
        }

        public void Render(float[] data, int channels)
        {
            if (channels <= 0 || data.Length % channels != 0) throw new ArgumentException(nameof(channels));
            int world = Math.Max(0, Math.Min(Biome, 4));
            if (Interlocked.Exchange(ref _restart, 0) != 0 || _world != world)
            {
                // Release old harmony across the change of key.
                for (int j = 0; j < _voices.Length; j++)
                    if (_voices[j].Bed) _voices[j].Decay = 1 - 8f / _rate;
                _room.SetDecay(Decay[world]);
                _hall.SetDecay(.75f + .16f * Decay[world]);
                _world = world;
                _beat = _countdown = 0;
            }
            int end = Volatile.Read(ref _write);
            while (_read != end)
            {
                Respond(_queue[_read]);
                Volatile.Write(ref _read, (_read + 1) % _queue.Length);
            }

            float gain = Unit(Master), music = Unit(Music), fx = Unit(Effects), presence = Unit(Presence);
            _foley.SetContact(Surface, Pan, world, Unit(WallSlide));
            float speed = Unit(Speed) * Unit((presence - .7f) * 4);
            for (int i = 0; i < data.Length; i += channels)
            {
                if (_countdown-- <= 0) PulseScore();
                if (_impactDelay > 0) _impactDelay--;
                if (_touchDelay > 0) _touchDelay--;
                if (_duckHold > 0 && --_duckHold == 0) _duckTarget = 0;
                _duck = Smooth(_duck, _duckTarget, (_duckTarget > _duck ? .87f : .055f) * _slew);
                _master = Smooth(_master, gain, _slew);
                _music = Smooth(_music, music, _slew);
                _fx = Smooth(_fx, fx, _slew);
                _roll = Smooth(_roll, speed, .18f * _slew);
                _ambience = Smooth(_ambience, presence, .11f * _slew);
                float ml = 0, mr = 0, sl = 0, sr = 0;
                for (int j = 0; j < _voices.Length; j++)
                {
                    ref Voice v = ref _voices[j];
                    if (v.Duration == 0 || v.Age++ < 0) continue;
                    float tone = Sine(v.Phase) + v.Harmonic * Sine(v.Partial);
                    v.Harmonic *= v.BrightnessDecay;
                    if (v.MalletGain > .00002f)
                    {
                        tone += v.MalletGain * Sine(v.MalletPhase);
                        v.MalletPhase += v.MalletStep;
                        v.MalletPhase -= (int)v.MalletPhase;
                        v.MalletGain *= v.MalletDecay;
                    }
                    float value = v.Gain * Math.Min(1, v.Age * v.Attack) * tone;
                    v.Phase += v.Step;
                    v.Phase -= (int)v.Phase;
                    v.Partial += v.Step * v.Ratio;
                    v.Partial -= (int)v.Partial;
                    v.Gain *= v.Decay;
                    if (v.Age >= v.Duration || v.Gain < .000005f) v.Duration = 0;
                    if (v.Bed) { ml += value * v.Left; mr += value * v.Right; }
                    else { sl += value * v.Left; sr += value * v.Right; }
                }

                _foley.Mix(_roll, ref ml, ref mr, ref sl, ref sr);
                _hall.Process(ref ml, ref mr);
                _room.Process(ref sl, ref sr);
                float bed = _music * _ambience * (1 - _duck * _fx);
                float l = Limit(_master * (ml * bed + sl * _fx));
                float r = Limit(_master * (mr * bed + sr * _fx));
                if (channels == 1) data[i] = (l + r) * .5f;
                else
                {
                    data[i] = l;
                    data[i + 1] = r;
                    for (int c = 2; c < channels; c++) data[i + c] = 0;
                }
            }
        }

        // A damped, orthogonal four-line feedback network. Separate rooms keep both faders independent.
        private sealed class Space
        {
            private readonly float[][] _lines;
            private readonly int[] _heads = new int[4];
            private float _feedback;
            private readonly float _damping;
            public void SetDecay(float decay) => _feedback = decay * .5f;
            private readonly float[] _low = new float[4];

            public Space(int rate, float feedback)
            {
                _feedback = feedback * .5f;
                _damping = 1 - (float)Math.Pow(.61, 48000.0 / rate);
                _lines = new[] { new float[rate * 61 / 1000], new float[rate * 83 / 1000],
                    new float[rate * 107 / 1000], new float[rate * 137 / 1000] };
            }

            private void Store(int i, float value)
            {
                // Keep a silent room free of subnormal feedback on mobile CPUs.
                _lines[i][_heads[i]] = Math.Abs(value) < 1e-18f ? 0 : value;
                if (++_heads[i] == _lines[i].Length) _heads[i] = 0;
            }

            public void Process(ref float l, ref float r)
            {
                for (int i = 0; i < 4; i++)
                {
                    float value = _low[i] + _damping * (_lines[i][_heads[i]] - _low[i]);
                    _low[i] = Math.Abs(value) < 1e-18f ? 0 : value;
                }
                float a = _low[0] + _low[1], b = _low[0] - _low[1];
                float c = _low[2] + _low[3], d = _low[2] - _low[3];
                Store(0, l + (a + c) * _feedback);
                Store(1, r + (b + d) * _feedback);
                Store(2, .54f * l + (a - c) * _feedback);
                Store(3, -.54f * r + (b - d) * _feedback);
                l += .23f * (_low[0] + _low[3]);
                r += .23f * (_low[1] - _low[2]);
            }
        }
    }
}
