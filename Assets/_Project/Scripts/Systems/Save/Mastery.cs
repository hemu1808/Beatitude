using System;
using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Sound;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Beatitude.Systems.Save
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class Mastery
    {
        public static readonly string[] Titles = { "Arrival", "Full bloom", "Compass", "Sunrise", "Echo", "Traveller", "Swift", "Pathfinder" };
        public static readonly string[] Goals = { "Clear a maze", "Find every crystal", "Meet par without hints",
            "Complete a daily maze", "Beat your own time", "Clear all five biomes",
            "Beat direct par in seconds without hints", "Find every crystal in all five biomes" };
        public static readonly string[] Pearls = { "Opal", "Jade", "Rose quartz", "Solar", "Moonstone" };
        public static readonly string[] Trails = { "Off", "Mist", "Fireflies", "Aurora", "Embers" };

        [JsonProperty("chapters")] private int _chapters;
        [JsonProperty("explored")] private int _explored;

        internal void RestoreChapters(int nextLevel)
        {
            // Progression is sequential. Older saves may predate the atlas entirely.
            _chapters |= (1 << Math.Min(5, Math.Max(0, nextLevel / 5))) - 1;
        }

        public int AwardObjectives(int biome, bool swift, bool all)
        {
            if (biome < 0 || biome > 4) return 0;
            if (all) _explored |= 1 << biome;
            int before = Badges;
            Badges |= (swift ? 64 : 0) | (_explored == 31 ? 128 : 0);
            return before ^ Badges;
        }

        public string Encore(int world) => Earned(6) && Earned(7) && UnlockedTheme(world) != null
            ? new[] { "13243542", "25241321", "35425312", "54203120", "51342531" }[world] : null;

        [JsonProperty("badges")] public int Badges { get; private set; }
        [JsonProperty("biomes")] public int Biomes { get; private set; }
        [JsonProperty("pearl")] public int Pearl { get; private set; }
        [JsonProperty("trail")] public int Trail { get; private set; }
        [JsonProperty("atlas")] public Dictionary<int, string> Atlas { get; } = new Dictionary<int, string>();
        [JsonProperty("melodies")] private readonly Dictionary<int, string> _melodies = new Dictionary<int, string>();

        // Existing clears unlock their theme immediately. A theme never replaces a player's edit on its own.
        public string UnlockedTheme(int world) => world >= 0 && world < 5 && (Biomes & (1 << world)) != 0
            ? SanctuaryScore.IslandTheme(world) : null;

        public string UnlockedFinale(int world)
        {
            if (world < 0 || world >= CampaignPuzzle.Finales.Count) return null;
            var puzzle = CampaignPuzzle.Finales[world];
            return (_chapters & (1 << world)) != 0 ||
                (Atlas.TryGetValue(puzzle.Index, out var code) && (CampaignPuzzle.Saved(puzzle.Index, code) == puzzle ||
                 (MazeChallenge.TryParse(code, out var board) && board.Biome == world)))
                ? SanctuaryScore.FinaleTheme(world) : null;
        }

        public string Melody(int world) => _melodies.TryGetValue(world, out var notes) ? notes : null;

        public void SetMelody(int world, string notes)
        {
            if (world < 0 || world >= 5) return;
            if (SanctuaryScore.IsMelody(notes) && notes != "00000000") _melodies[world] = notes;
            else _melodies.Remove(world);
        }

        public bool Earned(int index) => (Badges & (1 << index)) != 0;
        public int Count
        {
            get
            {
                int total = 0;
                for (int i = 0; i < Titles.Length; i++) if (Earned(i)) total++;
                return total;
            }
        }

        public int PearlCount => 1 + (Count + 1) / 2;
        public int TrailCount => 1 + Count / 2;
        public void NextPearl() => Pearl = (Pearl + 1) % PearlCount;
        public void NextTrail() => Trail = (Trail + 1) % TrailCount;

        public int Award(MazeChallenge board, int campaignLevel, bool allCrystals, bool par, bool daily, bool faster)
        {
            return Award(board.Code, board.Biome, campaignLevel, allCrystals, par, daily, faster);
        }

        public int Award(CampaignPuzzle puzzle, bool allCrystals, bool par) =>
            Award(puzzle.Code, puzzle.Biome, puzzle.Index, allCrystals, par, false, false);

        private int Award(string code, int biome, int campaignLevel, bool allCrystals, bool par, bool daily, bool faster)
        {
            if (campaignLevel >= 0 && campaignLevel < 25) Atlas[campaignLevel] = code;
            Biomes |= 1 << biome;
            int before = Badges;
            Badges |= 1 | (allCrystals ? 2 : 0) | (par ? 4 : 0) | (daily ? 8 : 0) |
                (faster ? 16 : 0) | (Biomes == 31 ? 32 : 0);
            return Badges ^ before;
        }

        internal Mastery Snapshot()
        {
            var copy = new Mastery { _chapters = _chapters, _explored = _explored, Badges = Badges, Biomes = Biomes, Pearl = Pearl, Trail = Trail };
            foreach (var pair in Atlas) copy.Atlas.Add(pair.Key, pair.Value);
            foreach (var pair in _melodies) copy._melodies.Add(pair.Key, pair.Value);
            return copy;
        }

        internal static Mastery Read(JObject data)
        {
            int Value(string key, int maximum) => int.TryParse(data?[key]?.ToString(), out int value) &&
                value >= 0 && value <= maximum ? value : 0;
            var result = new Mastery { _chapters = Value("chapters", 31), _explored = Value("explored", 31),
                Badges = Value("badges", 255), Biomes = Value("biomes", 31) };
            result.Pearl = Value("pearl", result.PearlCount - 1);
            result.Trail = Value("trail", result.TrailCount - 1);
            if (data?["melodies"] is JObject melodies)
                for (int i = 0; i < 5; i++)
                    result.SetMelody(i, (melodies[i.ToString()] as JValue)?.Value as string);
            if (data?["atlas"] is JObject atlas)
                for (int i = 0; i < 25; i++)
                {
                    string code = (atlas[i.ToString()] as JValue)?.Value as string;
                    if (CampaignPuzzle.Saved(i, code) != null) result.Atlas[i] = code;
                    else if (MazeChallenge.TryParse(code, out var maze) && maze.Biome == i / 5)
                        result.Atlas[i] = maze.Code;
                }
            return result;
        }
    }
}
