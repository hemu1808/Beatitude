using System;
using System.Collections.Generic;
using System.IO;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using UnityEditor;
using UnityEngine;

namespace Beatitude.EditorTools
{
    /// <summary>Garden layout editor. All changes are local until the designer explicitly exports a file.</summary>
    public sealed class GardenDesigner : EditorWindow
    {
        private enum Brush { Passage, Start, Arch, Crystal, Switch, Wall, Bridge }
        private static readonly string[] Brushes = { "Passage", "Start", "Arch", "Crystal", "Switch", "Wall", "Bridge" };
        private static readonly string[] Guides =
        {
            "Select two neighboring cells to open or close a passage. Escape cancels the first cell.",
            "Select the starting tile on the south bank.",
            "Place the arch on the north bank. Entering it ends the run.",
            "Toggle a crystal. South crystals arm the bridge. North crystals are optional.",
            "Choose a blue switch on the south bank. It lowers the sliding wall and powers the bridge.",
            "Select two neighboring cells for the sliding wall. An existing passage will close.",
            "Choose the crossing column. Its gold plate sits one tile south of the river."
        };
        private static readonly string[] Routes = { "Layout", "Direct", "All crystals" };
        private const string Workshop = "Assets/_Project/Resources/Sanctuary/Workshop.txt";
        private static readonly Color Ink = new Color(.065f, .15f, .19f);
        private static readonly Color Tile = new Color(.95f, .91f, .81f);
        private static readonly Color Water = new Color(.10f, .42f, .49f);
        private static readonly Color Gold = new Color(1f, .71f, .23f);
        private static readonly Color Teal = new Color(.16f, .76f, .70f);
        private static readonly Color Blue = new Color(.33f, .79f, 1f);

        [SerializeField] private GardenBoard _draft;
        [SerializeField] private int _size = 7;
        private GardenReport _report;
        private Brush _brush;
        private int _first = -1, _mode, _step;
        private Vector2 _scroll;
        private string _notice;
        private GUIStyle _stamp;

        [MenuItem("Beatitude/Maze Designer/Garden")]
        public static void Open()
        {
            var window = GetWindow<GardenDesigner>("Maze Designer");
            window.minSize = new Vector2(880, 550);
            window.Show();
        }

        private void OnEnable()
        {
            if (_draft?.Paths == null || _draft.Size < GardenBoard.MinSize || _draft.Size > GardenBoard.MaxSize)
                _draft = GardenBoard.Bells();
            Undo.undoRedoPerformed += Refresh;
            Refresh();
        }

        private void OnDisable() => Undo.undoRedoPerformed -= Refresh;

        private void Refresh()
        {
            _report = _draft.Analyze();
            _first = -1;
            _step = 0;
            _notice = null;
            Repaint();
        }

        private void Change(string action, Action edit)
        {
            Undo.RecordObject(this, action);
            edit();
            EditorUtility.SetDirty(this);
            Refresh();
        }

        private void OnGUI()
        {
            if (_draft == null || _report == null) return;
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                _first = -1;
                Event.current.Use();
            }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Garden Duet", EditorStyles.toolbarButton)) Change("Load Duet", () => _draft = GardenBoard.Duet());
                if (GUILayout.Button("Reed Court", EditorStyles.toolbarButton)) Change("Load Reed Court", () => _draft = GardenBoard.Reeds());
                if (GUILayout.Button("Bell Garden", EditorStyles.toolbarButton)) Change("Load Bell Garden", () => _draft = GardenBoard.Bells());
                GUILayout.Space(12);
                _size = EditorGUILayout.IntSlider(_size, GardenBoard.MinSize, GardenBoard.MaxSize, GUILayout.Width(132));
                if (GUILayout.Button("New blank", EditorStyles.toolbarButton)) Change("New garden", () => _draft = new GardenBoard(_size));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Open...", EditorStyles.toolbarButton)) Import();
                using (new EditorGUI.DisabledScope(!_report.Valid))
                {
                    if (GUILayout.Button("Export...", EditorStyles.toolbarButton)) Save(false);
                    if (GUILayout.Button("Add to Challenges", EditorStyles.toolbarButton)) Save(true);
                }
            }

            GUILayout.Space(10);
            var brush = (Brush)GUILayout.Toolbar((int)_brush, Brushes, GUILayout.Height(25));
            if (brush != _brush) { _first = -1; _brush = brush; _notice = null; }
            GUILayout.Space(8);
            // The inspector must participate in both Layout and Repaint, before GUILayout has measured the canvas.
            var area = new Rect(0, 66, position.width, position.height - 66);
            float side = Mathf.Floor(Mathf.Min(area.width - 312, area.height - 42));
            if (side < 100) return;
            var canvas = new Rect(area.x + (area.width - 284 - side) * .5f, area.y + 12, side, side);
            var route = _mode == 1 ? _report.Direct : _mode == 2 ? _report.Collection : null;
            DrawBoard(canvas, route);
            GUI.Label(new Rect(canvas.x, canvas.yMax + 3, canvas.width, 22),
                $"{_draft.Size} x {_draft.Size}     South bank at bottom     S  Start       E  Arch       *  Crystal", EditorStyles.centeredGreyMiniLabel);
            GUILayout.BeginArea(new Rect(area.xMax - 278, area.y, 264, area.height - 5));
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            Inspector(route);
            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void Inspector(IReadOnlyList<MazeCell> route)
        {
            GUILayout.Label("GARDEN   /   " + _brush.ToString().ToUpperInvariant(), EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(Guides[(int)_brush], MessageType.None);
            if (_first >= 0) GUILayout.Label($"First cell    {_draft.Cell(_first)}");
            if (_draft.Switch >= 0 || _draft.GateA >= 0)
            {
                if (GUILayout.Button("Remove wall and switch"))
                    Change("Remove wall and switch", () => _draft.Switch = _draft.GateA = _draft.GateB = -1);
            }
            GUILayout.Space(10);
            GUILayout.Label("Route analysis", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Reachable floor", $"{_report.Reachable} / {_draft.Size * (_draft.Size - 1) + 1}");
            EditorGUILayout.LabelField("Direct par", Length(_report.Direct));
            EditorGUILayout.LabelField("Collection par", Length(_report.Collection));
            if (_report.Valid)
            {
                EditorGUILayout.LabelField("Open layout difficulty", _report.Difficulty.NormalizedScore.ToString("P0"));
                EditorGUILayout.LabelField("Junctions", _report.Difficulty.JunctionCount.ToString());
                EditorGUILayout.LabelField("Deepest branch", _report.Difficulty.LongestDeadEndDepth.ToString());
            }
            EditorGUILayout.HelpBox(_report.Error ?? "All floor cells and objectives are reachable.",
                _report.Valid ? MessageType.Info : MessageType.Error);
            GUILayout.Space(8);
            int next = GUILayout.Toolbar(_mode, Routes);
            if (next != _mode) { _mode = next; _step = 0; Repaint(); }
            if (route != null && route.Count > 1)
            {
                _step = EditorGUILayout.IntSlider(_step, 0, route.Count - 1);
                GUILayout.Label($"Move {_step} of {route.Count - 1}     Cell {route[_step]}");
            }
            GUILayout.Space(8);
            GUILayout.Label("P   Wall switch       G   Bridge plate", EditorStyles.miniBoldLabel);
            GUILayout.Label("B   Bridge pivot      Blue bar   Sliding wall", EditorStyles.miniBoldLabel);
            EditorGUILayout.HelpBox("Add to Challenges writes a Workshop board into Resources. Open Challenges in the next play session to test it.", MessageType.None);
            if (!string.IsNullOrEmpty(_notice)) EditorGUILayout.HelpBox(_notice, MessageType.None);
        }

        private static string Length(IReadOnlyList<MazeCell> path) => path.Count == 0 ? "No route" : (path.Count - 1) + " moves";

        private void DrawBoard(Rect area, IReadOnlyList<MazeCell> route)
        {
            int n = _draft.Size;
            float s = area.width / n, border = Mathf.Max(2, s * .055f);
            Vector2 Center(int id) => area.position + new Vector2(id % n + .5f, n - id / n - .5f) * s;
            var evt = Event.current;
            if (evt.type == EventType.MouseDown && evt.button == 0 && area.Contains(evt.mousePosition))
            {
                var local = (evt.mousePosition - area.position) / s;
                Paint((n - 1 - (int)local.y) * n + (int)local.x);
                evt.Use();
                return;
            }
            if (evt.type != EventType.Repaint) return;
            EditorGUI.DrawRect(area, Ink);
            _stamp ??= new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
            _stamp.fontSize = Mathf.Clamp(Mathf.RoundToInt(s * .32f), 11, 24);
            for (int id = 0; id < n * n; id++)
            {
                bool water = id / n == _draft.River;
                Color color = water ? Water : Tile;
                if (id == _draft.Switch) color = Blue;
                if (id == _draft.Plate || id == _draft.Exit) color = Gold;
                if (id == _draft.Start) color = Teal;
                if (id == _first) color = Color.white;
                var p = Center(id);
                var r = new Rect(p.x - s / 2, p.y - s / 2, s, s);
                if (water) EditorGUI.DrawRect(r, color);
                else EditorGUI.DrawRect(new Rect(r.x + border, r.y + border, s - 2 * border, s - 2 * border), color);
                if (_draft.Connected(id, id + 1))
                    EditorGUI.DrawRect(new Rect(r.xMax - border - 1, r.y + border, border * 2 + 2, s - border * 2), Tile);
                if (_draft.Connected(id, id + n))
                    EditorGUI.DrawRect(new Rect(r.x + border, r.y - border - 1, s - border * 2, border * 2 + 2), Tile);
            }
            if (_draft.GateA >= 0)
            {
                var a = Center(_draft.GateA);
                var b = Center(_draft.GateB);
                Vector2 bar = a.x == b.x ? new Vector2(s * .92f, border * 2) : new Vector2(border * 2, s * .92f);
                EditorGUI.DrawRect(new Rect((a + b - bar) * .5f, bar), Blue);
            }
            if (route != null)
            {
                for (int i = 1; i < route.Count; i++)
                {
                    var a = Center(_draft.Id(route[i - 1]));
                    var b = Center(_draft.Id(route[i]));
                    float w = Mathf.Max(3, s * .08f);
                    EditorGUI.DrawRect(new Rect(Mathf.Min(a.x, b.x) - w / 2, Mathf.Min(a.y, b.y) - w / 2,
                        Mathf.Abs(a.x - b.x) + w, Mathf.Abs(a.y - b.y) + w), i <= _step ? Gold : Teal);
                }
                if (_step < route.Count)
                {
                    var p = Center(_draft.Id(route[_step]));
                    var dot = Vector2.one * (s * .56f);
                    EditorGUI.DrawRect(new Rect(p - dot / 2, dot), Ink);
                }
            }
            for (int id = 0; id < n * n; id++)
            {
                string label = id == _draft.Start ? "S" : id == _draft.Exit ? "E" :
                    id == _draft.Pivot ? "B" : id == _draft.Plate ? "G" : id == _draft.Switch ? "P" : "";
                if (_draft.Notes.Contains(id)) label += "*";
                if (route != null && _step < route.Count && id == _draft.Id(route[_step]))
                {
                    if (label == "") label = "+";
                    _stamp.normal.textColor = Color.white;
                }
                else _stamp.normal.textColor = id == _draft.Pivot ? Color.white : Ink;
                if (label != "") GUI.Label(new Rect(Center(id) - Vector2.one * s / 2, Vector2.one * s), label, _stamp);
            }
        }

        private void Paint(int id)
        {
            if (_brush == Brush.Bridge)
            {
                Change("Move bridge", () => _draft.BridgeColumn = id % _draft.Size);
                return;
            }
            if (!_draft.OnBank(id)) { _notice = "Use Bridge to edit the river."; Repaint(); return; }
            if (_brush == Brush.Passage || _brush == Brush.Wall)
            {
                if (_first < 0) { _first = id; _notice = null; Repaint(); return; }
                int a = _first;
                _first = -1;
                if (!_draft.Neighbors(a, id)) { _notice = "Pick two adjacent cells."; Repaint(); return; }
                if (_brush == Brush.Wall)
                {
                    Change("Place sliding wall", () =>
                    {
                        _draft.SetPath(a, id, false);
                        _draft.GateA = a;
                        _draft.GateB = id;
                    });
                }
                else Change("Toggle passage", () => _draft.SetPath(a, id, !_draft.Connected(a, id)));
                return;
            }
            Change("Place " + _brush, () =>
            {
                switch (_brush)
                {
                    case Brush.Start: _draft.Start = id; break;
                    case Brush.Arch: _draft.Exit = id; break;
                    case Brush.Switch: _draft.Switch = id; break;
                    case Brush.Crystal:
                        if (!_draft.Notes.Remove(id)) _draft.Notes.Add(id);
                        break;
                }
            });
        }

        private void Import()
        {
            var path = EditorUtility.OpenFilePanel("Open a garden", Application.dataPath, "txt");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (new FileInfo(path).Length > 2048) { _notice = "Garden file too large."; return; }
                if (GardenBoard.TryRead(File.ReadAllText(path), out var board, out var error))
                    Change("Import garden", () => _draft = board);
                else _notice = error;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { _notice = e.Message; }
        }

        private void Save(bool play)
        {
            var path = play ? Workshop : EditorUtility.SaveFilePanel("Export a garden", "", "Garden", "txt");
            if (string.IsNullOrEmpty(path)) return;
            if (!path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) { _notice = "Use a .txt file."; return; }
            if (play && File.Exists(path) && !EditorUtility.DisplayDialog("Replace Workshop?",
                "The previous Workshop layout will be replaced.", "Replace", "Cancel")) return;
            try
            {
                File.WriteAllText(path, _draft.Export() + Environment.NewLine);
                AssetDatabase.Refresh();
                _notice = "Saved " + Path.GetFileName(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            {
                _notice = e.Message;
            }
        }
    }
}
