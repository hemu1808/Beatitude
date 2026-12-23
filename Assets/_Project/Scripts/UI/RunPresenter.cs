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
        private readonly JourneyLanguage _words;
        private int _maze;
        private LevelCompletedEvent _result;

        public RunPresenter(JourneyPlan plan, IGameStateMachine machine, InputRouter input,
            ISubscriber<MazeGeneratedEvent> maze, ISubscriber<CollectiblePickedUpEvent> pickups,
            ISubscriber<LevelCompletedEvent> completed, JourneyLanguage words)
        {
            _words = words;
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
            _shell.Q<Button>(name).text = _words["copied"] + "   ·   " + _plan.Race.Board.Code;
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
            string copy = _words["copy"] + "   ·   " + race.Board?.Code;
            _shell.Q<Button>("copy-paused").text = copy;
            _shell.Q<Button>("copy-result").text = copy;
            var record = _shell.Q<Label>("personal-best");
            string badges = "";
            for (int i = 0; i < Mastery.Titles.Length; i++)
                if ((_plan.Awards & (1 << i)) != 0) badges += (badges.Length == 0 ? _words["earned"] + "   ·   " : "  /  ") + _words["medal" + i];
            if (!_plan.Practicing && race.Rival != null)
                badges += $"\n{_words["reviewRival"]}   ·   {race.Rival.Seconds:0.00} s   ·   {_result.CompletionTimeSeconds - race.Rival.Seconds:+0.00;-0.00;0.00} s";
            _shell.Q<Label>("awards").text = badges.Trim();
            record.text = DescribeRecord(race);
            _shell.Q<Label>("score").text = _words.Format("score", _result.Score);
            string par = _result.ScoringPar > _result.OptimalLength
                ? _words.Format("crystalPar", _result.ScoringPar) : _words.Format("par", _result.OptimalLength);
            _shell.Q<Label>("result-stats").text = _words.Format("moves", _result.CompletionTimeSeconds, _result.MovesUsed)
                + "\n" + _words.Format("picked", _result.CollectiblesFound, _result.CollectiblesTotal) + "   ·   " + par;
            bool failed = _machine.CurrentState is LevelCompleteState state && state.SaveFailed;
            _shell.Q<Label>("save-status").EnableInClassList("hidden", !failed);
            _shell.Q<Label>("save-status").text = _words["saveError"];
            _shell.Q<Button>("continue").text = failed ? _words["retrySave"] : !_plan.Campaign ? _words["finish"] :
                _plan.ChapterPuzzle?.Finale == true ? _words.Format("enter", SanctuaryView.Chapters[(_plan.ChapterPuzzle.Biome + 1) % SanctuaryView.Chapters.Length]) : _words["next"];
            _shell.Q<Button>("review-result").EnableInClassList("hidden", race.Finished?.Ghost == null);
            _shell.Q<Button>("race-again").SetEnabled(!failed);
            _shell.Q<Button>("home").EnableInClassList("hidden", !_plan.Campaign);
            _shell.Q<Button>("race-again").text = ReplayLabel(race);
            _shell.Q<Button>("home").SetEnabled(!failed);
        }

        private string DescribeRecord(MazeRace race)
        {
            if (_plan.Practicing) return _words["practiceDone"];
            if (_plan.ChapterPuzzle != null) return _plan.ChapterPuzzle.Finale
                ? _words.Format("complete", SanctuaryView.Chapters[_plan.ChapterPuzzle.Biome])
                : _words.Format("complete", _words.Format("maze", _plan.ChapterPuzzle.Index + 1));
            if (_plan.Authored) return _words["puzzleDone"];
            if (race.Assisted) return _words["helpDone"];
            if (race.Previous == null) return _words["first"];
            if (race.Improved && race.Previous.Seconds == race.Finished.Seconds) return _words["fewerMoves"];
            return race.Improved
                ? _words.Format("improved", race.Previous.Seconds - _result.CompletionTimeSeconds)
                : _words.Format("best", race.Previous.Seconds);
        }

        private string ReplayLabel(MazeRace race)
        {
            if (_plan.Practicing) return _words["practice-retry"];
            if (_plan.Authored) return _words["again"];
            if (race.Assisted) return _words["tryAgain"];
            return race.Previous == null ? _words["raceTime"] : _words["raceAgain"];
        }

        private string Title(int index) => _plan.Practicing ? _words["practice"] : _plan.Authored ? (_plan.ActivePuzzle?.Title ?? _plan.Duet.Title).ToUpperInvariant() : _plan.Daily ? _words["dailyMaze"]
            : _plan.Challenge != null ? _words["challenge"] : _words.Format("maze", index + 1).ToUpperInvariant();

        private string FeatureGuide() => _plan.ActivePuzzle?.Guide != null ? _words[_plan.ActivePuzzle.Code] : ((_plan.ActivePuzzle?.Biome ?? _plan.Race.Board?.Biome ?? 0) switch
        {
            1 => _words["gate"],
            2 => _words["ice"],
            3 => _plan.UseLantern ? _words["lantern"]
                : _words["portal"],
            4 => _words["wind"],
            _ => _words["goal"]
        });

        public string MovementGuide() => _input.ActiveProvider switch
        {
            KeyboardInputProvider => _words["keyboard"],
            TouchJoystickInputProvider => _words["drag"],
            null => _words["connect"],
            _ => _words["roll"]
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
            _shell.Q<Label>("crystals").text = _words.Format("crystals", _pickups, _totalCrystals);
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
                    GardenDuet.Stage.Switch => _words["switch"],
                    GardenDuet.Stage.Collect => _words["collect"],
                    GardenDuet.Stage.Armed => _words["armed"],
                    GardenDuet.Stage.Turning => _words["turning"],
                    _ when _pickups < _totalCrystals => _words["bonus"],
                    _ => _words["cross"]
                };
                return;
            }
            if (_plan.Practicing)
            {
                label.text = _showingHint ? _words["dots"] : _words["practiceMove"];
                return;
            }
            if (_showingHint)
                label.text = _plan.HintViaCrystals && _pickups < _totalCrystals
                    ? _words["hintAll"]
                    : _words["hintExit"];
            else
                label.text = _plan.Race.Assisted
                    ? _words["assisted"]
                    : MovementGuide() + " " + FeatureGuide() + (_plan.Campaign || _plan.Authored ? "" : " " + _words["unranked"]);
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
                    _pace.text = _plan.Practicing ? $"{race.Elapsed:0.0} s" : race.Rival != null ? $"{race.Elapsed:0.0} s  ·  {_words["reviewRival"]} {race.Rival.Seconds:0.00} s" :
                        race.Previous == null ? $"{race.Elapsed:0.0} s"
                        : $"{race.Elapsed:0.0} s   ·   {_words["bestShort"]} {race.Previous.Seconds:0.00} s";
            }
        }

        public void Dispose()
        {
            _plan.PracticeRestored -= OnPracticeRestored;
            _events.Dispose();
        }
    }
}
