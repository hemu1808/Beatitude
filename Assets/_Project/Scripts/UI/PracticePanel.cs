using System;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    internal sealed class PracticePanel
    {
        private readonly JourneyPlan _plan;
        private readonly Button _mark, _retry;
        private readonly Label _note;

        public PracticePanel(VisualElement root, JourneyPlan plan, Func<bool> paused, Action resume)
        {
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
            _mark.text = active ? "Move checkpoint" : "Practice here";
            _retry.EnableInClassList("hidden", !active);
            _note.text = active
                ? $"Checkpoint at {RaceClock.Seconds(practice.Ticks):0.00} s. Restart or leave to end practice."
                : "Setting a checkpoint makes this run practice only. Progress and records won’t change.";
        }
    }
}
