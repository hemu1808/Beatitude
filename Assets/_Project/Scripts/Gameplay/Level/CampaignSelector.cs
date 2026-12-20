using System;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Rank a fixed set of B1 seeds within the current biome and phone-size cap.</summary>
    public static class CampaignSelector
    {
        private const int Candidates = 7;

        public static int SelectSeed(LevelData level, float rating)
        {
            var loader = new LevelLoader();
            var analyzer = new MazeDifficultyAnalyzer(new MazeSolver());
            var choices = new (int cost, int seed)[Candidates];
            for (int i = 0; i < Candidates; i++)
            {
                var candidate = new LevelData
                {
                    Seed = unchecked(level.Seed + i * 104729),
                    Biome = level.Biome, Width = level.Width, Height = level.Height,
                    CollectibleCount = level.CollectibleCount
                };
                choices[i] = (Measure(candidate, loader, analyzer), candidate.Seed);
            }
            Array.Sort(choices);
            // Ease into each five-maze chapter and raise the target gradually toward its finale.
            float fraction = (rating - .1f) / .9f + (level.LevelIndex % 5 - 2) * .04f;
            int rank = (int)Math.Round(MathExtensions.Clamp01(fraction) * (Candidates - 1));
            return choices[rank].seed;
        }

        private static int Measure(LevelData level, LevelLoader loader, MazeDifficultyAnalyzer analyzer)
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
            int detour = Math.Max(0, route.FullCollectionMoves - moves);
            // Integer weights make ties reproducible. Extra pickup steps count less than required steps.
            return 2 * moves + 6 * decisions + 3 * turns + 2 * branch + detour + 4 * mechanisms;
        }
    }
}
