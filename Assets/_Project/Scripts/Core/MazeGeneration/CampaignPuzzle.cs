using System;
using System.Collections.Generic;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>Versioned journey identities shared by saves, the atlas and handcrafted boards.</summary>
    public sealed class CampaignPuzzle
    {
        public static readonly CampaignPuzzle Court = new CampaignPuzzle(3, "S1-COURT", "Sun Court",
            "The sun marks a fork. Both halls meet again at the far corner.");
        public static readonly CampaignPuzzle Rink = new CampaignPuzzle(12, "C1-RINK", "Frost Bend",
            "Glide on blue ice. Brake on amber sand before the turn.");
        public static readonly CampaignPuzzle Crossing = new CampaignPuzzle(17, "V1-CROSS", "Dusk Crossing",
            "The portal works once. Follow the ice to a hidden crystal.");
        public static readonly CampaignPuzzle Breeze = new CampaignPuzzle(20, "A1-BREEZE", "First Wind",
            "Cross the wind hub when it points up. Sand slows your landing.");
        public static readonly CampaignPuzzle Duet = new CampaignPuzzle(7, "G1-DUET", "Garden Duet");
        public static readonly CampaignPuzzle Reeds = new CampaignPuzzle(8, "G1-REEDS", "Reed Court");
        public static readonly CampaignPuzzle Bells = new CampaignPuzzle(9, "G1-BELLS", "Bell Garden");
        public static readonly CampaignPuzzle Prism = new CampaignPuzzle(14, "C1-PRISM", "Prism Stair",
            "Glide across blue ice. Slow down on stone before the next turn.");
        public static readonly CampaignPuzzle Eclipse = new CampaignPuzzle(19, "V1-ECLIPSE", "Eclipse Well",
            "The violet portal skips the outer bend. Double back after landing to find its crystal.");
        public static readonly CampaignPuzzle Loom = new CampaignPuzzle(24, "A1-LOOM", "Sky Loom",
            "Cross the teal wind hub. Use amber sand to brake after the ice and visit both side towers.");
        public static readonly CampaignPuzzle Vault = new CampaignPuzzle(4, "S1-VAULT", "Sun Vault",
            "At each sun, two paths lead to the same turn. Look for crystals in the outer halls.");
        public static readonly IReadOnlyList<CampaignPuzzle> Gardens = Array.AsReadOnly(new[] { Duet, Reeds, Bells });
        public static readonly IReadOnlyList<CampaignPuzzle> Finales = Array.AsReadOnly(new[] { Vault, Bells, Prism, Eclipse, Loom });

        public int Index { get; }
        public string Code { get; }
        public string Title { get; }
        public string Guide { get; }
        public int Biome => Index / 5;
        public bool Finale => Index % 5 == 4;

        private CampaignPuzzle(int index, string code, string title, string guide = null)
        {
            Index = index;
            Code = code;
            Title = title;
            Guide = guide;
        }

        public static CampaignPuzzle Workshop(int biome) => biome >= 0 && biome < 5 && biome != 1
            ? new CampaignPuzzle(biome * 5, "BW1", "Workshop")
            : throw new ArgumentOutOfRangeException(nameof(biome));

        public static CampaignPuzzle At(int index)
        {
            if (index == Court.Index) return Court;
            if (index == Rink.Index) return Rink;
            if (index == Crossing.Index) return Crossing;
            if (index == Breeze.Index) return Breeze;
            if (index == Duet.Index) return Duet;
            if (index == Reeds.Index) return Reeds;
            for (int i = 0; i < Finales.Count; i++)
                if (Finales[i].Index == index) return Finales[i];
            return null;
        }

        // A saved puzzle is meaningful only in its own campaign slot.
        public static CampaignPuzzle Saved(int index, string code)
        {
            var puzzle = At(index);
            return puzzle != null && puzzle.Code == code ? puzzle : null;
        }
    }
}
