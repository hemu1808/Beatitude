using System;
using System.Threading;
using System.Threading.Tasks;
using Beatitude.Core.GameState;
using Beatitude.Core.GameState.States;
using Beatitude.Gameplay.Input;
using Beatitude.Gameplay.Level;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Save;
using MessagePipe;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    /// <summary>Owns the in-run readout, result actions and the transition into another attempt.</summary>
    internal sealed class RunPresenter : IDisposable
    {
        private readonly JourneyPlan _plan;
        private readonly IGameStateMachine _machine;
        private readonly InputRouter _input;
        private readonly IDisposable _events;
        private VisualElement _shell;
        private Label _pace;
        private bool _showingHint;
        private GardenDuet.Stage? _duetStage;
        private int _lastTenth = -1;
        private int _totalCrystals;
        private int _pickups;
        private int _maze;
        private LevelCompletedEvent _result;

        public RunPresenter(JourneyPlan plan, IGameStateMachine machine, InputRouter input,
            ISubscriber<MazeGeneratedEvent> maze, ISubscriber<CollectiblePickedUpEvent> pickups,
            ISubscriber<LevelCompletedEvent> completed)
        {
            _plan = plan;
            _machine = machine;
            _input = input;
            _plan.PracticeRestored += OnPracticeRestored;
            var subscriptions = DisposableBag.CreateBuilder();
            maze.Subscribe(evt =>
            {
                _maze = evt.LevelIndex;
                _pickups = 0;
                _totalCrystals = evt.CollectiblesTotal;
                RefreshHud();
            }).AddTo(subscriptions);
            pickups.Subscribe(_ => { _pickups++; RefreshHud(); }).AddTo(subscriptions);
            completed.Subscribe(evt => { _result = evt; RefreshLabels(); }).AddTo(subscriptions);
            _events = subscriptions.Build();
        }

        public void Bind(VisualElement shell, Action<Func<Task>> run)
        {
            _shell = shell;
            _pace = _shell.Q<Label>("pace");
            _shell.Q<Button>("path").clicked += () =>
            {
                if (!_machine.IsInState<GameplayState>()) return;
                _plan.RequestHint();
                RefreshHint();
            };
            _shell.Q<Button>("copy-paused").clicked += () => CopyBoard("copy-paused");
            _shell.Q<Button>("copy-result").clicked += () => CopyBoard("copy-result");
            _shell.Q<Button>("race-again").clicked += () => run(Replay);
            _shell.Q<Button>("continue").clicked += () => run(Continue);
            _shell.Q<Button>("home").clicked += () => run(() => _machine.ReplaceStateAsync<MainMenuState>());
        }

        private void CopyBoard(string name)
        {
            if (_plan.Race.Board == null) return;
            GUIUtility.systemCopyBuffer = _plan.Race.Board.Code;
            _shell.Q<Button>(name).text = "Copied   ·   " + _plan.Race.Board.Code;
        }

        private async Task Replay()
        {
            if (!(_machine.CurrentState is LevelCompleteState result) || result.SaveFailed) return;
            if (_plan.Practicing)
            {
                await _machine.ReplaceStateAsync<GameplayState>();
                return;
            }
            if (!_plan.SelectReplay()) return;
            await _machine.ReplaceStateAsync<GameplayState>();
        }

        private async Task Continue()
        {
            if (_machine.CurrentState is LevelCompleteState results && results.SaveFailed)
            {
                await results.OnEnterAsync(CancellationToken.None);
                RefreshLabels();
                if (results.SaveFailed) return;
            }
            if (!_plan.Campaign) await _machine.ReplaceStateAsync<MainMenuState>();
            else await _machine.ReplaceStateAsync<GameplayState>();
        }

        public void RefreshLabels()
        {
            if (_shell == null) return;
            _lastTenth = -1;
            RefreshHud();
            _shell.Q<Label>("finished-maze").text = Title(_result.LevelIndex);
            var race = _plan.Race;
            bool authored = _plan.Authored;
            _shell.Q<Button>("copy-paused").EnableInClassList("hidden", authored);
            _shell.Q<Button>("copy-result").EnableInClassList("hidden", authored);
            string copy = "Copy   ·   " + race.Board?.Code;
            _shell.Q<Button>("copy-paused").text = copy;
            _shell.Q<Button>("copy-result").text = copy;
            var record = _shell.Q<Label>("personal-best");
            string badges = "";
            for (int i = 0; i < Mastery.Titles.Length; i++)
                if ((_plan.Awards & (1 << i)) != 0) badges += (badges.Length == 0 ? "Earned   ·   " : "  /  ") + Mastery.Titles[i];
            if (!_plan.Practicing && race.Rival != null)
                badges += $"\nRival   ·   {race.Rival.Seconds:0.00} s   ·   {_result.CompletionTimeSeconds - race.Rival.Seconds:+0.00;-0.00;0.00} s";
            _shell.Q<Label>("awards").text = badges.Trim();
            record.text = DescribeRecord(race);
            _shell.Q<Label>("score").text = $"{_result.Score:N0} points";
            string par = _result.ScoringPar > _result.OptimalLength
                ? $"Crystal par {_result.ScoringPar}" : $"Par {_result.OptimalLength}";
            _shell.Q<Label>("result-stats").text = $"{_result.CompletionTimeSeconds:0.00} s   ·   {_result.MovesUsed} moves\n{_result.CollectiblesFound} / {_result.CollectiblesTotal} crystals   ·   {par}";
            bool failed = _machine.CurrentState is LevelCompleteState state && state.SaveFailed;
            _shell.Q<Label>("save-status").EnableInClassList("hidden", !failed);
            _shell.Q<Label>("save-status").text = "Could not save progress. Free some space and retry.";
            _shell.Q<Button>("continue").text = failed ? "Retry save" : !_plan.Campaign ? "Finish" :
                _plan.ChapterPuzzle?.Finale == true ? "Enter " + SanctuaryView.Chapters[(_plan.ChapterPuzzle.Biome + 1) % SanctuaryView.Chapters.Length] : "Next maze";
            _shell.Q<Button>("review-result").EnableInClassList("hidden", race.Finished?.Ghost == null);
            _shell.Q<Button>("race-again").SetEnabled(!failed);
            _shell.Q<Button>("home").EnableInClassList("hidden", !_plan.Campaign);
            _shell.Q<Button>("race-again").text = ReplayLabel(race);
            _shell.Q<Button>("home").SetEnabled(!failed);
        }

        private string DescribeRecord(MazeRace race)
        {
            if (_plan.Practicing) return "Practice complete   ·   Unranked";
            if (_plan.ChapterPuzzle != null) return _plan.ChapterPuzzle.Finale
                ? SanctuaryView.Chapters[_plan.ChapterPuzzle.Biome] + " complete" : $"Maze {_plan.ChapterPuzzle.Index + 1:00} complete";
            if (_plan.Authored) return "Puzzle complete   ·   Unranked";
            if (race.Assisted) return "Assisted clear   ·   Unranked";
            if (race.Previous == null) return "First clear on this board";
            return race.Improved
                ? $"New best   ·   {race.Previous.Seconds - _result.CompletionTimeSeconds:0.00} s faster"
                : $"Personal best   ·   {race.Previous.Seconds:0.00} s";
        }

        private string ReplayLabel(MazeRace race)
        {
            if (_plan.Practicing) return "Retry checkpoint";
            if (_plan.Authored) return "Play again";
            if (race.Assisted) return "Try again";
            return race.Previous == null ? "Race your time" : "Race again";
        }

        private string Title(int index) => _plan.Practicing ? "PRACTICE" : _plan.Authored ? (_plan.ActivePuzzle?.Title ?? _plan.Duet.Title).ToUpperInvariant() : _plan.Daily ? "DAILY MAZE"
            : _plan.Challenge != null ? "CHALLENGE" : $"MAZE {index + 1:00}";

        private string FeatureGuide() => _plan.ActivePuzzle?.Guide ?? ((_plan.Race.Board?.Biome ?? 0) switch
        {
            1 => "Roll over the gold diamond to open a passage.",
            2 => "The blue diamond is slippery.",
            3 => _plan.UseLantern ? "Light follows open paths. The violet portal jumps once."
                : "The violet portal jumps once.",
            4 => "The teal platform turns and pushes. Amber slows.",
            _ => "Reach the golden arch."
        });

        public string MovementGuide() => _input.ActiveProvider switch
        {
            KeyboardInputProvider => "Move with WASD or the arrow keys.",
            TouchJoystickInputProvider => "Drag from anywhere on the board to roll.",
            null => "Connect an input device.",
            _ => "Tilt your device gently to roll."
        };

        private void OnPracticeRestored(int pickups)
        {
            _pickups = pickups;
            RefreshHud();
        }

        private void RefreshHud()
        {
            if (_shell == null) return;
            _shell.Q<Label>("maze-name").text = Title(_maze);
            _shell.Q<Label>("crystals").text = $"Crystals   {_pickups} / {_totalCrystals}";
            RefreshHint();
        }

        private void RefreshHint()
        {
            _showingHint = _plan.HintActive;
            var label = _shell.Q<Label>("hint");
            _duetStage = _plan.Duet?.Phase;
            if (_duetStage.HasValue)
            {
                label.text = _duetStage.Value switch
                {
                    GardenDuet.Stage.Switch => "Touch the blue switch to lower the sliding wall.",
                    GardenDuet.Stage.Collect => "Collect the crystals on this bank to arm the bridge.",
                    GardenDuet.Stage.Armed => "The bridge is ready. Roll onto the gold diamond.",
                    GardenDuet.Stage.Turning => "The bridge is turning…",
                    _ when _pickups < _totalCrystals => "Cross the bridge. Collect the remaining crystals for a bonus.",
                    _ => "Cross the bridge and reach the golden arch."
                };
                return;
            }
            if (_plan.Practicing)
            {
                label.text = _showingHint ? "Follow the gold dots." : "Pause to retry or move your checkpoint.";
                return;
            }
            if (_showingHint)
                label.text = _plan.HintViaCrystals && _pickups < _totalCrystals
                    ? "Follow the gold dots to collect crystals. This run is unranked."
                    : "Follow the gold dots to the arch. This run is unranked.";
            else
                label.text = _plan.Race.Assisted
                    ? "Assisted run   ·   Tap Hint to see the route again."
                    : MovementGuide() + " " + FeatureGuide() + (_plan.Campaign || _plan.Authored ? "" : " Hints disable ranking.");
        }

        public void Tick()
        {
            if (_showingHint != _plan.HintActive || _duetStage != _plan.Duet?.Phase) RefreshHint();
            var race = _plan.Race;
            int tenth = (int)(race.Elapsed * 10f);
            if (tenth != _lastTenth)
            {
                _lastTenth = tenth;
                _pace.EnableInClassList("hidden", _plan.Campaign);
                if (!_plan.Campaign)
                    _pace.text = _plan.Practicing ? $"{race.Elapsed:0.0} s" : race.Rival != null ? $"{race.Elapsed:0.0} s  ·  Rival {race.Rival.Seconds:0.00} s" :
                        race.Previous == null ? $"{race.Elapsed:0.0} s"
                        : $"{race.Elapsed:0.0} s   ·   Best {race.Previous.Seconds:0.00} s";
            }
        }

        public void Dispose()
        {
            _plan.PracticeRestored -= OnPracticeRestored;
            _events.Dispose();
        }
    }
}
