using System;
using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Mechanism positions shared by gameplay and previews. B1 layouts derive their markers from the route.</summary>
    public sealed class MazeFeatures
    {
        private MazeCell[] _forks = Array.Empty<MazeCell>();
        public IReadOnlyList<MazeCell> Forks => _forks;
        internal static MazeFeatures WithForks(params MazeCell[] cells) =>
            new MazeFeatures { _forks = cells };

        public (MazeCell plate, MazeCell wall)? Gate { get; }
        private readonly MazeCell[] _ice = Array.Empty<MazeCell>();
        public IReadOnlyList<MazeCell> IceCells => _ice;
        public MazeCell? Ice => _ice.Length > 0 ? _ice[0] : (MazeCell?)null;
        public (MazeCell entry, MazeCell landing)? Portal { get; }
        public (MazeCell pivot, Direction direction)? Wind { get; }
        private readonly MazeCell[] _sand = Array.Empty<MazeCell>();
        public IReadOnlyList<MazeCell> SandCells => _sand;
        public MazeCell? Sand => _sand.Length > 0 ? _sand[0] : (MazeCell?)null;

        // Presentation only. Shared B1 boards must keep exactly the same pickup and trigger cells.
        public bool HasFloorMarker(MazeCell cell) => cell == Gate?.plate || Array.IndexOf(_forks, cell) >= 0 ||
            Array.IndexOf(_ice, cell) >= 0 ||
            cell == Portal?.entry || cell == Portal?.landing || cell == Wind?.pivot || Array.IndexOf(_sand, cell) >= 0;

        // Authored layouts specify their own mechanisms instead of deriving them from a B1 path.
        internal MazeFeatures(params MazeCell[] ice) => _ice = ice;
        internal MazeFeatures((MazeCell entry, MazeCell landing) portal) => Portal = portal;

        internal MazeFeatures(MazeCell[] forks, MazeCell[] ice, MazeCell[] sand,
            (MazeCell entry, MazeCell landing)? portal, (MazeCell pivot, Direction direction)? wind)
        {
            _forks = forks;
            _ice = ice;
            _sand = sand;
            Portal = portal;
            Wind = wind;
        }

        internal MazeFeatures(MazeCell[] ice, MazeCell[] sand, (MazeCell entry, MazeCell landing)? portal = null)
        {
            _ice = ice;
            _sand = sand;
            Portal = portal;
        }

        internal MazeFeatures(MazeCell pivot, MazeCell[] ice, MazeCell[] sand)
        {
            Wind = (pivot, Direction.North);
            _ice = ice;
            _sand = sand;
        }

        public MazeFeatures(MazeGrid grid, BiomeType biome)
        {
            if (biome == BiomeType.Stone) return;
            var path = new MazeSolver().Solve(grid).GetOrElse(null);
            if (path == null || path.Count < 6) return;
            int middle = path.Count / 2;
            var tile = path[middle];
            switch (biome)
            {
                case BiomeType.Garden:
                    Gate = LevelLoader.GardenGate(grid, path);
                    break;
                case BiomeType.Crystal:
                    _ice = new[] { tile };
                    break;
                case BiomeType.Void:
                    Portal = (tile, path[middle + 2]);
                    break;
                case BiomeType.Cloud:
                    foreach (var edge in grid.GetConnectedNeighbors(tile))
                    {
                        if (edge.neighbor != path[middle + 1]) continue;
                        Wind = (tile, edge.dir);
                        break;
                    }
                    _sand = new[] { path[middle + 2] };
                    break;
            }
        }
    }
}
