using System.IO;
using Beatitude.Gameplay.Level;
using UnityEditor;
using UnityEngine;

namespace Beatitude.EditorTools
{
    public sealed class IslandDesigner : EditorWindow
    {
        private const string Workshop = "Assets/_Project/Resources/Sanctuary/Workshop.txt";
        private static readonly string[] Tools = { "East wall", "North wall", "Clear", "Crystal", "Ice",
            "Sand", "Sun fork", "Portal", "Landing", "Wind" };

        [SerializeField] private string _text;
        private string _loaded, _error, _notice;
        private int _tool, _par, _size = 7;
        private WorkshopBoard _board;
        private Vector2 _scroll;

        [MenuItem("Beatitude/Maze Designer/Stone, Crystal, Void and Cloud")]
        public static void Open() => GetWindow<IslandDesigner>("Island Designer").Show();

        private void OnEnable()
        {
            _text ??= new WorkshopBoard(_size, BiomeType.Stone).Export();
            Undo.undoRedoPerformed += Repaint;
        }

        private void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        private void Change(string text)
        {
            Undo.RecordObject(this, "Edit island maze");
            _text = text;
            _notice = null;
            EditorUtility.SetDirty(this);
            Repaint();
            GUIUtility.ExitGUI();
        }

        private void OnGUI()
        {
            if (_board == null || _text != _loaded)
            {
                if (!WorkshopBoard.Parse(_text, out _board)) return;
                _loaded = _text;
                _error = _board.Validate(out _, out _par);
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("Island maze", EditorStyles.boldLabel);
            var biome = (BiomeType)EditorGUILayout.EnumPopup("Island", _board.Biome);
            if (biome == BiomeType.Garden) GardenDesigner.Open();
            else if (biome != _board.Biome)
            {
                _board.Biome = biome;
                Change(_board.Export());
            }
            _size = EditorGUILayout.IntSlider("New board size", _size, 5, 12);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("New grid")) Change(new WorkshopBoard(_size, _board.Biome).Export());
            if (GUILayout.Button("Import")) Import();
            if (GUILayout.Button("Garden editor")) GardenDesigner.Open();
            EditorGUILayout.EndHorizontal();
            _tool = GUILayout.SelectionGrid(_tool, Tools, 5);
            EditorGUILayout.HelpBox("Click a cell to toggle its north or east wall, or paint a floor tile. " +
                "The start is southwest and the arch northeast. Use Undo to revert changes.", MessageType.Info);
            int n = _board.Size;
            const int step = 38;
            var bounds = GUILayoutUtility.GetRect(n * step, n * step);
            for (int i = 0; i < n * n; i++)
            {
                int x = i % n, y = i / n;
                var rect = new Rect(bounds.x + step * x, bounds.y + step * (n - 1 - y), step, step);
                int mask = _board.Paths[i];
                string tile = i == 0 ? "Start" : i == n * n - 1 ? "Exit" : _board.Tiles[i].ToString();
                if (GUI.Button(rect, tile))
                {
                    if (_tool == 0 && x < n - 1) _board.Paths[i] ^= 1;
                    if (_tool == 1 && y < n - 1) _board.Paths[i] ^= 2;
                    if (_tool >= 2 && i > 0 && i < n * n - 1) _board.Tiles[i] = WorkshopBoard.Markers[_tool - 2];
                    Change(_board.Export());
                }
                if ((mask & 1) == 0) EditorGUI.DrawRect(new Rect(rect.xMax - 3, rect.y, 3, step), Color.black);
                if ((mask & 2) == 0) EditorGUI.DrawRect(new Rect(rect.x, rect.y, step, 3), Color.black);
            }
            EditorGUILayout.HelpBox(_error ?? $"Full collection par {_par}", _error == null ? MessageType.Info : MessageType.Warning);
            using (new EditorGUI.DisabledScope(_error != null))
            {
                if (GUILayout.Button("Export")) Save(EditorUtility.SaveFilePanel("Export island", "", "Island", "txt"));
                if (GUILayout.Button("Add to Challenges") && (!File.Exists(Workshop) ||
                    EditorUtility.DisplayDialog("Replace Workshop?", "Replace the current workshop board?", "Replace", "Cancel")))
                    Save(Workshop);
            }
            if (_notice != null) EditorGUILayout.HelpBox(_notice, MessageType.Info);
            EditorGUILayout.EndScrollView();
        }

        private void Save(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                File.WriteAllText(path, _text);
                AssetDatabase.Refresh();
                _notice = "Saved " + Path.GetFileName(path);
            }
            catch (System.Exception ex) { _notice = ex.Message; }
        }

        private void Import()
        {
            string path = EditorUtility.OpenFilePanel("Open island", Application.dataPath, "txt");
            if (string.IsNullOrEmpty(path)) return;
            string text;
            try { text = File.ReadAllText(path); }
            catch (System.Exception ex) { _notice = ex.Message; return; }
            if (WorkshopBoard.Parse(text, out var draft)) Change(draft.Export());
            else _notice = "Invalid BW1 board. Open BG1 files in the Garden editor.";
        }
    }
}
