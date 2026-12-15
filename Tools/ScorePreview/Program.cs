using System;
using System.IO;
using Beatitude.Core.Sound;

// Feed the real game DSP a deterministic gesture sequence every 10 ms.
const int rate = 48000;
bool isolated = args.Length > 1 && args[1] == "--effects";
int segment = isolated ? 400 : 1200;
int frames = 5 * segment;
int samples = rate / 100 * frames;
var score = new SanctuaryScore(rate) { Presence = 1, Music = isolated ? 0 : .8f };
if (args.Length > 1 && !isolated)
{
    if (!SanctuaryScore.IsMelody(args[1])) throw new ArgumentException("Use eight digits from 0 to 5.");
    score.SetMelody(args[1]);
}
var buffer = new float[2 * rate / 100];
string path = Path.GetFullPath(args.Length > 0 ? args[0] : "artifacts/Beatitude.wav");
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
using var writer = new BinaryWriter(File.Create(path));
writer.Write("RIFF"u8);
writer.Write(samples * 4 + 36);
writer.Write("WAVEfmt "u8);
writer.Write(16);
writer.Write((short)1);
writer.Write((short)2);
writer.Write(rate);
writer.Write(rate * 4);
writer.Write((short)4);
writer.Write((short)16);
writer.Write("data"u8);
writer.Write(samples * 4);
double peak = 0, rms = 0;

for (int frame = 0; frame < frames; frame++)
{
    int t = frame % segment;
    score.Biome = frame / segment;
    score.Progress = Math.Min(1, t / (segment * .75f));
    score.Tension = .6f * (1 - score.Progress);
    score.Pan = .53f * MathF.Sin((score.Progress - .5f) * MathF.PI);
    score.Surface = PearlSurface.Stone;
    if (isolated) Effects(t);
    else Journey(t);
    score.Render(buffer, 2);
    for (int i = 0; i < buffer.Length; i++)
    {
        int remaining = samples - 1 - (frame * buffer.Length + i) / 2;
        float sample = buffer[i] * Math.Min(1, remaining / (rate * (isolated ? .45f : 1.6f)));
        if (!(Math.Abs(sample) < 1)) throw new InvalidDataException("Invalid audio sample");
        peak = Math.Max(peak, Math.Abs(sample));
        rms += sample * sample;
        writer.Write((short)(sample * 32767));
    }
}
if (peak == 0) throw new InvalidDataException("Silent render");
Console.WriteLine($"{path}   Peak {peak:0.000}   RMS {Math.Sqrt(rms / (samples * 2)):0.000}");

void Journey(int t)
{
    score.Speed = t < 890 ? .7f * MathF.Abs(MathF.Sin(t * .006f)) : 0;
    if (score.Biome == 2 && t >= 618 && t < 812) score.Surface = PearlSurface.Ice;
    if (score.Biome == 4 && t >= 655 && t < 810) score.Surface = t < 735 ? PearlSurface.Wind : PearlSurface.Sand;
    switch (t)
    {
        case 0: score.Play(Strike.Arrive); break;
        case 135: score.Play(Strike.Stone, -.4f, .42f); break;
        case 226: score.Play(Strike.Gem, -.51f); break;
        case 417: score.Play(Strike.Gem, .29f); break;
        case 519: score.Play(Strike.FullSet, .54f); break;
        case 687:
            if (score.Biome == 1) score.Play(Strike.Turn);
            if (score.Biome == 3) score.Play(Strike.Passage);
            if (score.Biome == 4) score.Play(Strike.Wind);
            break;
        case 901: score.Play(Strike.Resolve); break;
    }
}

void Effects(int t)
{
    score.Speed = .18f + .68f * MathF.Sin(MathF.PI * t / segment);
    switch (score.Biome)
    {
        case 0:
            if (t == 20) score.Play(Strike.Touch);
            if (t == 110 || t == 235) score.Play(Strike.Stone, score.Pan, t == 110 ? .3f : .95f);
            break;
        case 1:
            if (t == 15 || t == 92) score.Play(Strike.Gem, score.Pan);
            if (t == 174) score.Play(Strike.FullSet, score.Pan);
            if (t == 295) score.Play(Strike.Turn);
            break;
        case 2:
            if (t >= 30 && t < 360) score.Surface = PearlSurface.Ice;
            break;
        case 3:
            if (t == 93) score.Play(Strike.Passage);
            break;
        case 4:
            score.Surface = t < 162 ? PearlSurface.Wind : PearlSurface.Sand;
            if (t == 12) score.Play(Strike.Wind);
            break;
    }
}
