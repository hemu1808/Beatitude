using System;
using System.Collections.Generic;
using System.Linq;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Gameplay.Level
{
    /// <summary>BW1 uses a passage mask and one floor marker per cell. Garden uses BG1.</summary>
    public sealed class WorkshopBoard
    {
        public const string Markers = ".CISFPLW";
        public readonly int Size;
        public BiomeType Biome;
        public readonly int[] Paths;
        public readonly char[] Tiles;

        public WorkshopBoard(int size, BiomeType biome)
        {
            if (size < 5 || size > 12) throw new ArgumentOutOfRangeException(nameof(size));
            Size = size;
            Biome = biome;
            Paths = new int[size * size];
            Tiles = new char[Paths.Length];
            for (int i = 0; i < Paths.Length; i++)
            {
                Tiles[i] = '.';
                Paths[i] = (i % size < size - 1 ? 1 : 0) | (i / size < size - 1 ? 2 : 0);
            }
            Tiles[size - 1] = Tiles[size * (size - 1)] = 'C';
        }

        public string Export() => $"BW1|{(int)Biome}|{Size}|" +
            string.Concat(Paths.Select(i => (char)('0' + i))) + "|" + new string(Tiles);

        public static bool Parse(string text, out WorkshopBoard draft)
        {
            draft = null;
            if (string.IsNullOrEmpty(text) || text.Length > 512) return false;
            var fields = text.Trim().Split('|');
            if (fields.Length != 5 || fields[0] != "BW1" || !int.TryParse(fields[1], out int biome) ||
                biome < 0 || biome > 4 || biome == 1 || !int.TryParse(fields[2], out int size) || size < 5 || size > 12 ||
                fields[3].Length != size * size || fields[4].Length != size * size) return false;
            var board = new WorkshopBoard(size, (BiomeType)biome);
            for (int i = 0; i < board.Paths.Length; i++)
            {
                int mask = fields[3][i] - '0';
                if (mask < 0 || (mask & ~board.Paths[i]) != 0 || !Markers.Contains(fields[4][i])) return false;
                board.Paths[i] = mask;
                board.Tiles[i] = fields[4][i];
            }
            draft = board;
            return true;
        }

        public string Validate(out FinaleLayout layout, out int par)
        {
            layout = null;
            par = 0;
            if (!Parse(Export(), out _)) return "Invalid passage, island or tile.";
            int last = Paths.Length - 1;
            if (Tiles[0] != '.' || Tiles[last] != '.') return "Keep the start and arch clear.";
            MazeCell Cell(int id) => new MazeCell(id % Size, id / Size);
            MazeCell[] Find(char marker) => Enumerable.Range(0, Paths.Length).Where(i => Tiles[i] == marker).Select(Cell).ToArray();
            var crystals = Find('C');
            if (crystals.Length < 1 || crystals.Length > MazeChallenge.MaxCrystals) return "Place one to five crystals.";
            var grid = new MazeGrid(Size, Size);
            grid.SetStart(Cell(0));
            grid.SetEnd(Cell(last));
            var paths = new List<MazeCell[]>();
            void Join(int a, int b)
            {
                grid.Connect(Cell(a), Cell(b));
                paths.Add(new[] { Cell(a), Cell(b) });
            }
            for (int i = 0; i <= last; i++)
            {
                if ((Paths[i] & 1) != 0) Join(i, i + 1);
                if ((Paths[i] & 2) != 0) Join(i, i + Size);
            }
            var route = new MazeSolver().Solve(grid).GetOrElse(null);
            if (route == null) return "Connect the start to the arch.";
            paths.Insert(0, route.ToArray());
            var reached = new HashSet<MazeCell> { Cell(0) };
            var queue = new Queue<MazeCell>(reached);
            while (queue.Count > 0)
                foreach (var edge in grid.GetConnectedNeighbors(queue.Dequeue()))
                    if (reached.Add(edge.neighbor)) queue.Enqueue(edge.neighbor);
            if (reached.Count != Paths.Length) return "Connect every cell to the maze.";
            var forks = Find('F');
            if (forks.Any(c => grid.GetConnectedNeighbors(c).Count < 3)) return "A sun requires a junction.";
            var entries = Find('P');
            var exits = Find('L');
            var hubs = Find('W');
            if (entries.Length != exits.Length || entries.Length > 1) return "Pair one portal with one landing.";
            if (hubs.Length > 1) return "Use one wind hub.";
            (MazeCell entry, MazeCell landing)? portal = entries.Length == 1 ? (entries[0], exits[0]) : null;
            (MazeCell pivot, Direction direction)? wind = hubs.Length == 1 ?
                (hubs[0], grid.GetConnectedNeighbors(hubs[0])[0].dir) : null;
            var features = new MazeFeatures(forks, Find('I'), Find('S'), portal, wind);
            var board = new FinaleLayout(CampaignPuzzle.Workshop((int)Biome), Size, features, crystals, paths.ToArray());
            var items = board.PlaceCrystals(new CollectibleRegistry());
            par = new CrystalRoute(grid, items, portal: portal).FullCollectionMoves;
            if (par <= 0) return "Make every crystal reachable before the arch.";
            layout = board;
            return null;
        }
    }
}
