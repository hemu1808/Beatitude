using System;
using System.Collections.Generic;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>Versioned journey identities shared by saves, the atlas and the Garden layouts.</summary>
    public sealed class GardenPuzzle
    {
        public static readonly GardenPuzzle Duet = new GardenPuzzle(7, "G1-DUET", "Garden Duet");
        public static readonly GardenPuzzle Reeds = new GardenPuzzle(8, "G1-REEDS", "Reed Court");
        public static readonly GardenPuzzle Bells = new GardenPuzzle(9, "G1-BELLS", "Bell Garden");
        public static readonly IReadOnlyList<GardenPuzzle> Sequence = Array.AsReadOnly(new[] { Duet, Reeds, Bells });

        public int Index { get; }
        public string Code { get; }
        public string Title { get; }
        public bool Finale => this == Bells;

        private GardenPuzzle(int index, string code, string title)
        {
            Index = index;
            Code = code;
            Title = title;
        }

        public static GardenPuzzle At(int index)
        {
            int offset = index - Duet.Index;
            return offset >= 0 && offset < Sequence.Count ? Sequence[offset] : null;
        }

        // A saved puzzle is meaningful only in its own campaign slot.
        public static GardenPuzzle Saved(int index, string code)
        {
            var puzzle = At(index);
            return puzzle != null && puzzle.Code == code ? puzzle : null;
        }
    }
}
