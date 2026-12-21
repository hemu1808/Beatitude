using System;
using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Gameplay.Level
{
    /// <summary>The designer and the runtime both solve the authored board with its switch and notes.</summary>
    public sealed class GardenReport
    {
        public string Error { get; private set; }
        public bool Valid => Error == null;
        public int Reachable { get; private set; }
        public DifficultyMetrics Difficulty { get; private set; }
        public IReadOnlyList<MazeCell> Direct { get; private set; } = Array.Empty<MazeCell>();
        public IReadOnlyList<MazeCell> Collection { get; private set; } = Array.Empty<MazeCell>();

        private static string Validate(GardenBoard board)
        {
            int n = board.Size;
            if (n < GardenBoard.MinSize || n > GardenBoard.MaxSize || board.Paths?.Length != n * n)
                return "Invalid garden dimensions.";
            if (board.BridgeColumn < 0 || board.BridgeColumn >= n) return "Bridge outside the board.";
            if (!board.OnBank(board.Start) || board.Start / n >= board.River) return "Place the start on the south bank.";
            if (!board.OnBank(board.Exit) || board.Exit / n <= board.River) return "Place the arch on the north bank.";
            if (board.Notes == null || board.Notes.Count < 1 || board.Notes.Count > MazeChallenge.MaxCrystals)
                return $"Place 1 to {MazeChallenge.MaxCrystals} crystals.";
            var occupied = new HashSet<int> { board.Start, board.Exit };
            string Overlap(int id) => $"Overlapping markers at column {id % n + 1}, row {id / n + 1}.";
            if (!occupied.Add(board.Plate)) return Overlap(board.Plate);
            if (board.Switch != -1 || board.GateA != -1 || board.GateB != -1)
            {
                if (!board.OnBank(board.Switch) || board.Switch / n >= board.River)
                    return "Place the wall switch on the south bank.";
                if (!occupied.Add(board.Switch)) return Overlap(board.Switch);
                if (!board.Neighbors(board.GateA, board.GateB)) return "Place a sliding wall between two neighboring cells.";
                if (board.Connected(board.GateA, board.GateB)) return "An open passage overlaps the sliding wall.";
            }
            bool south = false;
            foreach (int id in board.Notes)
            {
                if (!board.OnBank(id)) return "Crystals must be on a bank.";
                if (!occupied.Add(id)) return Overlap(id);
                if (id / n < board.River) south = true;
            }
            if (!south) return "Place at least one crystal south of the bridge.";
            for (int i = 0; i < n * n; i++)
            {
                int flags = board.Paths[i];
                if ((flags & ~3) != 0 || ((flags & 1) != 0 && !board.Neighbors(i, i + 1)) ||
                    ((flags & 2) != 0 && !board.Neighbors(i, i + n)))
                    return "A passage crosses the river or leaves the maze.";
            }
            return null;
        }

        internal static GardenReport Analyze(GardenBoard board)
        {
            var report = new GardenReport { Error = Validate(board) };
            if (!report.Valid) return report;
            Search(board, board.Start, 0, false, report);
            if (report.Direct.Count == 0)
                report.Error = "The arch is unreachable. Check the switch, south crystals and bridge approach.";
            else if (report.Collection.Count == 0)
                report.Error = "A crystal cannot be collected before reaching the arch.";
            else if (report.Reachable != board.Size * (board.Size - 1) + 1)
                report.Error = "Some floor cells are unreachable before the finish. Connect the isolated paths.";
            else
                report.Difficulty = new MazeDifficultyAnalyzer(new MazeSolver()).Analyze(board.BuildGrid(open: true));
            return report;
        }

        /// <summary>Find the next route on a validated layout from a live or preview state.</summary>
        public static IReadOnlyList<MazeCell> Solve(GardenBoard board, MazeCell from,
            int collected, bool switched, bool collectAll)
        {
            if (from.X < 0 || from.Y < 0 || from.X >= board.Size || from.Y >= board.Size ||
                collected < 0 || collected >= 1 << board.Notes.Count) return Array.Empty<MazeCell>();
            var report = new GardenReport();
            Search(board, board.Id(from), collected, switched, report, stopAtFirst: !collectAll);
            return collectAll ? report.Collection : report.Direct;
        }

        // State = cell plus collected notes and the latched switch. No bridge bit is needed.
        // The only entrance is through the gold plate and the bridge stays open permanently.
        // The two animation waits cost time, but neither adds a move to par.
        private static void Search(GardenBoard board, int start, int initial, bool switched,
            GardenReport report, bool stopAtFirst = false)
        {
            int width = board.Size, cells = width * width;
            int latch = 1 << board.Notes.Count, required = board.Switch >= 0 ? latch : 0;
            var pickups = new int[cells];
            for (int i = 0; i < board.Notes.Count; i++)
            {
                int note = board.Notes[i];
                pickups[note] = 1 << i;
                if (note / width < board.River) required |= 1 << i;
            }
            if (board.Switch >= 0) pickups[board.Switch] = latch;
            var parents = new int[cells * latch * 2];
            var reached = new bool[cells];
            var queue = new Queue<int>();
            Visit(start, initial | (switched ? latch : 0), -1);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                int id = current % cells, mask = current / cells;
                if (id == board.Exit)
                {
                    if (report.Direct.Count == 0) report.Direct = Trace(current);
                    if ((mask & (latch - 1)) == latch - 1 && report.Collection.Count == 0)
                        report.Collection = Trace(current);
                    if (stopAtFirst) return;
                    continue;
                }

                Step(id - 1);
                Step(id + 1);
                Step(id + width);
                Step(id - width);

                void Step(int next)
                {
                    bool crossing = id == board.Pivot || next == board.Pivot;
                    if (crossing)
                    {
                        if (Math.Abs(next - id) != width || (mask & required) != required) return;
                    }
                    else if (!board.Connected(id, next) && !((mask & latch) != 0 && board.IsDoor(id, next))) return;
                    Visit(next, mask, current);
                }
            }

            void Visit(int id, int mask, int parent)
            {
                int key = id + cells * (mask | pickups[id]);
                if (parents[key] != 0) return;
                parents[key] = parent < 0 ? -1 : parent + 1;
                if (!reached[id]) { report.Reachable++; reached[id] = true; }
                queue.Enqueue(key);
            }

            List<MazeCell> Trace(int key)
            {
                var path = new List<MazeCell>();
                while (key >= 0)
                {
                    path.Add(board.Cell(key % cells));
                    key = parents[key] - 1;
                }
                path.Reverse();
                return path;
            }
        }
    }
}
