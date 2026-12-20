using System;
using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.Collectibles
{
    /// <summary>
    /// A shortest legal route through the remaining B1 crystals. Build the table once per
    /// board, then look up individual steps as the player rolls, turns back or takes a portal.
    /// </summary>
    public sealed class CrystalRoute
    {
        private readonly int _width, _height, _cells, _nodes;
        private readonly int[] _next;
        private readonly IReadOnlyList<ICollectible> _items;
        private readonly int[] _pickup;
        private readonly MazeCell? _trigger;

        /// <summary>Moves from the original start through all pickups to the exit, or -1 if unreachable.</summary>
        public int FullCollectionMoves { get; }

        public CrystalRoute(MazeGrid grid, IReadOnlyList<ICollectible> items,
            (MazeCell plate, MazeCell wall)? gate = null,
            (MazeCell entry, MazeCell landing)? portal = null)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (items.Count > MazeChallenge.MaxCrystals) throw new ArgumentOutOfRangeException(nameof(items));
            if (gate.HasValue && portal.HasValue)
                throw new ArgumentException("A B1 board has at most one gate or portal.");
            if (grid.EndCell.IsNone) throw new ArgumentException("The board has no exit.", nameof(grid));

            _width = grid.Width;
            _height = grid.Height;
            _cells = grid.CellCount;
            _trigger = gate?.plate ?? portal?.entry;
            _nodes = _trigger.HasValue ? _cells * 2 : _cells;
            _items = items;
            _pickup = new int[_cells];
            for (int i = 0; i < items.Count; i++) _pickup[Id(items[i].Cell)] = 1 << i;
            _next = new int[checked(_nodes * (1 << items.Count))];
            Array.Fill(_next, -1);
            int start = grid.StartCell.IsNone ? -1 : Id(grid.StartCell.GetOrElse(default)) +
                ((1 << items.Count) - 1) * _nodes;
            FullCollectionMoves = Solve(IncomingSteps(grid, gate, portal), Id(grid.EndCell.GetOrElse(default)), start);
        }

        private List<(int from, int aim, int pickups)>[] IncomingSteps(MazeGrid grid,
            (MazeCell plate, MazeCell wall)? gate, (MazeCell entry, MazeCell landing)? portal)
        {
            // The second copy of the grid represents an open gate or a spent portal.
            // A step stores both the cell to aim for and everything collected on arrival.
            var incoming = new List<(int from, int aim, int pickups)>[_nodes];
            var exit = grid.EndCell.GetOrElse(default);
            for (int from = 0; from < _nodes; from++)
            {
                var cell = Cell(from % _cells);
                bool used = from >= _cells;
                if (cell == exit || (!used && cell == _trigger)) continue;
                foreach (var direction in DirectionExtensions.All())
                {
                    var delta = direction.ToVector();
                    var aim = new MazeCell(cell.X + delta.X, cell.Y + delta.Y);
                    if (!grid.IsInBounds(aim.X, aim.Y)) continue;
                    // The live grid might already have opened the gate.
                    bool door = gate.HasValue &&
                        ((cell == gate.Value.plate && aim == gate.Value.wall) ||
                         (cell == gate.Value.wall && aim == gate.Value.plate));
                    bool open = door ? used : grid.IsConnected(cell, aim);
                    if (!open) continue;
                    bool activate = !used && aim == _trigger;
                    var destination = activate && portal.HasValue ? portal.Value.landing : aim;
                    int to = Id(destination) + (used || activate ? _cells : 0);
                    int pickups = _pickup[Id(aim)] | _pickup[Id(destination)];
                    (incoming[to] ??= new List<(int, int, int)>()).Add((from, Id(aim), pickups));
                }
            }
            return incoming;
        }

        private int Solve(List<(int from, int aim, int pickups)>[] incoming, int exit, int start)
        {
            // Reverse breadth-first search. Only the exit with no crystals left is a finish.
            var queue = new Queue<int>();
            for (int goal = exit; goal < _nodes; goal += _cells)
            {
                _next[goal] = exit;
                queue.Enqueue(goal);
            }
            // Count breadth-first layers without allocating a distance table for every pickup mask.
            int distance = -1, inLayer = 0, par = -1;
            while (queue.Count > 0)
            {
                if (inLayer == 0)
                {
                    distance++;
                    inLayer = queue.Count;
                }
                inLayer--;
                int state = queue.Dequeue();
                if (state == start) par = distance;
                int remaining = state / _nodes;
                var edges = incoming[state % _nodes];
                if (edges == null) continue;
                foreach (var (from, aim, pickups) in edges)
                {
                    if ((remaining & pickups) != 0) continue;
                    // Any subset of the pickups on this step may have been taken earlier.
                    // A portal can collect two, one at each end.
                    for (int restore = pickups; ; restore = (restore - 1) & pickups)
                    {
                        int before = (remaining | restore) * _nodes + from;
                        if (_next[before] < 0)
                        {
                            _next[before] = aim;
                            queue.Enqueue(before);
                        }
                        if (restore == 0) break;
                    }
                }
            }
            return par;
        }

        private int Id(MazeCell cell) => cell.Y * _width + cell.X;
        private MazeCell Cell(int id) => new MazeCell(id % _width, id / _width);

        /// <summary>Bit i is set when crystal i in the original list still needs collecting.</summary>
        public MazeCell? Next(MazeCell from, int remaining, bool activated)
        {
            if ((uint)from.X >= _width || (uint)from.Y >= _height || (uint)remaining >= (1 << _items.Count))
                return null;
            int node = Id(from) + (activated && _nodes > _cells ? _cells : 0);
            int aim = _next[remaining * _nodes + node];
            return aim < 0 ? (MazeCell?)null : Cell(aim);
        }

        /// <summary>Stop the dots at a pickup or trigger, so a return leg never obscures the approach.</summary>
        public void Hint(MazeCell from, bool activated, List<MazeCell> path)
        {
            int remaining = 0;
            for (int i = 0; i < _items.Count; i++)
                if (!_items[i].IsCollected) remaining |= 1 << i;

            path.Clear();
            path.Add(from);
            while (path.Count <= LanternField.Reach)
            {
                var next = Next(from, remaining, activated);
                if (!next.HasValue || next.Value == from) break;
                from = next.Value;
                path.Add(from);
                if ((!activated && from == _trigger) || (_pickup[Id(from)] & remaining) != 0) break;
            }
        }
    }
}
