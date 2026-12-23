using System;
using Beatitude.Core.MazeGeneration;
using Beatitude.Systems.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    /// <summary>An orthographic island carousel projected from 3D into the UI canvas.</summary>
    internal sealed class JourneyAtlas
    {
        private readonly VisualElement _root, _canvas;
        public IslandMusicBox Music { get; }
        private readonly ISaveService _save;
        private readonly string[] _names;
        private readonly Action<MazeChallenge, CampaignPuzzle> _play;
        private readonly Vector3[] _centers = new Vector3[5];
        private readonly int[] _order = { 0, 1, 2, 3, 4 };
        private static readonly Color[] Hues = { new Color(.94f,.72f,.46f), new Color(.43f,.81f,.61f),
            new Color(.42f,.79f,.91f), new Color(.71f,.57f,.86f), new Color(.97f,.87f,.72f) };
        private float _yaw, _startYaw;
        private Vector2 _down;
        private int _selected, _current, _pearl, _trail;
        private readonly string[] _priorMelodies = new string[5];
        public bool HasEdits
        {
            get
            {
                if (Data.Pearl != _pearl || Data.Trail != _trail) return true;
                for (int i = 0; i < _priorMelodies.Length; i++)
                    if (Data.Melody(i) != _priorMelodies[i]) return true;
                return false;
            }
        }
        private const float Step = 2 * Mathf.PI / 5;

        private readonly JourneyLanguage _words;

        public JourneyAtlas(VisualElement root, JourneyLanguage words, ISaveService save, string[] names, Action<MazeChallenge, CampaignPuzzle> play, Beatitude.Audio.SanctuaryChimes sound)
        {
            _words = words;
            _root = root;
            _save = save;
            Music = new IslandMusicBox(root, words, save, sound);
            _names = names;
            _play = play;
            _canvas = root.Q("islands");
            _canvas.generateVisualContent += Draw;
            _canvas.RegisterCallback<PointerDownEvent>(evt =>
            {
                _down = evt.localPosition;
                _startYaw = _yaw;
                _canvas.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });
            _canvas.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!_canvas.HasPointerCapture(evt.pointerId)) return;
                _yaw = _startYaw + (evt.localPosition.x - _down.x) * .015f;
                _canvas.MarkDirtyRepaint();
                evt.StopPropagation();
            });
            _canvas.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!_canvas.HasPointerCapture(evt.pointerId)) return;
                _canvas.ReleasePointer(evt.pointerId);
                int index = Mathf.RoundToInt(-_yaw / Step);
                if (Vector2.Distance(evt.localPosition, _down) < 10)
                {
                    float closest = float.MaxValue;
                    for (int i = 0; i < 5; i++)
                    {
                        float distance = Vector2.Distance(evt.localPosition, Project(_centers[i] + Vector3.up * .26f));
                        if (distance < closest) { index = i; closest = distance; }
                    }
                }
                Select(index);
            });
            root.Q<Button>("previous-island").clicked += () => Select(_selected - 1);
            root.Q<Button>("next-island").clicked += () => Select(_selected + 1);
            root.Q<Button>("skin").clicked += () => { Data.NextPearl(); Equipment(); };
            root.Q<Button>("trail").clicked += () => { Data.NextTrail(); Equipment(); };
        }

        private Mastery Data => _save.CurrentData.Mastery;

        public void Open(int level)
        {
            _current = level;
            _pearl = Data.Pearl;
            _trail = Data.Trail;
            for (int i = 0; i < _priorMelodies.Length; i++) _priorMelodies[i] = Data.Melody(i);
            _root.Q<ScrollView>("atlas-scroll").scrollOffset = Vector2.zero;
            Select(level / 5);
            Equipment();
            var list = _root.Q("medals");
            list.Clear();
            for (int i = 0; i < Mastery.Titles.Length; i++)
            {
                var label = new Label($"{(Data.Earned(i) ? _words["atlasEarned"] : _words["atlasLocked"])}  ·  {_words["medal" + i]}\n{_words["goalMedal" + i]}");
                label.AddToClassList("region");
                label.EnableInClassList("here", Data.Earned(i));
                list.Add(label);
            }
        }

        private void Equipment()
        {
            _root.Q<Button>("skin").text = _words["atlasPearl"] + _words["skin" + Data.Pearl];
            _root.Q<Button>("trail").text = _words["atlasTrail"] + _words["tail" + Data.Trail];
            int count = Data.Count;
            string next = count == Mastery.Titles.Length ? _words["atlasDone"] : _words["atlasNext"] +
                (count % 2 == 0 ? _words["skin" + Data.PearlCount] : _words["tail" + Data.TrailCount]);
            _root.Q<Label>("unlocks").text = _words.Format("masteryCount", count, Mastery.Titles.Length, next);
        }

        private void Select(int index)
        {
            _selected = (index % 5 + 5) % 5;
            Music.Select(_selected);
            _yaw = -Step * _selected;
            _canvas.MarkDirtyRepaint();
            int start = _selected * 5;
            int completed = Mathf.Clamp(_current - start, 0, 5);
            _root.Q<Label>("island-title").text = _names[_selected];
            _root.Q<Label>("island-progress").text = _current < start ? _words.Format("opensAt", start + 1) :
                _words.Format("islandClears", completed);
            var row = _root.Q("island-mazes");
            row.Clear();
            for (int i = start; i < start + 5; i++)
            {
                Data.Atlas.TryGetValue(i, out var code);
                if (i == _current) code = null;
                MazeChallenge.TryParse(code, out var maze);
                var puzzle = CampaignPuzzle.Saved(i, code);
                // A launch-era save may predate layout history. Preserve its progress and mark missing replays.
                var button = new Button(() => _play(maze, puzzle))
                {
                    text = (i + 1).ToString("00"),
                    tooltip = puzzle?.Title ?? (i == _current ? _words["atlasContinue"] : maze?.Code ?? "")
                };
                button.AddToClassList("secondary");
                button.SetEnabled(i == _current || (i < _current && (maze != null || puzzle != null)));
                row.Add(button);
            }
        }

        private Vector2 Project(Vector3 p)
        {
            Rect rect = _canvas.contentRect;
            float scale = Mathf.Min(rect.width / 5.25f, rect.height / 3.3f);
            return rect.center + new Vector2(p.x, .21f - p.y * .83f - p.z * .56f) * scale;
        }

        private void Draw(MeshGenerationContext ctx)
        {
            var painter = ctx.painter2D;
            for (int i = 0; i < 5; i++)
            {
                float angle = _yaw + Step * i;
                _centers[i] = new Vector3(1.92f * Mathf.Sin(angle), 0, -1.52f * Mathf.Cos(angle));
            }
            Array.Sort(_order, (a, b) => _centers[b].z.CompareTo(_centers[a].z));
            // Tiny pin lights share the same warm metal as the arch in the playable maze.
            for (int i = 1; i <= 38; i++)
            {
                var bounds = _canvas.contentRect;
                var star = new Vector2(Mathf.Repeat(i * .618f, 1) * bounds.width, Mathf.Repeat(i * .423f, 1) * bounds.height);
                painter.fillColor = new Color(1, .93f, .74f, .21f + .08f * (i % 4));
                painter.BeginPath();
                painter.Arc(star, i % 5 == 0 ? 1.3f : .74f, Angle.Degrees(0), Angle.Degrees(360));
                painter.Fill();
            }
            painter.strokeColor = new Color(.93f,.81f,.56f,.54f);
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.MoveTo(Project(_centers[0]));
            for (int i = 1; i <= 5; i++) painter.LineTo(Project(_centers[i % 5]));
            painter.Stroke();
            foreach (int i in _order)
            {
                Vector3 center = _centers[i];
                Color hue = _current < i * 5 ? new Color(.44f,.57f,.58f) : Hues[i];
                if (i == _selected) Block(center - Vector3.up * .12f, .69f, .08f, new Color(1,.81f,.42f));
                Block(center, .57f, .23f, hue);
                Block(center + Vector3.up * .12f, .39f, .12f, hue);
                for (int stair = 0; stair < 4; stair++)
                    Block(center + Vector3.back * (.43f + .056f * stair) + Vector3.up * (.125f - .039f * stair),
                        .095f, .05f, Color.Lerp(hue, Color.white, .42f));
                for (int k = -1; k <= 1; k++)
                {
                    // A low arch, garden terraces, crystal spires, a split tower and a sky temple.
                    var basePoint = center + Vector3.up * .12f + Vector3.right * (.23f * k);
                    if ((i == 0 || i == 3) && k == 0) continue;
                    float h = i switch
                    {
                        0 => .38f,
                        1 => .16f + .13f * (k + 1),
                        2 => k == 0 ? .59f : .27f + k * .06f,
                        3 => .56f + .135f * k,
                        _ => k == 0 ? .63f : .32f
                    };
                    Block(basePoint + Vector3.up * h, .114f, h, Color.Lerp(hue,Color.white,.28f));
                    if (i == 2)
                    {
                        var tip = basePoint + Vector3.up * (h + .19f);
                        var foot = basePoint + Vector3.up * h;
                        var near = foot + Vector3.back * .114f;
                        Face(foot + Vector3.left * .114f, tip, tip, near, Color.Lerp(hue,Color.white,.67f));
                        Face(near, tip, tip, foot + Vector3.right * .114f, hue);
                    }
                    else Block(basePoint + Vector3.up * (h + .056f), i == 1 ? .196f : .15f, .056f, hue);
                    if (i == 4 && k == 0) Block(basePoint + Vector3.up * (h + .12f), .21f, .075f, hue);
                }
                if (i == 0)
                {
                    Block(center + Vector3.up * .56f, .35f, .086f, hue);
                    Block(center + Vector3.up * .62f, .22f, .06f, Color.Lerp(hue,Color.white,.42f));
                }
                if (_current >= i * 5)
                {
                    painter.fillColor = new Color(1,.88f,.59f);
                    painter.BeginPath();
                    painter.Arc(Project(center + Vector3.up * (.88f + .055f * i)), i == _selected ? 4 : 2.5f,
                        Angle.Degrees(0), Angle.Degrees(360));
                    painter.Fill();
                }
            }

            void Block(Vector3 p, float width, float height, Color color)
            {
                var a = p + Vector3.left * width;
                var b = p + Vector3.forward * width;
                var c = p + Vector3.right * width;
                var d = p + Vector3.back * width;
                var down = Vector3.down * height;
                Face(a, d, d + down, a + down, Color.Lerp(color, Color.black, .25f));
                Face(d, c, c + down, d + down, Color.Lerp(color, Color.black, .48f));
                Face(a,b,c,d,color);
            }
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                painter.fillColor = color;
                painter.BeginPath();
                painter.MoveTo(Project(a));
                painter.LineTo(Project(b));
                if (b != c) painter.LineTo(Project(c));
                painter.LineTo(Project(d));
                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
