using System;
using Beatitude.Audio;
using Beatitude.Systems.Save;
using System.Threading;
using System.Threading.Tasks;
using Beatitude.Core.GameState;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.GameState.States;
using Beatitude.Gameplay.Input;
using Beatitude.Gameplay.Level;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Progression;
using Beatitude.Systems.Settings;
using Beatitude.UI.Screens;
using MessagePipe;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using VContainer;

namespace Beatitude.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class SanctuaryView : MonoBehaviour
    {
        private JourneyPlan _plan;
        private SensorSettings _sensors;
        private Beatitude.Systems.Save.ISaveService _save;
        internal static readonly string[] Chapters = { "Stone Sanctuary", "Hanging Garden", "Crystal Cavern", "Obsidian Void", "Cloud Citadel" };
        private IGameStateMachine _machine;
        private bool _lostInput;
        private double _lastReading;
        private float _readingTime;
        private IProgressionService _progress;
        private ISettingsService _settings;
        private JourneyLanguage _words;
        private InputRouter _input;
        private CalibrationScreen _calibration;
        private TiltPreview _tiltPreview;
        private SteeringPanel _steering;
        private MainMenuScreen _menu;
        private GameplayHUDScreen _hud;
        private PauseScreen _pause;
        private PanelSettings _panel;
        private VisualElement _shell;
        private VisualElement _boardInput;
        private RunPresenter _run;
        private RunReview _review;
        private bool _showingReview;
        private OnlinePanel _online;
        private bool _showingOnline;
        private JourneyAtlas _atlas;
        private IAudioService _audio;
        private SanctuaryChimes _chimes;
        private bool _showingMap;
        private bool _showingChallenges;
        private ChallengePanel _challenges;
        private PracticePanel _practice;
        private bool _editingControls;
        private bool _busy;
        private bool _calibrateBeforePlay;
        private double _lastSensorUpdate;
        private float _lastValidReadingTime;
        private Rect _safeArea;
        private Vector2Int _screenSize;

        [Inject]
        public void Construct(IAudioService audio, SanctuaryChimes chimes, SensorSettings sensors, Beatitude.Systems.Save.ISaveService save,
            JourneyPlan plan, IGameStateMachine machine, IProgressionService progress, ISettingsService settings,
            InputRouter input, MainMenuScreen menu, GameplayHUDScreen hud, PauseScreen pause, CalibrationScreen calibration,
            ISubscriber<MazeGeneratedEvent> maze, ISubscriber<CollectiblePickedUpEvent> pickups,
            ISubscriber<LevelCompletedEvent> completed, Beatitude.Systems.Localization.ILocalizationService localization)
        {
            _audio = audio;
            _chimes = chimes;
            _sensors = sensors;
            _save = save;
            _plan = plan;
            _machine = machine;
            _progress = progress;
            _settings = settings;
            _input = input;
            _menu = menu;
            _hud = hud;
            _pause = pause;
            _calibration = calibration;
            _words = new JourneyLanguage(localization);
            _run = new RunPresenter(plan, machine, input, maze, pickups, completed, _words);
        }

        private void Start()
        {
            var document = GetComponent<UIDocument>();
            _panel = Instantiate(document.panelSettings);
            document.panelSettings = _panel;
            _shell = document.rootVisualElement.Q("shell");
            BindBoardInput(_shell.Q("hud"));
            _tiltPreview = new TiltPreview(_shell, _calibration, _words);
            document.rootVisualElement.RegisterCallback<GeometryChangedEvent>(_ => FitScreen());
            _atlas = new JourneyAtlas(_shell, _words, _save, Chapters, (maze, puzzle) => Run(() => LeaveAtlas(true, maze, puzzle)), _chimes);
            _shell.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target is Button button && !button.ClassListContains("note-pad")) _audio.PlayOneShot(AudioEvents.UI_ButtonTap);
            }, TrickleDown.TrickleDown);
            _run.Bind(_shell, Run);
            BindMix("music", gain => _settings.MusicVolume = gain);
            BindMix("effects", gain => _settings.SfxVolume = gain);
            _challenges = new ChallengePanel(_shell, _words, _plan.Race, Chapters, maze => Begin(false, maze), CloseChallenges);
            _practice = new PracticePanel(_shell, _plan, _words,
                () => !_busy && !_editingControls && _machine.IsInState<PausedState>(), Resume);
            _shell.Q<Button>("review-practice").clicked += () => Run(async () =>
            {
                if (!_showingReview || _showingChallenges || _machine.CurrentState is not LevelCompleteState result ||
                    result.SaveFailed || _plan.Practice?.SelectSection(_review.SectionStart) != true) return;
                _review.Pause();
                _showingReview = false;
                await _machine.ReplaceStateAsync<GameplayState>();
            });
            _review = new RunReview(_shell, _words, _plan.Race, CloseReview);
            _shell.Q<Button>("watch-run").clicked += () => OpenReview(_challenges.Choice);
            _shell.Q<Button>("review-result").clicked += () => OpenReview(_plan.Race.Board);
            _online = new OnlinePanel(_shell, _words, _save, _plan.Race, Chapters, (maze, rival) => Begin(false, maze, rival));
            _shell.Q<Button>("open-online").clicked += () =>
            {
                _showingOnline = true;
                ShowState();
                _online.Open(_challenges.Choice);
            };
            _shell.Q<Button>("garden-duet").clicked += () =>
                Run(() => StartSelected(false, null, null, puzzle: CampaignPuzzle.Duet));
            _shell.Q<Button>("reed-court").clicked += () =>
                Run(() => StartSelected(false, null, null, puzzle: CampaignPuzzle.Reeds));
            _shell.Q<Button>("bell-garden").clicked += () =>
                Run(() => StartSelected(false, null, null, puzzle: CampaignPuzzle.Bells));
            _shell.Q<Button>("prism-stair").clicked += () =>
                Run(() => StartSelected(false, null, null, puzzle: CampaignPuzzle.Prism));
            _shell.Q<Button>("eclipse-well").clicked += () =>
                Run(() => StartSelected(false, null, null, puzzle: CampaignPuzzle.Eclipse));
            _shell.Q<Button>("sky-loom").clicked += () =>
                Run(() => StartSelected(false, null, null, puzzle: CampaignPuzzle.Loom));
            _shell.Q<Button>("sun-vault").clicked += () =>
                Run(() => StartSelected(false, null, null, puzzle: CampaignPuzzle.Vault));
            var asset = Resources.Load<TextAsset>("Sanctuary/Workshop");
            if (asset != null)
            {
                if (GardenBoard.TryRead(asset.text, out var custom, out var error))
                {
                    var workshop = _shell.Q<Button>("workshop");
                    workshop.RemoveFromClassList("hidden");
                    workshop.clicked += () => Run(() => StartSelected(false, null, null, garden: custom));
                }
                else if (WorkshopBoard.Parse(asset.text, out var draft) && (error = draft.Validate(out var layout, out _)) == null)
                {
                    var workshop = _shell.Q<Button>("workshop");
                    workshop.RemoveFromClassList("hidden");
                    workshop.clicked += () => Run(() => StartSelected(false, null, null, layout: layout));
                }
                else Debug.LogWarning("Workshop layout ignored. " + error);
            }
            _shell.Q<Button>("online-back").clicked += CloseOnline;
            _shell.Q<Button>("challenges").clicked += () =>
            {
                _showingChallenges = true;
                ShowState();
                _challenges.Open();
            };
            _shell.Q<Toggle>("show-ghost").RegisterValueChangedCallback(evt =>
                _save.CurrentData.Settings.ShowGhost = evt.newValue);
            _shell.Q<Toggle>("show-full-void").RegisterValueChangedCallback(evt =>
                _save.CurrentData.Settings.ShowFullVoid = evt.newValue);
            _shell.Q<Toggle>("hint-via-crystals").RegisterValueChangedCallback(evt =>
                _save.CurrentData.Settings.HintViaCrystals = evt.newValue);
            _shell.Q<Button>("play").clicked += () => Begin(false);
            _shell.Q<Button>("daily").clicked += () => Begin(true);
            _shell.Q<Button>("chapter").clicked += () => { _showingMap = true; ShowState(); };
            _shell.Q<Button>("close-map").clicked += CloseMap;
            _shell.Q<Button>("retry-load").clicked += () => Run(RetryLoad);
            _shell.Q<Button>("menu-controls").clicked += OpenControls;
            _shell.Q<Button>("pause-controls").clicked += OpenControls;
            _shell.Q<Button>("restart").clicked += () => Run(() => LeavePaused(true));
            _shell.Q<Button>("leave").clicked += () => Run(() => LeavePaused(false));
            _shell.Q<Button>("pause").clicked += () =>
            {
                if (_machine.IsInState<GameplayState>()) _hud.RequestPause();
            };
            _shell.Q<Button>("resume").clicked += Resume;
            _shell.Q<Button>("input-mode").clicked += ChangeInput;
            _shell.Q<Button>("calibrate").clicked += Calibrate;
            _steering = new SteeringPanel(_shell, _input, _sensors, _save, _settings, _words);
            var recoveryLanguage = _shell.Q<Button>("recovery-language");
            recoveryLanguage.clicked += () =>
            {
                if (_machine.CurrentState is not BootState boot || boot.LoadError == null) return;
                _words.Apply(_shell, _words.Next);
                _shell.Q<Label>("load-message").text = _words.Error(boot.LoadError);
                recoveryLanguage.Focus();
            };
            var language = _shell.Q<Button>("language");
            language.clicked += () =>
            {
                _save.CurrentData.Settings.Locale = _words.Next;
                _words.Apply(_shell, _save.CurrentData.Settings.Locale);
                RefreshLabels();
                RefreshControls();
                language.Focus();
            };
            _shell.RegisterCallback<FocusInEvent>(RevealFocus);
            _orientation = Screen.orientation;
            _shell.Q<Button>("comfort").clicked += () =>
            {
                _shell.Q<Toggle>("larger-text").value = true;
                _shell.Q<Toggle>("high-contrast").value = true;
                _shell.Q<Toggle>("reduce-motion").value = true;
            };
            _shell.Q<Toggle>("invert-tilt").RegisterValueChangedCallback(evt =>
                _sensors.InvertTiltY = _save.CurrentData.Settings.InvertTiltY = evt.newValue);
            _shell.Q<Button>("hand").clicked += () =>
            {
                var prefs = _save.CurrentData.Settings;
                prefs.Hand = (Mathf.Clamp(prefs.Hand, 0, 2) + 1) % 3;
                if (prefs.Hand != 0 && Array.IndexOf(_input.GetAvailableProviders(), "Touch Joystick") >= 0)
                {
                    _settings.InputMode = "Touch Joystick";
                    prefs.TouchProfile = _sensors.TouchProfile = Beatitude.Systems.Settings.SteeringProfile.ShortReach;
                }
                RefreshReadability();
                RefreshControls();
            };
            _shell.Q<Toggle>("diagnostics").RegisterValueChangedCallback(evt =>
                _save.CurrentData.Analytics.AnalyticsConsentGranted = evt.newValue);
            _shell.Q<Toggle>("haptics").RegisterValueChangedCallback(evt => _settings.HapticsEnabled = evt.newValue);
            _shell.Q<Toggle>("larger-text").RegisterValueChangedCallback(evt =>
            {
                _save.CurrentData.Settings.LargerText = evt.newValue;
                RefreshReadability();
            });
            _shell.Q<Toggle>("high-contrast").RegisterValueChangedCallback(evt =>
            {
                _save.CurrentData.Settings.HighContrast = evt.newValue;
                RefreshReadability();
            });
            _shell.Q<Toggle>("reduce-motion").RegisterValueChangedCallback(evt =>
            {
                _settings.ReducedMotion = evt.newValue;
                RefreshVoidPreference();
            });
            var volume = _shell.Q<Slider>("volume");
            volume.RegisterValueChangedCallback(evt =>
            {
                _settings.MasterVolume = evt.newValue;
                volume.label = $"{_words["sound"]}  {evt.newValue:P0}";
            });
            _shell.Q<Button>("back").clicked += () => Run(() => CloseControls(_calibrateBeforePlay));
            _shell.Q<Button>("cancel-journey").clicked += () => Run(() => CloseControls(false));
            _shell.RegisterCallback<NavigationCancelEvent>(HandleCancel);
            _machine.StateChanged += StateChanged;
            FitScreen();
            ShowState();
        }

        private bool NeedsCalibration => _input.ActiveProvider switch
        {
            GyroscopeInputProvider => !_calibration.IsCalibrated,
            AccelerometerInputProvider accelerometer => !accelerometer.IsCalibrated,
            _ => false
        };

        private void Begin(bool daily, MazeChallenge challenge = null, MazeBest rival = null) =>
            Run(() => StartSelected(daily, challenge, rival));

        private async Task StartSelected(bool daily, MazeChallenge challenge, MazeBest rival,
            GardenBoard garden = null, CampaignPuzzle puzzle = null, FinaleLayout layout = null)
        {
            _showingChallenges = _showingOnline = false;
            if (layout != null) _plan.SelectWorkshop(layout);
            else if (puzzle != null) _plan.SelectPuzzle(puzzle);
            else if (garden != null) _plan.SelectGarden(garden);
            else if (challenge == null) _plan.Select(daily, DateTime.UtcNow);
            else _plan.SelectChallenge(challenge, rival);
            _lostInput = false;
            if (NeedsCalibration || !_input.IsAvailable)
            {
                _calibrateBeforePlay = true;
                OpenControls();
            }
            else await _menu.StartJourneyAsync();
        }

        private void Resume()
        {
            if (!_input.IsAvailable || NeedsCalibration)
            {
                OpenControls();
                return;
            }
            _lostInput = false;
            _pause.ResumeGameplayAsync().Forget();
        }

        private void OpenControls()
        {
            _editingControls = true;
            _shell.Q<Label>("controls-error").AddToClassList("hidden");
            _shell.Q<ScrollView>("preferences").scrollOffset = Vector2.zero;
            _calibration.OnEnterAsync().Forget();
            ShowState();
        }

        private async Task CloseControls(bool startJourney)
        {
            if (startJourney && (!_input.IsAvailable || NeedsCalibration || _calibration.CurrentPhase == CalibrationScreen.CalibrationPhase.SamplingCountdown)) return;
            var controls = _shell.Q("controls");
            controls.SetEnabled(false);
            try { await _settings.SaveAsync(); }
            finally { controls.SetEnabled(true); }
            bool wasStartingJourney = _calibrateBeforePlay;
            _editingControls = false;
            _calibrateBeforePlay = false;
            await _calibration.OnExitAsync();
            if (startJourney) await _menu.StartJourneyAsync();
            else
            {
                ShowState();
                if (!wasStartingJourney)
                    _shell.Q<Button>(_machine.IsInState<PausedState>() ? "pause-controls" : "menu-controls").Focus();
            }
        }

        private void OpenReview(MazeChallenge board)
        {
            if (_busy || !_review.Open(board, Chapters, _settings.ReducedMotion, bestOnly: _showingChallenges)) return;
            var practice = _shell.Q<Button>("review-practice");
            practice.text = _words["sectionPractice"];
            practice.EnableInClassList("hidden", _showingChallenges || _review.SectionStart < 0 ||
                _machine.CurrentState is not LevelCompleteState result || result.SaveFailed || _plan.Practice == null);
            _showingReview = true;
            ShowState();
        }

        private void CloseReview()
        {
            _review.Pause();
            _showingReview = false;
            ShowState();
            _shell.Q<Button>(_showingChallenges ? "watch-run" : "review-result").Focus();
        }

        private void CloseOnline()
        {
            if (_online.Busy) return;
            _showingOnline = false;
            ShowState();
            _shell.Q<Button>("open-online").Focus();
        }

        private void CloseChallenges()
        {
            _showingChallenges = false;
            ShowState();
            _shell.Q<Button>("challenges").Focus();
        }

        private void CloseMap() => Run(() => LeaveAtlas(false, null));

        private async Task LeaveAtlas(bool play, MazeChallenge maze, CampaignPuzzle puzzle = null)
        {
            if (_atlas.HasEdits)
            {
                var map = _shell.Q("map");
                map.SetEnabled(false);
                try
                {
                    if (!(await _save.SaveResultAsync(_save.CurrentData)).IsSuccess)
                    {
                        _shell.Q<Label>("atlas-error").RemoveFromClassList("hidden");
                        return;
                    }
                }
                finally { map.SetEnabled(true); }
            }
            if (_atlas.Music.IsOpen) _atlas.Music.Toggle();
            _showingMap = false;
            if (play) await StartSelected(false, maze, null, puzzle: puzzle);
            else
            {
                ShowState();
                _shell.Q<Button>("chapter").Focus();
            }
        }

        private void HandleCancel(NavigationCancelEvent evt)
        {
            if (_showingReview) CloseReview();
            else if (_showingOnline) CloseOnline();
            else if (_showingChallenges) CloseChallenges();
            else if (_showingMap && _atlas.Music.IsOpen)
            {
                _atlas.Music.Toggle();
                _shell.Q<Button>("open-music").Focus();
            }
            else if (_showingMap) CloseMap();
            else if (_editingControls) Run(() => CloseControls(false));
            else if (_machine.IsInState<PausedState>()) Resume();
            else if (_machine.IsInState<GameplayState>()) _hud.RequestPause();
            else return;
            evt.StopPropagation();
        }

        private void Calibrate()
        {
            if (_input.ActiveProvider is AccelerometerInputProvider accelerometer)
            {
                bool success = accelerometer.Calibrate();
                RefreshControls();
                if (!success) _shell.Q<Label>("input-guide").text = _words["noGravity"];
                return;
            }
            if (_input.ActiveProvider is GyroscopeInputProvider)
            {
                _lastSensorUpdate = AttitudeSensor.current?.lastUpdateTime ?? 0d;
                _lastValidReadingTime = Time.realtimeSinceStartup;
                _calibration.BeginSampling();
                RefreshControls();
            }
        }

        private void ChangeInput()
        {
            var available = _input.GetAvailableProviders();
            if (available.Length == 0) return;
            int next = (Array.IndexOf(available, _input.ActiveProviderName) + 1) % available.Length;
            _settings.InputMode = available[next];
            _calibration.OnEnterAsync().Forget();
            RefreshControls();
        }

        private async Task RetryLoad()
        {
            if (!(_machine.CurrentState is BootState boot)) return;
            var retry = _shell.Q<Button>("retry-load");
            retry.SetEnabled(false);
            try { await boot.OnEnterAsync(CancellationToken.None); }
            finally { retry.SetEnabled(true); }
            if (boot.LoadError == null) await _machine.ReplaceStateAsync<MainMenuState>();
            else ShowState();
        }

        private bool _retryDeparture;

        private async Task LeavePaused(bool restart)
        {
            if (!_machine.IsInState<PausedState>()) return;
            bool practice = _plan.Practicing;
            bool reviewing = practice && _plan.Practice.FromReview;
            if (!practice && (restart || _plan.Campaign))
            {
                if (_retryDeparture) _plan.SaveAttempt();
                else _plan.Restart();
                _retryDeparture = _plan.Campaign && !await _plan.AttemptWrite;
                var error = _shell.Q<Label>("attempt-error");
                error.text = _words["saveError"];
                error.EnableInClassList("hidden", !_retryDeparture);
                if (_retryDeparture) return;
            }
            await _machine.PopStateAsync();
            await _machine.ReplaceStateAsync<MainMenuState>();
            if (!restart) return;
            // A results replay belongs to a maze already cleared. Restart it as a rematch.
            if (reviewing && !_plan.SelectReplay()) return;
            await _menu.StartJourneyAsync();
        }

        private async void Run(Func<Task> action)
        {
            if (_busy) return;
            _busy = true;
            try { await action(); }
            catch (System.IO.IOException)
            {
                var error = _shell.Q<Label>("controls-error");
                error.text = _words["saveControls"];
                error.RemoveFromClassList("hidden");
            }
            finally { _busy = false; }
        }

        private void StateChanged(IGameState from, IGameState to) => ShowState();

        private static void RevealFocus(FocusInEvent evt)
        {
            if (!(evt.target is VisualElement control)) return;
            var scroll = control.GetFirstAncestorOfType<ScrollView>();
            if (scroll == null || !scroll.contentContainer.Contains(control)) return;
            // Wait for text wrapping and focus styles to settle before scrolling.
            control.schedule.Execute(() =>
            {
                if (control.panel?.focusController.focusedElement == control &&
                    scroll.contentContainer.Contains(control)) scroll.ScrollTo(control);
            });
        }

        private void RefreshReadability()
        {
            var settings = _save.CurrentData.Settings;
            _shell.EnableInClassList("large-type", settings.LargerText);
            _shell.EnableInClassList("strong-contrast", settings.HighContrast);
            _shell.EnableInClassList("hand-left", settings.Hand == 1);
            _shell.EnableInClassList("hand-right", settings.Hand == 2);
            _shell.Q<Toggle>("larger-text").SetValueWithoutNotify(settings.LargerText);
            _shell.Q<Toggle>("high-contrast").SetValueWithoutNotify(settings.HighContrast);
        }

        private void ShowState()
        {
            if (_machine.CurrentState is not BootState bootError || bootError.LoadError == null || !_words.Applied)
                _words.Apply(_shell, _save.CurrentData.Settings.Locale);
            RefreshReadability();
            string page = _machine.CurrentState switch
            {
                BootState boot when boot.LoadError != null => "load-error",
                GameplayState => "hud",
                PausedState => "pause-page",
                LevelCompleteState => "result",
                _ => "menu"
            };
            if (_editingControls) page = "controls";
            if (_showingMap) page = "map";
            if (_showingChallenges) page = _showingOnline ? "online" : "challenges-page";
            if (_showingReview) page = "review";
            _shell.Q<Button>("challenges").SetEnabled(_machine.IsInState<MainMenuState>());
            _shell.Q<Button>("chapter").SetEnabled(_machine.IsInState<MainMenuState>());
            EndBoardInput();
            if (page == "hud")
            {
                _retryDeparture = false;
                _shell.Q<Label>("attempt-error").AddToClassList("hidden");
                _readingTime = Time.realtimeSinceStartup;
                _input.Enable(); // Clear the previous gesture or sensor history on entry and resume.
            }
            var connection = _shell.Q<Label>("connection");
            connection.EnableInClassList("hidden", !_lostInput);
            connection.text = _words["interrupted"];
            _shell.Q<Button>("daily").SetEnabled(_machine.IsInState<MainMenuState>());
            if (_machine.CurrentState is BootState bootState) _shell.Q<Label>("load-message").text = _words.Error(bootState.LoadError);
            foreach (var child in _shell.Children()) child.EnableInClassList("hidden", child.name != page);
            _shell.Q<Button>("play").SetEnabled(_machine.IsInState<MainMenuState>());
            _shell.Q<Button>("menu-controls").SetEnabled(_machine.IsInState<MainMenuState>());
            RefreshLabels();
            if (page == "pause-page") _practice.Refresh();
            if (_editingControls)
            {
                RefreshControls();
                var first = _shell.Q<Button>(_calibrateBeforePlay ? "calibrate" : "input-mode");
                if (first.enabledInHierarchy) first.Focus();
                else _shell.Q<Button>("language").Focus();
            }
            else if (_showingReview) _shell.Q<Button>("review-toggle").Focus();
            else if (_showingOnline) _shell.Q<Button>("weekly-play").Focus();
            else if (_showingChallenges) _shell.Q<Button>("shuffle").Focus();
            else if (_showingMap)
            {
                int current = _progress.CurrentLevel;
                _atlas.Open(current);
                _shell.Q<Label>("atlas-error").AddToClassList("hidden");
                var totals = _save.CurrentData.Analytics;
                _shell.Q<Label>("map-stats").text = totals.AnalyticsConsentGranted
                    ? _words.Format("journeyClears", totals.TotalMazesCompleted, totals.TotalPlayTimeSeconds / 60f)
                    : _words.Format("journeyIndex", current + 1);
                _shell.Q<Button>("close-map").Focus();
            }
            else if (_machine.IsInState<MainMenuState>()) _shell.Q<Button>("play").Focus();
            else if (page == "load-error") _shell.Q<Button>("retry-load").Focus();
            else if (page == "pause-page") _shell.Q<Button>("resume").Focus();
            else if (page == "result") _shell.Q<Button>("continue").Focus();
            else if (page == "hud") _shell.Q<Button>("pause").Focus();
        }

        private void RefreshLabels()
        {
            if (_shell == null) return;
            int level = _progress.CurrentLevel;
            _shell.Q<Button>("chapter").text = $"{Chapters[level / 5 % 5].ToUpperInvariant()}    /    {_words["map"]}";
            var puzzle = CampaignPuzzle.Saved(level, _save.CurrentData.Progression.AttemptBoard);
            _shell.Q<Label>("welcome").text = _plan.StartError != null ? _words["chapterFail"] : (puzzle == null ? _words["welcome"] :
                puzzle.Finale ? _words.Format("finale", puzzle.Title) : _words.Format("maze", level + 1) + "   ·   " + puzzle.Title);
            _shell.Q<Button>("daily").text = _plan.CompletedToday ? _words["daily"] + $" · {_plan.Streak}d" : _words["daily"];
            int index = 0;
            foreach (var step in _shell.Q("journey").Children())
            {
                step.EnableInClassList("passed", index < level % 5);
                step.EnableInClassList("current", index++ == level % 5);
            }
            _shell.Q<Button>("play").text = _progress.CurrentLevel == 0 ? _words["play"] : _words["continueJourney"];
            _run.RefreshLabels();
        }

        private void BindMix(string key, Action<float> set)
        {
            var control = _shell.Q<Slider>(key);
            control.RegisterValueChangedCallback(evt =>
            {
                set(evt.newValue);
                control.label = $"{_words[key]}  {evt.newValue:P0}";
            });
        }

        private void RefreshVoidPreference()
        {
            var toggle = _shell.Q<Toggle>("show-full-void");
            toggle.SetValueWithoutNotify(!_plan.UseLantern);
            toggle.SetEnabled(!_settings.ReducedMotion);
        }

        private void RefreshControls()
        {
            var music = _shell.Q<Slider>("music");
            music.SetValueWithoutNotify(_settings.MusicVolume);
            music.label = $"{_words["music"]}  {_settings.MusicVolume:P0}";
            var fx = _shell.Q<Slider>("effects");
            fx.SetValueWithoutNotify(_settings.SfxVolume);
            fx.label = $"{_words["effects"]}  {_settings.SfxVolume:P0}";
            _shell.Q<Toggle>("haptics").SetValueWithoutNotify(_settings.HapticsEnabled);
            _shell.Q<Toggle>("reduce-motion").SetValueWithoutNotify(_settings.ReducedMotion);
            var volume = _shell.Q<Slider>("volume");
            volume.SetValueWithoutNotify(_settings.MasterVolume);
            volume.label = $"{_words["sound"]}  {_settings.MasterVolume:P0}";
            bool tilt = _input.ActiveProvider is GyroscopeInputProvider || _input.ActiveProvider is AccelerometerInputProvider;
            _shell.Q<Button>("comfort").text = _words["comfort"];
            _shell.Q<Button>("hand").text = _words["hand" + Mathf.Clamp(_save.CurrentData.Settings.Hand, 0, 2)];
            var invert = _shell.Q<Toggle>("invert-tilt");
            invert.label = _words["invert"];
            invert.SetValueWithoutNotify(_sensors.InvertTiltY);
            invert.EnableInClassList("hidden", !tilt);
            _steering.Refresh();
            _shell.Q<Toggle>("show-ghost").SetValueWithoutNotify(_save.CurrentData.Settings.ShowGhost);
            _shell.Q<Toggle>("hint-via-crystals").SetValueWithoutNotify(_plan.HintViaCrystals);
            RefreshVoidPreference();
            _shell.Q<Toggle>("diagnostics").SetValueWithoutNotify(_save.CurrentData.Analytics.AnalyticsConsentGranted);
            bool sampling = _calibration.CurrentPhase == CalibrationScreen.CalibrationPhase.SamplingCountdown;
            _tiltPreview.Show(tilt && !sampling && _input.IsAvailable && !NeedsCalibration);
            var guide = _shell.Q<Label>("input-guide");
            guide.text = _run.MovementGuide();
            if (!_input.IsAvailable) guide.text = _words["disconnected"];
            else if (tilt) guide.text = sampling ? _words["sampling"]
                : NeedsCalibration ? _words["calibrationHelp"]
                : _words["calibrated"];
            var mode = _shell.Q<Button>("input-mode");
            mode.text = _words["input"] + "   ·   " + _words["input" + _input.ActiveProviderName];
            mode.SetEnabled(_input.GetAvailableProviders().Length > 1 || !_input.IsAvailable);
            var calibrate = _shell.Q<Button>("calibrate");
            calibrate.EnableInClassList("hidden", !tilt);
            calibrate.SetEnabled(!sampling && _input.IsAvailable);
            calibrate.text = NeedsCalibration ? _words["calibrate"] : _words["recalibrate"];
            var done = _shell.Q<Button>("back");
            done.text = _calibrateBeforePlay ? _words["play"] : _words["back"];
            done.SetEnabled(!_calibrateBeforePlay || (_input.IsAvailable && !NeedsCalibration && !sampling));
            _shell.Q<Button>("cancel-journey").EnableInClassList("hidden", !_calibrateBeforePlay);
        }

        private void Update()
        {
            if (_shell == null) return;
            if (_showingMap) _atlas.Music.Tick();
            if (_showingReview) _review.Tick(Time.unscaledDeltaTime);
            if (_orientation != Screen.orientation)
            {
                _orientation = Screen.orientation;
                EndBoardInput();
                _calibration.OrientationChanged();
                _input.OrientationChanged();
                if (_editingControls) RefreshControls();
                if (NeedsCalibration && _machine.IsInState<GameplayState>()) { _hud.RequestPause(); return; }
            }
            if (_screenSize.x != Screen.width || _screenSize.y != Screen.height || _safeArea != Screen.safeArea) FitScreen();
            if (_machine.IsInState<GameplayState>())
            {
                _run.Tick();
                Sensor sensorInput = _input.ActiveProvider switch
                {
                    GyroscopeInputProvider => AttitudeSensor.current,
                    AccelerometerInputProvider => (Sensor)GravitySensor.current ?? Accelerometer.current,
                    _ => null
                };
                if (sensorInput != null && sensorInput.lastUpdateTime != _lastReading)
                {
                    _lastReading = sensorInput.lastUpdateTime;
                    _readingTime = Time.realtimeSinceStartup;
                }
                _lostInput = !_input.IsAvailable || NeedsCalibration || (sensorInput != null && Time.realtimeSinceStartup - _readingTime > .75f);
                if (_lostInput) _hud.RequestPause();
            }
            if (!_editingControls) return;
            _tiltPreview.Tick();
            if (_calibration.CurrentPhase != CalibrationScreen.CalibrationPhase.SamplingCountdown) return;
            if (AttitudeSensor.current == null)
            {
                _calibration.OnEnterAsync().Forget();
                RefreshControls();
                _shell.Q<Label>("input-guide").text = _words["sensorGone"];
                return;
            }
            var sensor = AttitudeSensor.current;
            if (sensor.lastUpdateTime != _lastSensorUpdate)
            {
                _lastSensorUpdate = sensor.lastUpdateTime;
                float before = _calibration.SamplingProgress;
                _calibration.SubmitAttitudeSample(sensor.attitude.ReadValue());
                if (_calibration.SamplingProgress > before) _lastValidReadingTime = Time.realtimeSinceStartup;
            }
            if (_calibration.CurrentPhase != CalibrationScreen.CalibrationPhase.Confirmed &&
                Time.realtimeSinceStartup - _lastValidReadingTime >= 4f)
            {
                _calibration.OnEnterAsync().Forget();
                RefreshControls();
                _shell.Q<Label>("input-guide").text = _words["sensorTimeout"];
                _shell.Q<Button>("calibrate").Focus();
                return;
            }
            if (_calibration.CurrentPhase == CalibrationScreen.CalibrationPhase.Confirmed)
            {
                RefreshControls();
                _shell.Q<Button>("back").Focus();
            }
        }

        private void BindBoardInput(VisualElement board)
        {
            _boardInput = board;
            board.pickingMode = PickingMode.Position;
            // UI Toolkit positions use the scaled panel and a top-left origin.
            Vector2 ScreenPoint(Vector2 position)
            {
                var size = board.panel.visualTree.contentRect.size;
                return new Vector2(position.x * Screen.width / size.x, (1f - position.y / size.y) * Screen.height);
            }

            board.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target != board || evt.button != 0 ||
                    _input.ActiveProvider is not TouchJoystickInputProvider touch) return;
                if (touch.BeginDrag(evt.pointerId, ScreenPoint(evt.position), Screen.dpi))
                    board.CapturePointer(evt.pointerId);
            });
            board.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (_input.ActiveProvider is TouchJoystickInputProvider touch && touch.ActivePointer == evt.pointerId)
                    touch.MoveDrag(evt.pointerId, ScreenPoint(evt.position));
            });
            board.RegisterCallback<PointerUpEvent>(evt => EndBoardInput(evt.pointerId));
            board.RegisterCallback<PointerCancelEvent>(evt => EndBoardInput(evt.pointerId));
            board.RegisterCallback<PointerCaptureOutEvent>(evt => EndBoardInput(evt.pointerId));
        }

        private void EndBoardInput(int? pointer = null)
        {
            if (_input?.ActiveProvider is not TouchJoystickInputProvider touch ||
                touch.ActivePointer is not int active || (pointer.HasValue && pointer != active)) return;
            touch.CancelDrag();
            if (_boardInput.HasPointerCapture(active)) _boardInput.ReleasePointer(active);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            EndBoardInput();
            if (_machine != null && _machine.IsInState<GameplayState>()) _hud.RequestPause();
        }

        private ScreenOrientation _orientation;

        private void FitScreen()
        {
            _screenSize = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            _safeArea = Screen.safeArea;
            bool wide = _screenSize.x > _screenSize.y;
            _panel.referenceResolution = wide ? new Vector2Int(800, 440) : new Vector2Int(400, 720);
            _shell.EnableInClassList("wide", wide);
            var parent = _shell.parent;
            if (!(parent.contentRect.width > 0f && parent.contentRect.height > 0f)) return;
            float x = parent.contentRect.width / _screenSize.x, y = parent.contentRect.height / _screenSize.y;
            _shell.style.marginLeft = _safeArea.xMin * x;
            _shell.style.marginRight = (_screenSize.x - _safeArea.xMax) * x;
            _shell.style.marginBottom = _safeArea.yMin * y;
            _shell.style.marginTop = (_screenSize.y - _safeArea.yMax) * y;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) EndBoardInput();
            if (paused && _machine != null && (_machine.IsInState<GameplayState>() || _machine.IsInState<PausedState>()))
                _plan.SaveAttempt();
            if (paused && _showingReview) _review.Pause();
            if (paused && _machine != null && _machine.IsInState<GameplayState>()) _hud.RequestPause();
        }

        private void OnDestroy()
        {
            if (_machine != null) _machine.StateChanged -= StateChanged;
            _online?.Dispose();
            _run?.Dispose();
            if (_panel != null) Destroy(_panel);
        }
    }
}
