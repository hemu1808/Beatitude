using System;
using System.Collections.Generic;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Hand-drawn corridors. Each path joins its corners in order, starting at the southwest origin.</summary>
    public sealed class FinaleLayout
    {
        private static readonly FinaleLayout Court = new FinaleLayout(CampaignPuzzle.Court, 7,
            MazeFeatures.WithForks(C(2,4)), new[] { C(1,1), C(5,3), C(4,5) },
            new[] { C(0,0), C(6,0), C(6,2), C(0,2), C(0,4), C(5,4), C(5,6), C(6,6) },
            new[] { C(2,4), C(2,5), C(5,5) }, new[] { C(0,0), C(0,1), C(5,1) },
            new[] { C(0,3), C(6,3), C(6,5) }, new[] { C(0,4), C(0,6), C(4,6) },
            new[] { C(0,5), C(1,5) });

        private static readonly FinaleLayout Rink = new FinaleLayout(CampaignPuzzle.Rink, 6,
            new MazeFeatures(new[] { C(1,0), C(2,0), C(3,0), C(4,2), C(3,2) }, new[] { C(4,0), C(2,2) }),
            new[] { C(4,1), C(3,3), C(2,5) },
            new[] { C(0,0), C(5,0), C(5,2), C(0,2), C(0,4), C(5,4), C(5,5) },
            new[] { C(5,1), C(0,1) }, new[] { C(0,3), C(5,3) }, new[] { C(0,4), C(0,5), C(4,5) });

        private static readonly FinaleLayout Crossing = new FinaleLayout(CampaignPuzzle.Crossing, 7,
            new MazeFeatures(new[] { C(1,1), C(2,1), C(3,1) }, Array.Empty<MazeCell>(), (C(5,0), C(4,2))),
            new[] { C(4,1), C(6,2), C(2,5) },
            new[] { C(0,0), C(6,0), C(6,2), C(0,2), C(0,4), C(6,4), C(6,6) },
            new[] { C(0,0), C(0,1), C(5,1) }, new[] { C(0,3), C(6,3) },
            new[] { C(1,4), C(1,5), C(5,5) }, new[] { C(0,4), C(0,6), C(5,6) });

        private static readonly FinaleLayout Breeze = new FinaleLayout(CampaignPuzzle.Breeze, 7,
            new MazeFeatures(C(3,3), new[] { C(1,0), C(2,0) }, new[] { C(3,1), C(3,4), C(4,3) }),
            new[] { C(1,3), C(6,3), C(2,6) },
            new[] { C(0,0), C(3,0), C(3,5), C(0,5), C(0,6), C(6,6) },
            new[] { C(0,0), C(0,2), C(2,2) }, new[] { C(0,1), C(2,1) },
            new[] { C(3,3), C(0,3), C(0,4), C(2,4) }, new[] { C(3,3), C(6,3), C(6,5), C(4,5) },
            new[] { C(6,4), C(4,4) }, new[] { C(3,0), C(6,0), C(6,2), C(4,2), C(4,1), C(5,1) });

        private static readonly FinaleLayout Prism = new FinaleLayout(CampaignPuzzle.Prism, 7,
            new MazeFeatures(C(2,0), C(3,0), C(4,0), C(4,2), C(3,2), C(2,2), C(2,4), C(3,4), C(4,4), C(4,6), C(3,6)),
            new[] { C(2,1), C(4,3), C(1,3), C(2,6) },
            // Three alternating ice runs with stone at each hairpin.
            new[] { C(0,0), C(5,0), C(5,2), C(1,2), C(1,4), C(5,4), C(5,6), C(6,6) },
            new[] { C(5,0), C(6,0), C(6,3), C(4,3) },
            new[] { C(0,0), C(0,1), C(4,1) },
            new[] { C(1,2), C(0,2), C(0,5), C(4,5) },
            new[] { C(1,4), C(1,3), C(3,3) },
            new[] { C(5,4), C(6,4), C(6,5) },
            new[] { C(5,6), C(0,6) });

        private static readonly FinaleLayout Eclipse = new FinaleLayout(CampaignPuzzle.Eclipse, 8,
            new MazeFeatures((C(7,1), C(1,7))),
            new[] { C(3,1), C(6,7), C(3,6), C(4,4) },
            // The one-shot portal crosses the outer bend. The northern crystal is beyond lantern range.
            new[] { C(0,0), C(7,0), C(7,7), C(0,7), C(0,2), C(5,2), C(5,5), C(2,5), C(2,4), C(3,4) },
            new[] { C(0,0), C(0,1), C(6,1) },
            new[] { C(0,6), C(6,6), C(6,2) },
            new[] { C(0,3), C(1,3), C(1,5) },
            new[] { C(1,3), C(4,3), C(4,4) });

        private static readonly FinaleLayout Loom = new FinaleLayout(CampaignPuzzle.Loom, 9,
            new MazeFeatures(C(4,4),
                new[] { C(2,0), C(3,0), C(4,0), C(7,2), C(6,2), C(2,4), C(6,4), C(1,6), C(2,6), C(4,8), C(5,8) },
                new[] { C(4,3), C(3,4), C(5,4), C(4,5) }),
            new[] { C(2,1), C(2,2), C(6,6), C(8,7) },
            // Four sand pads surround a wind hub. Each side tower leads back to that same pivot.
            new[] { C(0,0), C(8,0), C(8,2), C(4,2), C(4,6), C(0,6), C(0,8), C(8,8) },
            new[] { C(4,4), C(0,4), C(0,2), C(3,2) },
            new[] { C(4,4), C(8,4), C(8,6), C(5,6) },
            new[] { C(0,0), C(0,1), C(3,1) },
            new[] { C(7,0), C(7,1), C(4,1) },
            new[] { C(1,4), C(1,3), C(3,3) },
            new[] { C(8,4), C(8,3), C(5,3) },
            new[] { C(0,4), C(0,5), C(3,5) },
            new[] { C(7,4), C(7,5), C(5,5) },
            new[] { C(1,8), C(1,7), C(4,7) },
            new[] { C(6,8), C(6,7), C(5,7) },
            new[] { C(6,7), C(8,7) });

        private static readonly FinaleLayout Vault = new FinaleLayout(CampaignPuzzle.Vault, 8,
            MazeFeatures.WithForks(C(2,3), C(6,5)),
            new[] { C(7,2), C(0,6), C(4,3) },
            // Both sun-marked forks offer two equally short paths. The outer galleries reward exploration.
            new[] { C(0,0), C(6,0), C(6,2), C(2,2), C(2,4), C(6,4), C(6,6), C(2,6), C(2,7), C(7,7) },
            new[] { C(6,0), C(7,0), C(7,6) },
            new[] { C(2,2), C(0,2), C(0,7), C(1,7) },
            new[] { C(0,0), C(0,1), C(5,1) },
            new[] { C(2,4), C(1,4), C(1,6) },
            new[] { C(1,4), C(1,3) },
            new[] { C(2,3), C(6,3), C(6,4) },
            new[] { C(6,5), C(2,5), C(2,6) });

        public CampaignPuzzle Puzzle { get; }
        public MazeFeatures Features { get; }
        private readonly int _size;
        private readonly MazeCell[] _crystals;
        private readonly MazeCell[][] _paths;
        private static MazeCell C(int x, int y) => new MazeCell(x, y);

        internal FinaleLayout(CampaignPuzzle puzzle, int size, MazeFeatures features,
            MazeCell[] crystals, params MazeCell[][] paths)
        {
            Puzzle = puzzle;
            Features = features;
            _size = size;
            _crystals = crystals;
            _paths = paths;
        }

        public static LevelData Level(CampaignPuzzle puzzle, bool standalone)
        {
            var layout = puzzle == CampaignPuzzle.Court ? Court :
                puzzle == CampaignPuzzle.Rink ? Rink :
                puzzle == CampaignPuzzle.Crossing ? Crossing :
                puzzle == CampaignPuzzle.Breeze ? Breeze :
                puzzle == CampaignPuzzle.Prism ? Prism :
                puzzle == CampaignPuzzle.Eclipse ? Eclipse :
                puzzle == CampaignPuzzle.Loom ? Loom :
                puzzle == CampaignPuzzle.Vault ? Vault :
                throw new ArgumentException("Unknown finale layout.", nameof(puzzle));
            return layout.Level(standalone);
        }

        internal LevelData Level(bool standalone) => new LevelData
        {
            Finale = this, IsChallenge = standalone, LevelIndex = Puzzle.Index,
            Seed = 21000 + Puzzle.Index, Biome = (BiomeType)Puzzle.Biome, RouteTiming = true,
            Width = _size, Height = _size, CollectibleCount = _crystals.Length
        };

        internal MazeGrid BuildGrid()
        {
            var grid = new MazeGrid(_size, _size);
            grid.SetStart(_paths[0][0]);
            grid.SetEnd(_paths[0][_paths[0].Length - 1]);
            foreach (var path in _paths)
            {
                var cell = path[0];
                for (int i = 1; i < path.Length; i++)
                {
                    int dx = Math.Sign(path[i].X - cell.X), dy = Math.Sign(path[i].Y - cell.Y);
                    if ((dx == 0) == (dy == 0)) throw new InvalidOperationException("Expected an orthogonal corridor.");
                    while (cell != path[i])
                    {
                        var next = C(cell.X + dx, cell.Y + dy);
                        grid.Connect(cell, next);
                        cell = next;
                    }
                }
            }
            return grid;
        }

        internal IReadOnlyList<ICollectible> PlaceCrystals(CollectibleRegistry registry)
        {
            var items = new ICollectible[_crystals.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var data = new CollectibleData(Puzzle.Code + "-" + i, CollectibleType.LightOrb);
                registry.Register(items[i] = new CollectibleInstance(data, _crystals[i]));
            }
            return items;
        }
    }
}
