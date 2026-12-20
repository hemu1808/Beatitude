using System;

namespace Beatitude.Core.Sound
{
    public enum PearlSurface { Stone, Ice, Sand, Wind }

    /// <summary>Continuous contact and air sounds. Geometry changes crossfade while the pearl rolls.</summary>
    internal sealed class PearlFoley
    {
        private readonly float _dt, _slew, _level;
        private uint _seed = 479823u;
        private float _ice, _sand, _wind, _pan, _rumble, _grain, _dust;
        private float _slide, _slideTarget;
        private float _rollPhase, _glidePhase, _gustPhase, _leftAir, _rightAir;
        private float _iceTarget, _sandTarget, _windTarget, _panTarget, _airRate;

        public PearlFoley(int rate)
        {
            _dt = 1f / rate;
            _slew = 34f / rate;
            // Keep filtered noise energy comparable at common output rates.
            _level = (float)Math.Sqrt(rate / 48000f);
        }

        public void SetContact(PearlSurface surface, float pan, int biome, float slide)
        {
            _slideTarget = slide;
            _panTarget = pan >= -1 && pan <= 1 ? pan : 0;
            _iceTarget = surface == PearlSurface.Ice ? 1 : 0;
            _sandTarget = surface == PearlSurface.Sand ? 1 : 0;
            _windTarget = surface == PearlSurface.Wind ? 1 : 0;
            _airRate = _dt * (biome == 3 ? 270 : biome == 1 ? 1200 : 630);
        }

        private float Noise()
        {
            _seed = unchecked(1664525u * _seed + 1013904223u);
            return _seed * (2f / uint.MaxValue) - 1;
        }

        private float Wave(ref float phase, float frequency)
        {
            phase += frequency * _dt;
            phase -= (int)phase;
            return SanctuaryScore.Sine(phase);
        }

        public void Mix(float speed, ref float ml, ref float mr, ref float sl, ref float sr)
        {
            _ice = SanctuaryScore.Smooth(_ice, _iceTarget, _slew);
            _sand = SanctuaryScore.Smooth(_sand, _sandTarget, _slew);
            _wind = SanctuaryScore.Smooth(_wind, _windTarget, _slew);
            _pan = SanctuaryScore.Smooth(_pan, _panTarget, _slew);
            _slide = SanctuaryScore.Smooth(_slide, _slideTarget, _slew);

            // Two separate air streams keep the room audible around centered notes.
            float white = Noise();
            _leftAir += (white - _leftAir) * _airRate;
            _rightAir += (Noise() - _rightAir) * _airRate;
            float gust = Wave(ref _gustPhase, .067f);
            ml += _leftAir * _level * (.033f + .014f * gust);
            mr += _rightAir * _level * (.033f - .012f * gust);

            _rumble += (white - _rumble) * ((460 + speed * 760) * _dt);
            _grain += (white - _grain) * ((2300 + speed * 2900) * _dt);
            _dust += (white - _dust) * Math.Min(.94f, 14900 * _dt);
            float contact = Wave(ref _rollPhase, 3.5f + 13f * speed);
            float stone = (_grain - _rumble) * (.065f + .016f * contact) + .047f * _rumble;
            float brush = (_dust - _grain) * (.059f + .031f * contact);
            float air = .132f * _rumble * (1 + .38f * gust);
            // Smooth speed bends the pitch of the runner on ice.
            float glide = Wave(ref _glidePhase, 510f + 405f * speed + 4f * contact);
            float texture = stone + (brush - stone) * _sand + (air - stone) * _wind
                + (.018f * _dust - stone) * _ice;
            // Mix a quiet, continuous high-frequency scrape through the effects bus only.
            float scrape = (_dust - _grain) * (.024f + .005f * contact) * _slide;
            float rolling = speed * (_level * (texture + scrape) + .021f * glide * _ice);
            sl += rolling * (1 - .65f * _pan);
            sr += rolling * (1 + .65f * _pan);
        }
    }
}
