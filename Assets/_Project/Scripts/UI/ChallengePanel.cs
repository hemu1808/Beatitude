using System;
using System.Linq;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    /// <summary>Build, inspect and replay a maze locally. Only a deliberate Copy writes to the clipboard.</summary>
    internal sealed class ChallengePanel
    {
        // Fixed examples double as compatibility fixtures for the B1 format.
        private static readonly string[] Samples =
        {
            "B1-0000-7T80-5K", "B1-0002-5P19-EJ", "B1-000D-RWJD-M4", "B1-1GH1-Y9BD-3Z", "B1-0006-1DMH-R0"
        };
        private readonly VisualElement _root;
        private readonly TextField _input;
        private readonly VisualElement _preview;
        private readonly MazeRace _race;
        private readonly string[] _chapters;
        private readonly System.Random _random = new System.Random();
        private MazeChallenge _choice;
        public MazeChallenge Choice => _choice;
        private MazeDiagram _diagram;

        public ChallengePanel(VisualElement root, MazeRace race, string[] chapters,
            Action<MazeChallenge> start, Action back)
        {
            _root = root;
            _race = race;
            _chapters = chapters;
            _input = root.Q<TextField>("challenge-code");
            _preview = root.Q("maze-preview");
            _preview.generateVisualContent += DrawPreview;
            _input.RegisterValueChangedCallback(change => Preview(change.newValue));
            root.Q<Button>("close-challenges").clicked += back;
            root.Q<Button>("play-challenge").clicked += () =>
            {
                if (_choice != null) start(_choice);
            };
            root.Q<Button>("copy-challenge").clicked += () =>
            {
                if (_choice == null) return;
                GUIUtility.systemCopyBuffer = _choice.Code;
                root.Q<Label>("code-message").text = "Code copied. It shares only the maze.";
            };
            root.Q<Button>("cycle-biome").clicked += () =>
            {
                if (_choice != null)
                    Choose(new MazeChallenge(_choice.Seed, (_choice.Biome + 1) % 5, _choice.Size, _choice.Crystals));
            };
            root.Q<Button>("cycle-size").clicked += () =>
            {
                if (_choice == null) return;
                int size = _choice.Size == 12 ? 5 : _choice.Size + 1;
                Choose(new MazeChallenge(_choice.Seed, _choice.Biome, size, CrystalCount(size)));
            };
            root.Q<Button>("shuffle").clicked += Shuffle;
            foreach (string code in Samples)
                if (MazeChallenge.TryParse(code, out var maze))
                    AddChoice(root.Q("sample-mazes"), maze, maze.Code);
        }

        private static int CrystalCount(int size) => size < 7 ? 2 : size < 10 ? 3 : 5;

        private void Shuffle()
        {
            int size = _choice?.Size ?? 7;
            Choose(new MazeChallenge(_random.Next(), _choice?.Biome ?? 0, size, CrystalCount(size)));
        }

        private void AddChoice(VisualElement list, MazeChallenge maze, string detail)
        {
            var button = new Button(() => Choose(maze))
            {
                text = $"{_chapters[maze.Biome]}   ·   {maze.Size}×{maze.Size}   ·   {detail}"
            };
            button.AddToClassList("recent-run");
            list.Add(button);
        }

        public void Open()
        {
            var list = _root.Q("recent-mazes");
            list.Clear();
            _root.Q<Label>("recent-title").EnableInClassList("hidden", _race.Recent.Count == 0);
            foreach (var entry in _race.Recent)
            {
                if (!MazeChallenge.TryParse(entry.Code, out var maze)) continue;
                AddChoice(list, maze, $"{entry.Seconds:0.00} s");
            }
            if (_race.Recent.Count > 0 && MazeChallenge.TryParse(_race.Recent[0].Code, out var recent))
                Choose(recent);
            else if (_choice != null) Choose(_choice);
            else if (MazeChallenge.TryParse(Samples[3], out var featured)) Choose(featured);
            else Shuffle();
        }

        private void Choose(MazeChallenge choice)
        {
            _input.SetValueWithoutNotify(choice.Code);
            Preview(choice.Code);
            _root.Q<ScrollView>("challenge-scroll").scrollOffset = Vector2.zero;
        }

        private void Preview(string text)
        {
            bool valid = MazeChallenge.TryParse(text, out _choice);
            var message = _root.Q<Label>("code-message");
            message.EnableInClassList("invalid", !valid);
            _root.Q<Button>("play-challenge").SetEnabled(valid);
            _root.Q<Button>("copy-challenge").SetEnabled(valid);
            _root.Q<Button>("cycle-size").SetEnabled(valid);
            _root.Q<Button>("cycle-biome").SetEnabled(valid);
            _preview.parent.EnableInClassList("hidden", !valid);
            _root.Q<Button>("watch-run").EnableInClassList("hidden",
                !valid || _race.Review(_choice.Code, bestOnly: true).main == null);
            if (!valid)
            {
                _diagram = null;
                message.text = "Check the B1 code or shuffle for a new maze.";
                return;
            }

            message.text = "Practice leaves your journey and daily streak unchanged.";
            _diagram = new MazeDiagram(_choice, showCrystals: true);
            _preview.MarkDirtyRepaint();
            _root.Q<Label>("preview-title").text = _chapters[_choice.Biome];
            _root.Q<Label>("preview-stats").text = $"{_choice.Size}×{_choice.Size}   ·   {_choice.Crystals} crystals";
            var best = _race.Recent.FirstOrDefault(item => item.Code == _choice.Code);
            _root.Q<Label>("preview-best").text = best == null ? "No time yet" : $"Best  {best.Seconds:0.00} s";
            _root.Q<Button>("play-challenge").text = best == null ? "Play maze" : "Race again";
        }

        private void DrawPreview(MeshGenerationContext context) =>
            _diagram?.Draw(context.painter2D, _preview.contentRect);
    }
}
