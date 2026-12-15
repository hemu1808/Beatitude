using System;
using System.Collections.Generic;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>Version one identifies a layout, including its pickups, across all modes.</summary>
    public sealed class MazeChallenge
    {
        private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        public const int MaxCrystals = 5;

        /// <summary>The five fixed B1 layouts in chapter order, shared with the offline walkthrough.</summary>
        public static readonly IReadOnlyList<string> Samples = Array.AsReadOnly(new[]
        {
            "B1-0000-7T80-5K", "B1-0002-5P19-EJ", "B1-000D-RWJD-M4", "B1-1GH1-Y9BD-3Z", "B1-0006-1DMH-R0"
        });

        public int Seed { get; }
        public int Biome { get; }
        public int Size { get; }
        public int Crystals { get; }
        public string Code { get; }

        public MazeChallenge(int seed, int biome, int size, int crystals)
        {
            if (biome < 0 || biome > 4) throw new ArgumentOutOfRangeException(nameof(biome));
            if (size < 5 || size > 12) throw new ArgumentOutOfRangeException(nameof(size));
            if (crystals < 2 || crystals > MaxCrystals) throw new ArgumentOutOfRangeException(nameof(crystals));
            Seed = seed;
            Biome = biome;
            Size = size;
            Crystals = crystals;

            // 32 seed bits + 3 biome + 3 size + 2 crystal count = eight base-32 digits.
            int settings = (biome << 5) | ((size - 5) << 2) | (crystals - 2);
            ulong data = ((ulong)unchecked((uint)seed) << 8) | (byte)settings;
            ulong value = (data << 10) | Checksum(data);
            var digits = new char[10];
            for (int i = digits.Length - 1; i >= 0; --i)
            {
                digits[i] = Alphabet[(int)(value & 31)];
                value >>= 5;
            }
            Code = $"B1-{new string(digits, 0, 4)}-{new string(digits, 4, 4)}-{new string(digits, 8, 2)}";
        }

        // CRC-10 detects transcription errors. This is an offline layout code, not proof of a score.
        private static uint Checksum(ulong data)
        {
            uint crc = 0;
            for (int bit = 39; bit >= 0; --bit)
            {
                uint feedback = (crc >> 9) ^ (uint)((data >> bit) & 1);
                crc = (crc << 1) & 1023;
                if (feedback != 0) crc ^= 0x233;
            }
            return crc;
        }

        public static bool TryParse(string text, out MazeChallenge challenge)
        {
            challenge = null;
            if (string.IsNullOrWhiteSpace(text) || text.Length > 40) return false;
            string key = text.Trim().Replace("-", "").Replace(" ", "").ToUpperInvariant();
            if (key.Length != 12 || !key.StartsWith("B1", StringComparison.Ordinal)) return false;
            ulong value = 0;
            for (int i = 2; i < key.Length; ++i)
            {
                int digit = Alphabet.IndexOf(key[i]);
                if (digit < 0) return false;
                value = (value << 5) | (uint)digit;
            }
            ulong data = value >> 10;
            int biome = (int)((data >> 5) & 7);
            if (biome > 4 || Checksum(data) != (value & 1023)) return false;
            challenge = new MazeChallenge(unchecked((int)(data >> 8)), biome,
                (int)((data >> 2) & 7) + 5, (int)(data & 3) + 2);
            return true;
        }
    }
}
