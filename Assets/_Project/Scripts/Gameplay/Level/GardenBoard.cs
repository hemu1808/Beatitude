using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Editable garden plan. Cells are numbered from the southwest, east first.
    /// Only static passages are stored. The moving wall and bridge own their edges.</summary>
    [Serializable]
    public sealed class GardenBoard
    {
        public const int MinSize = 5, MaxSize = 12;
        public int Size, Start, Exit, BridgeColumn;
        public int Switch = -1, GateA = -1, GateB = -1;
        public List<int> Notes = new List<int>();
        public int[] Paths; // One bit east, two north. Each undirected edge is stored once.

        public int River => Size / 2;
        public int Pivot => River * Size + BridgeColumn;
        public int Plate => Pivot - Size;
        public int Landing => Pivot + Size;

        // Evenly spread the lily for each note across the river, keeping the moving deck clear.
        public (float x, float y) Lily(int index)
        {
            int lane = (2 * index + 1) * (Size - 1) / (2 * Notes.Count);
            int column = lane < BridgeColumn ? lane : lane + 1;
            return (column, River + (index % 2 == 0 ? .185f : -.185f));
        }
        public MazeCell Cell(int id) => new MazeCell(id % Size, id / Size);
        public int Id(MazeCell cell) => cell.Y * Size + cell.X;
        public bool OnBank(int id) => id >= 0 && id < Size * Size && id / Size != River;

        public GardenBoard(int size)
        {
            if (size < MinSize || size > MaxSize) throw new ArgumentOutOfRangeException(nameof(size));
            Size = size;
            BridgeColumn = size / 2;
            Start = BridgeColumn;
            Exit = size * (size - 1) + BridgeColumn;
            Paths = new int[size * size];
        }

        public bool IsDoor(int a, int b) => GateA >= 0 &&
            ((a == GateA && b == GateB) || (b == GateA && a == GateB));

        public bool Neighbors(int a, int b) => OnBank(a) && OnBank(b) &&
            (Math.Abs(a - b) == Size || (Math.Abs(a - b) == 1 && a / Size == b / Size));

        public bool Connected(int a, int b) => Neighbors(a, b) &&
            (Paths[Math.Min(a, b)] & (Math.Abs(a - b) == 1 ? 1 : 2)) != 0;

        public void SetPath(int a, int b, bool open)
        {
            if (!Neighbors(a, b)) throw new ArgumentException("A passage must link neighboring bank cells.");
            int mask = Math.Abs(a - b) == 1 ? 1 : 2;
            int first = Math.Min(a, b);
            if (open) Paths[first] |= mask;
            else Paths[first] &= ~mask;
        }

        public MazeGrid BuildGrid(bool open = false)
        {
            var grid = new MazeGrid(Size, Size);
            grid.SetStart(Start % Size, Start / Size);
            grid.SetEnd(Exit % Size, Exit / Size);
            for (int i = 0; i < Paths.Length; i++)
            {
                if ((Paths[i] & 1) != 0) grid.Connect(Cell(i), Cell(i + 1));
                if ((Paths[i] & 2) != 0) grid.Connect(Cell(i), Cell(i + Size));
            }
            if (open)
            {
                if (GateA >= 0) grid.Connect(Cell(GateA), Cell(GateB));
                grid.Connect(Cell(Plate), Cell(Pivot));
                grid.Connect(Cell(Pivot), Cell(Landing));
            }
            return grid;
        }

        public GardenReport Analyze() => GardenReport.Analyze(this);

        public GardenBoard Copy()
        {
            var copy = (GardenBoard)MemberwiseClone();
            copy.Paths = (int[])Paths.Clone();
            copy.Notes = new List<int>(Notes);
            return copy;
        }

        // BG1 is an unranked layout, separate from generated B1 challenge codes.
        public string Export()
        {
            var report = Analyze();
            if (!report.Valid) throw new InvalidOperationException(report.Error);
            string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
            return string.Join("|", "BG1", Number(Size), Number(Start), Number(Exit), Number(BridgeColumn),
                Number(Switch), Number(GateA), Number(GateB), string.Join(",", Notes.Select(Number)),
                string.Concat(Paths.Select(x => (char)('0' + x))));
        }

        public static bool TryRead(string text, out GardenBoard board, out string error)
        {
            board = null;
            error = "Expected a BG1 garden layout.";
            if (string.IsNullOrWhiteSpace(text) || text.Length > 512) return false;
            var fields = text.Trim().Split('|');
            if (fields.Length != 10 || fields[0] != "BG1") return false;
            int Number(string s) => int.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            try
            {
                int size = Number(fields[1]);
                if (size < MinSize || size > MaxSize || fields[9].Length != size * size) return false;
                var draft = new GardenBoard(size)
                {
                    Start = Number(fields[2]), Exit = Number(fields[3]), BridgeColumn = Number(fields[4]),
                    Switch = Number(fields[5]), GateA = Number(fields[6]), GateB = Number(fields[7]),
                    Notes = fields[8].Split(',').Select(Number).ToList()
                };
                for (int i = 0; i < draft.Paths.Length; i++) draft.Paths[i] = fields[9][i] - '0';
                var report = draft.Analyze();
                if (!report.Valid) { error = report.Error; return false; }
                board = draft;
                error = null;
                return true;
            }
            catch (FormatException) { return false; }
            catch (OverflowException) { return false; }
        }

        private void Row(int y, int left, int right)
        {
            for (int x = left; x < right; x++) SetPath(y * Size + x, y * Size + x + 1, true);
        }

        private void Stairs(int y, params int[] columns)
        {
            foreach (int x in columns) SetPath(y * Size + x, (y + 1) * Size + x, true);
        }

        public static GardenBoard FromPuzzle(CampaignPuzzle puzzle)
        {
            if (puzzle == CampaignPuzzle.Duet) return Duet();
            if (puzzle == CampaignPuzzle.Reeds) return Reeds();
            if (puzzle == CampaignPuzzle.Bells) return Bells();
            throw new ArgumentException("Unknown Garden puzzle.", nameof(puzzle));
        }

        public static GardenBoard Duet()
        {
            var board = new GardenBoard(5) { Notes = new List<int> { 5, 9 } };
            foreach (int y in new[] { 0, 1, 3, 4 }) board.Row(y, 0, 4);
            board.Stairs(0, 0, 2, 4);
            board.Stairs(3, 0, 4);
            return board;
        }

        public static GardenBoard Reeds()
        {
            // One step east activates the switch. The only way north is back through the west gate.
            // The second note introduces an optional detour on the far side of the bridge.
            var board = new GardenBoard(6)
            {
                Exit = 35, Switch = 4, GateA = 1, GateB = 7,
                Notes = new List<int> { 12, 29 }
            };
            foreach (int y in new[] { 0, 2, 4, 5 }) board.Row(y, 0, 5);
            board.Row(1, 0, 2);
            board.Row(1, 3, 5);
            board.Stairs(1, 0, 3, 5);
            board.Stairs(4, 0);
            return board;
        }

        public static GardenBoard Bells()
        {
            // The west switch grants access to the east tower. The north note is a detour.
            var board = new GardenBoard(7)
            {
                BridgeColumn = 4, Exit = 46, Switch = 14, GateA = 4, GateB = 5,
                Notes = new List<int> { 9, 20, 42 }
            };
            board.Row(0, 0, 4);
            board.Row(0, 5, 6);
            board.Row(1, 0, 2);
            board.Row(1, 3, 4);
            board.Row(2, 0, 4);
            board.Row(2, 5, 6);
            board.Stairs(0, 0, 2, 4, 5, 6);
            board.Stairs(1, 0, 3, 6);
            board.Row(4, 0, 6);
            board.Row(5, 0, 2);
            board.Row(5, 3, 6);
            board.Row(6, 0, 6);
            board.Stairs(4, 0, 3, 6);
            board.Stairs(5, 2, 6);
            return board;
        }
    }
}
