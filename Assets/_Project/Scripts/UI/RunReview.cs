using System;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    internal sealed class RunReview
    {
        private readonly VisualElement _canvas;
        private readonly Label _title, _time, _mainText, _otherText;
        private readonly Button _play, _speed, _back;
        private readonly Slider _seek;
        private readonly MazeRace _race;
        private MazeDiagram _diagram;
        private GhostTrack _main, _other;
        private ReplayClock _clock;
        private ReplayCoach _coach;
        private readonly VisualElement _sections;
        private readonly Label _summary;
        private int _section;
        private bool _inspecting;
        private float _opensAt, _jumpsAt, _mainEnd, _otherEnd;
        private int _tenth = -1;
        private static readonly Color Teal = new Color(.015f, .46f, .42f);
        private static readonly Color Plum = new Color(.62f,.24f,.49f);

        private readonly JourneyLanguage _words;

        public RunReview(VisualElement root, JourneyLanguage words, MazeRace race, Action back)
        {
            _words = words;
            _race = race;
            _title = root.Q<Label>("review-title");
            _time = root.Q<Label>("review-time");
            _mainText = root.Q<Label>("review-main");
            _otherText = root.Q<Label>("review-other");
            _canvas = root.Q("review-canvas");
            _canvas.generateVisualContent += Draw;
            _seek = root.Q<Slider>("review-seek");
            _sections = root.Q("review-sections");
            _summary = root.Q<Label>("review-summary");
            root.Q<Button>("review-jump").clicked += () => Inspect(_section);
            root.Q<Button>("review-next").clicked += () => Inspect(_section + 1);
            _back = root.Q<Button>("review-back");
            _play = root.Q<Button>("review-toggle");
            _speed = root.Q<Button>("review-speed");
            _back.clicked += back;
            _play.clicked += () => { _clock.Toggle(); Refresh(); };
            _speed.clicked += () => { _clock.CycleSpeed(); Refresh(); };
            _seek.RegisterValueChangedCallback(evt =>
            {
                if (_clock == null) return;
                _clock.Seek(evt.newValue * _clock.Duration);
                Refresh();
            });
        }

        public bool Open(MazeChallenge board, string[] worlds, bool still, bool bestOnly)
        {
            if (board == null) return false;
            var (primary, comparison) = _race.Review(board.Code, bestOnly);
            if (primary == null) return false;
            _main = GhostTrack.Decode(primary.Ghost, primary.Seconds, board.Size);
            if (_main == null) return false;
            _other = comparison == null ? null : GhostTrack.Decode(comparison.Ghost, comparison.Seconds, board.Size);
            _back.text = bestOnly ? _words["panel-review-back"] : _words["raceReview"];
            _mainEnd = primary.Seconds;
            _otherEnd = _other == null ? 0 : comparison.Seconds;
            _diagram = new MazeDiagram(board);
            _coach = _diagram.Analyze(_main, _other);
            _section = _coach.Focus;
            _inspecting = false;
            _sections.EnableInClassList("hidden", _coach.Count == 0);
            if (_coach.Count > 0) DescribeSection();
            _opensAt = Mathf.Min(_diagram.GateTime(_main), _diagram.GateTime(_other));
            _jumpsAt = Mathf.Min(_diagram.LandingTime(_main), _diagram.LandingTime(_other));
            _clock = new ReplayClock(Mathf.Max(_mainEnd, _otherEnd), !still);
            _tenth = -1;
            _title.text = worlds[board.Biome];
            string label = bestOnly || primary != _race.Finished ? _words["reviewBest"] : _words["reviewLast"];
            _mainText.text = $"{label}   ·   {_mainEnd:0.00} s   ·   {primary.Moves} {_words["movesShort"]}";
            _otherText.EnableInClassList("hidden", _other == null);
            if (_other != null)
            {
                string name = comparison == _race.Rival ? _words["reviewRival"] : _words["reviewPrior"];
                _otherText.text = $"{name}   ·   {_otherEnd:0.00} s   ·   {_mainEnd - _otherEnd:+0.00;-0.00;0.00} s";
            }
            Refresh();
            return true;
        }

        public float SectionStart => _coach != null && _coach.Count > 0 ? _coach[_section].Start : -1;

        private void DescribeSection()
        {
            var part = _coach[_section];
            string title = _words["reviewSection"];
            if (_section == _coach.Focus)
                title = _coach.Comparing && part.Difference > ReplayCoach.Tolerance ? _words["reviewLoss"] : _words["reviewLong"];
            string delta = "";
            if (_coach.Comparing)
                delta = Mathf.Abs(part.Difference) <= ReplayCoach.Tolerance ? _words["reviewClose"]
                    : $"  ·  {part.Difference:+0.0;-0.0;0.0} s";
            _summary.text = $"{title}   {_section + 1}/{_coach.Count}   ·   ~{part.Seconds:0.0} s{delta}";
        }

        private void Inspect(int index)
        {
            if (_coach == null || _coach.Count == 0) return;
            _section = index % _coach.Count;
            _inspecting = true;
            DescribeSection();
            _clock.Seek(_coach[_section].Start);
            Refresh();
        }

        public void Tick(float delta)
        {
            if (_clock == null || !_clock.Playing) return;
            _clock.Step(delta);
            Refresh();
        }

        public void Pause()
        {
            if (_clock != null && _clock.Playing) { _clock.Toggle(); Refresh(); }
        }

        private void Refresh()
        {
            int tenth = (int)(_clock.Cursor * 10);
            if (tenth != _tenth || !_clock.Playing)
            {
                _tenth = tenth;
                _time.text = $"{_clock.Cursor:0.0}   /   {_clock.Duration:0.0} s";
            }
            _play.text = _clock.Playing ? _words["pause"] : _clock.Cursor == _clock.Duration ? _words["reviewReplay"] : _words["panel-review-toggle"];
            _speed.text = _clock.Speed == 1 ? "1×" : _clock.Speed == 2 ? "2×" : "0.5×";
            _seek.SetValueWithoutNotify(_clock.Cursor / _clock.Duration);
            _canvas.MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_clock == null) return;
            var painter = context.painter2D;
            if (!_diagram.Draw(painter, _canvas.contentRect, _clock.Cursor >= _opensAt, _clock.Cursor >= _jumpsAt)) return;
            if (_inspecting) _diagram.MarkSection(painter, _coach[_section]);
            if (_other != null) _diagram.Trace(painter, _other, Mathf.Min(_otherEnd, _clock.Cursor), Plum, true);
            _diagram.Trace(painter, _main, Mathf.Min(_mainEnd, _clock.Cursor), Teal, false);
        }
    }
}
