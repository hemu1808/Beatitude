using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    /// <summary>Cache the wall segments once. Both UI views project the same maze and coordinates.</summary>
    internal sealed class MazeDiagram
    {
        private readonly int _size;
        private readonly List<(Vector2 from, Vector2 to)> _walls = new List<(Vector2, Vector2)>();
        private readonly (MazeCell plate, MazeCell wall)? _gate;
        private readonly MazeCell _start, _end;
        private float _step;
        private Vector2 _origin;
        private static readonly Color Stone = new Color(.07f,.28f,.27f);
        private static readonly Color Gold = new Color(.88f,.44f,.07f);

        public MazeDiagram(MazeChallenge board)
        {
            var grid = new LevelLoader().BuildMaze(LevelData.FromChallenge(board));
            _size = grid.Width;
            _start = grid.StartCell.GetOrElse(default);
            _end = grid.EndCell.GetOrElse(default);
            if (board.Biome == (int)BiomeType.Garden)
                _gate = LevelLoader.GardenGate(grid, new MazeSolver().Solve(grid).GetOrElse(null));
            foreach (var cell in grid.GetAllCells())
            {
                var p = new Vector2(cell.X, _size - 1 - cell.Y);
                if (!grid.IsConnected(cell, Direction.North) && !GateEdge(cell, new MazeCell(cell.X, cell.Y + 1)))
                    _walls.Add((p, p + Vector2.right));
                if (!grid.IsConnected(cell, Direction.West) && !GateEdge(cell, new MazeCell(cell.X - 1, cell.Y)))
                    _walls.Add((p, p + Vector2.up));
            }
            _walls.Add((new Vector2(_size, 0), new Vector2(_size, _size)));
            _walls.Add((new Vector2(0, _size), new Vector2(_size, _size)));
        }

        private bool GateEdge(MazeCell a, MazeCell b) => _gate.HasValue &&
            ((_gate.Value.plate == a && _gate.Value.wall == b) || (_gate.Value.plate == b && _gate.Value.wall == a));

        public float GateTime(GhostTrack track) =>
            track != null && _gate.HasValue ? track.FirstVisit(_gate.Value.plate) : float.PositiveInfinity;

        private Vector2 Point(float x, float y) => _origin + _step * new Vector2(x + .5f, _size - .5f - y);

        public bool Draw(Painter2D painter, Rect rect, bool opened = false)
        {
            _step = (Mathf.Min(rect.width, rect.height) - 6) / _size;
            if (!(_step > 0)) return false;
            _origin = rect.center - Vector2.one * (_step * _size / 2);
            painter.lineWidth = Mathf.Min(3, _step * .17f);
            painter.strokeColor = Stone;
            painter.BeginPath();
            foreach (var segment in _walls)
            {
                painter.MoveTo(_origin + segment.from * _step);
                painter.LineTo(_origin + segment.to * _step);
            }
            painter.Stroke();
            if (_gate.HasValue && !opened)
            {
                var (plate, wall) = _gate.Value;
                Vector2 a = Point(plate.X, plate.Y), b = Point(wall.X, wall.Y);
                Vector2 half = Vector2.Perpendicular(a - b) * .5f;
                painter.strokeColor = Gold;
                painter.BeginPath();
                painter.MoveTo((a + b) * .5f - half);
                painter.LineTo((a + b) * .5f + half);
                painter.Stroke();
            }
            Dot(painter, Point(_start.X, _start.Y), _step * .29f, new Color(0,.6f,.61f));
            Dot(painter, Point(_end.X, _end.Y), _step * .29f, Gold);
            return true;
        }

        public void Trace(Painter2D painter, GhostTrack track, float seconds, Color color, bool ring)
        {
            // Only the most recent two seconds of ink follow the pearl.
            painter.strokeColor = color;
            painter.lineWidth = Mathf.Max(1.5f, _step * .105f);
            int frame = Mathf.FloorToInt(seconds * GhostTrack.Rate);
            int first = Mathf.Max(0, frame - 24);
            painter.BeginPath();
            var previous = track.At((float)first / GhostTrack.Rate);
            painter.MoveTo(Point(previous.x, previous.y));
            for (int i = first + 1; i <= frame + 1; i++)
            {
                var next = track.At(i > frame ? seconds : (float)i / GhostTrack.Rate);
                var point = Point(next.x, next.y);
                float dx = next.x - previous.x, dy = next.y - previous.y;
                if (dx * dx + dy * dy > 1) painter.MoveTo(point);
                else painter.LineTo(point);
                previous = next;
            }
            painter.Stroke();
            Vector2 position = Point(previous.x, previous.y);
            float radius = _step * (ring ? .39f : .265f);
            Dot(painter, position, radius, color);
            Dot(painter, position, radius * (ring ? .74f : .34f), Color.white);
        }

        private static void Dot(Painter2D painter, Vector2 point, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(point, radius, Angle.Degrees(0), Angle.Degrees(360));
            painter.Fill();
        }
    }
}
