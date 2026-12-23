using System;
using System.Collections.Generic;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Rank a fixed set of B1 seeds within the current biome and phone-size cap.</summary>
    public static class CampaignSelector
    {
        private const int Candidates = 7;

        // Campaign generation only. Existing attempts and shared B1 boards keep their dimensions.
        private static readonly int[] ChapterSize = { 8, 8, 8, 9, 7 };
        private static readonly int[] ChapterMoves = { 32, 38, 46, 54, 62 };

        public static int Size(int index, int requested)
        {
            int maximum = index >= 25 ? Math.Min(12, 9 + (index - 25) / 5) :
                ChapterSize[index / 5] + (index % 5 >= 3 && index >= 5 ? 1 : 0);
            // Keep a shorter approach to each fixed finale even on the relief setting.
            int minimum = index >= 25 ? 7 : 5 + Math.Min(2, index / 10) + (index % 5 == 3 ? 1 : 0);
            return Math.Min(maximum, Math.Max(minimum, requested));
        }

        public static int SelectSeed(LevelData level, float rating)
        {
            var loader = new LevelLoader();
            var analyzer = new MazeDifficultyAnalyzer(new MazeSolver());
            var choices = new (int excess, int cost, int seed)[Candidates * 2];
            int budget = IndexBudget(level.LevelIndex);
            bool approach = level.LevelIndex < 25 && level.LevelIndex % 5 == 3;
            int minimumDirect = approach ? 12 + 2 * (level.LevelIndex / 5) : 0;
            int directBudget = level.LevelIndex < 25 ? 24 + (level.LevelIndex % 5) * 5 : 64;
            static int IndexBudget(int index) => index >= 25 ? Math.Min(160, 88 + (index - 25) / 5 * 6) :
                ChapterMoves[index / 5] + 6 * (index % 5);
            for (int i = 0; i < choices.Length; i++)
            {
                var candidate = new LevelData
                {
                    Seed = unchecked(level.Seed + i * 104729),
                    Biome = level.Biome, Width = level.Width, Height = level.Height,
                    CollectibleCount = level.CollectibleCount
                };
                int cost = Measure(candidate, loader, analyzer, out int full, out int direct);
                int excess = Math.Max(0, full - budget) + 2 * Math.Max(0, direct - directBudget);
                if (approach) excess += 2 * Math.Max(0, minimumDirect - direct) + Math.Max(0, budget / 2 - full);
                choices[i] = (excess, cost, candidate.Seed);
            }
            Array.Sort(choices);
            // Ease into each five-maze chapter and raise the target gradually toward its finale.
            float fraction = (rating - .1f) / .9f + (level.LevelIndex % 5 - 2) * .04f;
            // Rank the seven closest to the chapter budget by their actual route difficulty.
            Array.Sort(choices, 0, Candidates, Comparer<(int excess, int cost, int seed)>.Create(
                (a, b) => a.cost != b.cost ? a.cost.CompareTo(b.cost) : a.seed.CompareTo(b.seed)));
            int rank = (int)Math.Round(MathExtensions.Clamp01(fraction) * (Candidates - 1));
            return choices[rank].seed;
        }

        private static int Measure(LevelData level, LevelLoader loader, MazeDifficultyAnalyzer analyzer, out int full, out int direct)
        {
            var grid = loader.BuildMaze(level);
            var features = new MazeFeatures(grid, level.Biome);
            var pickups = loader.PlaceCrystals(grid, level, new CollectibleRegistry(), features);
            var route = new CrystalRoute(grid, pickups, features.Gate, features.Portal);
            var cell = grid.StartCell.GetOrElse(default);
            var exit = grid.EndCell.GetOrElse(default);
            bool activated = false;
            MazeCell? previous = null;
            int moves = 0, turns = 0, decisions = 0, mechanisms = 0;

            // With an empty pickup mask the same planner gives the shortest legal direct route.
            // Count choices after removing the way back. A bent corridor is a turn, not a fork.
            while (cell != exit)
            {
                var next = route.Next(cell, 0, activated);
                if (!next.HasValue || ++moves > grid.CellCount * 2)
                    throw new InvalidOperationException("Campaign route did not reach its arch.");
                var aim = next.Value;
                int options = 0;
                foreach (var direction in DirectionExtensions.All())
                    if (grid.IsConnected(cell, direction)) options++;
                if (activated && features.Gate.HasValue &&
                    (cell == features.Gate.Value.plate || cell == features.Gate.Value.wall)) options++;
                if (options - (previous.HasValue ? 1 : 0) > 1) decisions++;
                bool turn = previous.HasValue && previous.Value.X != aim.X && previous.Value.Y != aim.Y;
                if (turn) turns++;
                if (cell == features.Ice || cell == features.Sand) mechanisms += turn ? 3 : 1;
                if (cell == features.Wind?.pivot) mechanisms += options + (turn ? 2 : 0);
                if (cell == features.Gate?.plate && aim == features.Gate?.wall) mechanisms += 2;

                previous = cell;
                cell = aim;
                if (!activated && cell == features.Gate?.plate) activated = true;
                if (!activated && cell == features.Portal?.entry)
                {
                    cell = features.Portal.Value.landing;
                    previous = null;
                    activated = true;
                    mechanisms += 2;
                }
            }

            int branch = analyzer.Analyze(grid).LongestDeadEndDepth;
            direct = moves;
            full = route.FullCollectionMoves;
            int detour = Math.Max(0, full - moves);
            // Integer weights make ties reproducible. Extra pickup steps count less than required steps.
            return 2 * moves + 6 * decisions + 3 * turns + 2 * branch + detour + 4 * mechanisms;
        }
    }
}
