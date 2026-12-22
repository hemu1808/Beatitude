using System;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    internal sealed class PracticePanel
    {
        private readonly JourneyLanguage _words;
        private readonly JourneyPlan _plan;
        private readonly Button _mark, _retry;
        private readonly Label _note;

        public PracticePanel(VisualElement root, JourneyPlan plan, JourneyLanguage words, Func<bool> paused, Action resume)
        {
            _words = words;
            _plan = plan;
            _mark = root.Q<Button>("practice-mark");
            _retry = root.Q<Button>("practice-retry");
            _note = root.Q<Label>("practice-note");
            _mark.clicked += () =>
            {
                if (!paused() || _plan.Practice?.Mark() != true) return;
                Refresh();
                resume();
            };
            _retry.clicked += () =>
            {
                if (paused() && _plan.Practice?.Retry() == true) resume();
            };
        }

        public void Refresh()
        {
            var practice = _plan.Practice;
            bool active = _plan.Practicing;
            _mark.SetEnabled(practice?.CanMark == true);
            _mark.text = active ? _words["moveMark"] : _words["practice-mark"];
            _retry.EnableInClassList("hidden", !active);
            _note.text = active
                ? _words.Format("practiceActive", RaceClock.Seconds(practice.Ticks))
                : _words["practiceInfo"];
        }
    }
}
