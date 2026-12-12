using System;
using System.IO;
using Beatitude.Core.Sound;

// Render exactly the same audio engine used by the Unity callback, without an audio device.
const int rate = 48000, duration = 60, bytes = rate * duration * 4;
var score = new SanctuaryScore(rate) { Presence = 1 };
if (args.Length > 1)
{
    if (!SanctuaryScore.IsMelody(args[1])) throw new ArgumentException("Use eight digits from 0 to 5.");
    score.SetMelody(args[1]);
}
var buffer = new float[960];
string path = Path.GetFullPath(args.Length > 0 ? args[0] : "artifacts/Beatitude.wav");
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
using var writer = new BinaryWriter(File.Create(path));
writer.Write("RIFF"u8);
writer.Write(bytes + 36);
writer.Write("WAVEfmt "u8);
writer.Write(16);
writer.Write((short)1);
writer.Write((short)2);
writer.Write(rate);
writer.Write(rate * 4);
writer.Write((short)4);
writer.Write((short)16);
writer.Write("data"u8);
writer.Write(bytes);
double peak = 0, rms = 0, side = 0;

for (int frame = 0; frame < duration * 100; frame++)
{
    int t = frame % 1200;
    score.Biome = frame / 1200;
    score.Speed = t < 890 ? .7f * MathF.Abs(MathF.Sin(t * .006f)) : 0;
    score.Progress = Math.Min(1, t / 900f);
    score.Tension = .6f * (1 - score.Progress);
    switch (t)
    {
        case 0: score.Play(Strike.Arrive); break;
        case 135: score.Play(Strike.Stone, -.4f, .42f); break;
        case 226: score.Play(Strike.Gem, -.51f); break;
        case 417: score.Play(Strike.Gem, .29f); break;
        case 519: score.Play(Strike.Gem, .54f); break;
        case 687:
            if (score.Biome == 1 || score.Biome == 4) score.Play(Strike.Turn);
            if (score.Biome == 3) score.Play(Strike.Passage);
            break;
        case 901: score.Play(Strike.Resolve); break;
    }
    score.Render(buffer, 2);
    float fade = Math.Min(1, (duration * 100 - frame - 1) / 160f);
    for (int i = 0; i < buffer.Length; i++)
    {
        float sample = buffer[i] * fade;
        if (!(Math.Abs(sample) < 1)) throw new InvalidDataException("Invalid audio sample");
        peak = Math.Max(peak, Math.Abs(sample));
        rms += sample * sample;
        if (i % 2 == 0) side += Math.Abs(sample - buffer[i + 1] * fade);
        writer.Write((short)(sample * 32767));
    }
}
if (peak == 0 || side == 0) throw new InvalidDataException("Silent or mono render");
Console.WriteLine($"{path}   Peak {peak:0.000}   RMS {Math.Sqrt(rms / (rate * duration * 2)):0.000}");
