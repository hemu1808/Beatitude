using System.Collections.Generic;
using Beatitude.Core.Collectibles;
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
        private readonly MazeFeatures _features;
        private readonly MazeGrid _grid;
        private readonly IReadOnlyList<ICollectible> _crystals;
        private readonly MazeCell _start, _end;
        private float _step;
        private Vector2 _origin;
        private static readonly Color Stone = new Color(.07f,.28f,.27f);
        private static readonly Color Gold = new Color(.88f,.44f,.07f);

        public MazeDiagram(MazeChallenge board, bool showCrystals = false)
        {
            var loader = new LevelLoader();
            var level = LevelData.FromChallenge(board);
            var grid = _grid = loader.BuildMaze(level);
            _features = new MazeFeatures(grid, level.Biome);
            if (showCrystals) _crystals = loader.PlaceCrystals(grid, level, new CollectibleRegistry(), _features);
            _size = grid.Width;
            _start = grid.StartCell.GetOrElse(default);
            _end = grid.EndCell.GetOrElse(default);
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

        public ReplayCoach Analyze(GhostTrack run, GhostTrack comparison) =>
            new ReplayCoach(new MazeSolver().Solve(_grid).GetOrElse(null), run, comparison);

        public void MarkSection(Painter2D painter, ReplayCoach.Section section)
        {
            painter.lineWidth = Mathf.Max(1.5f, _step * .075f);
            void Ring(MazeCell cell, Color color)
            {
                painter.BeginPath();
                painter.Arc(Point(cell.X, cell.Y), _step * .39f, Angle.Degrees(0), Angle.Degrees(360));
                painter.strokeColor = color;
                painter.Stroke();
            }
            Ring(section.From, Stone);
            Ring(section.To, Gold);
        }

        private bool GateEdge(MazeCell a, MazeCell b)
        {
            if (!_features.Gate.HasValue) return false;
            var (plate, wall) = _features.Gate.Value;
            return (plate == a && wall == b) || (plate == b && wall == a);
        }

        public float GateTime(GhostTrack track) =>
            track != null && _features.Gate.HasValue ? track.FirstVisit(_features.Gate.Value.plate) : float.PositiveInfinity;

        public float LandingTime(GhostTrack track) =>
            track != null && _features.Portal.HasValue ? track.FirstVisit(_features.Portal.Value.landing) : float.PositiveInfinity;

        private Vector2 Point(float x, float y) => _origin + _step * new Vector2(x + .5f, _size - .5f - y);

        public bool Draw(Painter2D painter, Rect rect, bool opened = false, bool jumped = false)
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
            if (_features.Gate.HasValue && !opened)
            {
                var (plate, wall) = _features.Gate.Value;
                Vector2 a = Point(plate.X, plate.Y), b = Point(wall.X, wall.Y);
                Vector2 half = Vector2.Perpendicular(a - b) * .5f;
                painter.strokeColor = Gold;
                painter.BeginPath();
                painter.MoveTo((a + b) * .5f - half);
                painter.LineTo((a + b) * .5f + half);
                painter.Stroke();
                Diamond(painter, plate, Gold);
            }
            if (_features.Portal.HasValue && !jumped)
            {
                var (entry, landing) = _features.Portal.Value;
                var violet = new Color(.49f, .25f, .73f);
                Diamond(painter, entry, violet);
                Diamond(painter, landing, violet);
                Dot(painter, Point(landing.X, landing.Y), _step * .13f, Color.white);
            }
            if (_features.Ice is MazeCell ice) Diamond(painter, ice, new Color(.14f,.55f,.93f));
            if (_features.Wind.HasValue) Diamond(painter, _features.Wind.Value.pivot, new Color(.02f,.54f,.55f));
            if (_features.Sand is MazeCell sand) Diamond(painter, sand, Gold);
            if (_crystals != null)
            {
                foreach (var item in _crystals)
                {
                    bool marked = _features.HasFloorMarker(item.Cell);
                    float inset = marked ? .30f : 0f;
                    var p = Point(item.Cell.X + inset, item.Cell.Y + inset);
                    Dot(painter, p, _step * (marked ? .15f : .19f), Color.white);
                    Dot(painter, p, _step * (marked ? .105f : .13f), Gold);
                }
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

        private void Diamond(Painter2D painter, MazeCell cell, Color color)
        {
            var p = Point(cell.X, cell.Y);
            float r = _step * .35f;
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(p + Vector2.up * r);
            painter.LineTo(p + Vector2.right * r);
            painter.LineTo(p + Vector2.down * r);
            painter.LineTo(p + Vector2.left * r);
            painter.ClosePath();
            painter.Fill();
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
