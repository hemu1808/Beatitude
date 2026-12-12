using System;
using System.Threading;
using System.Threading.Tasks;
using Beatitude.Core.GameState;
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
        private static readonly string[] Chapters = { "Stone Sanctuary", "Hanging Garden", "Crystal Cavern", "Obsidian Void", "Cloud Citadel" };
        private IGameStateMachine _machine;
        private bool _lostInput;
        private double _lastReading;
        private float _readingTime;
        private IProgressionService _progress;
        private ISettingsService _settings;
        private InputRouter _input;
        private CalibrationScreen _calibration;
        private MainMenuScreen _menu;
        private GameplayHUDScreen _hud;
        private PauseScreen _pause;
        private PanelSettings _panel;
        private VisualElement _shell;
        private IDisposable _events;
        private bool _showingMap;
        private bool _editingControls;
        private bool _busy;
        private bool _calibrateBeforePlay;
        private int _totalCrystals;
        private double _lastSensorUpdate;
        private float _lastValidReadingTime;
        private int _pickups;
        private int _maze;
        private Rect _safeArea;
        private Vector2Int _screenSize;
        private LevelCompletedEvent _result;

        [Inject]
        public void Construct(SensorSettings sensors, Beatitude.Systems.Save.ISaveService save,
            JourneyPlan plan, IGameStateMachine machine, IProgressionService progress, ISettingsService settings,
            InputRouter input, MainMenuScreen menu, GameplayHUDScreen hud, PauseScreen pause, CalibrationScreen calibration,
            ISubscriber<MazeGeneratedEvent> maze, ISubscriber<CollectiblePickedUpEvent> pickups,
            ISubscriber<LevelCompletedEvent> completed)
        {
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

        private void Start()
        {
            var document = GetComponent<UIDocument>();
            _panel = Instantiate(document.panelSettings);
            document.panelSettings = _panel;
            _shell = document.rootVisualElement.Q("shell");
            document.rootVisualElement.RegisterCallback<GeometryChangedEvent>(_ => FitScreen());
            _shell.Q<Button>("play").clicked += () => Begin(false);
            _shell.Q<Button>("daily").clicked += () => Begin(true);
            _shell.Q<Button>("chapter").clicked += () => { _showingMap = true; ShowState(); };
            _shell.Q<Button>("close-map").clicked += CloseMap;
            _shell.Q<Button>("retry-load").clicked += () => Run(RetryLoad);
            _shell.Q<Button>("menu-controls").clicked += OpenControls;
            _shell.Q<Button>("pause-controls").clicked += OpenControls;
            _shell.Q<Button>("restart").clicked += () => Run(() => LeavePaused(true));
            _shell.Q<Button>("leave").clicked += () => Run(() => LeavePaused(false));
            _shell.Q<Button>("pause").clicked += _hud.RequestPause;
            _shell.Q<Button>("resume").clicked += Resume;
            _shell.Q<Button>("input-mode").clicked += ChangeInput;
            _shell.Q<Button>("calibrate").clicked += Calibrate;
            var deadZone = _shell.Q<Slider>("dead-zone");
            deadZone.RegisterValueChangedCallback(evt =>
            {
                _sensors.DeadZone = evt.newValue;
                _save.CurrentData.Settings.DeadZone = evt.newValue;
                deadZone.label = $"Tilt dead zone  {evt.newValue:P0}";
            });
            _shell.Q<Toggle>("diagnostics").RegisterValueChangedCallback(evt =>
                _save.CurrentData.Analytics.AnalyticsConsentGranted = evt.newValue);
            _shell.Q<Toggle>("haptics").RegisterValueChangedCallback(evt => _settings.HapticsEnabled = evt.newValue);
            _shell.Q<Toggle>("reduce-motion").RegisterValueChangedCallback(evt => _settings.ReducedMotion = evt.newValue);
            var volume = _shell.Q<Slider>("volume");
            volume.RegisterValueChangedCallback(evt =>
            {
                _settings.MasterVolume = evt.newValue;
                volume.label = $"Sound  {evt.newValue:P0}";
            });
            var sensitivity = _shell.Q<Slider>("sensitivity");
            sensitivity.RegisterValueChangedCallback(evt =>
            {
                _settings.GyroSensitivity = evt.newValue;
                sensitivity.label = $"Sensitivity  {evt.newValue:0.0}×";
            });
            _shell.Q<Button>("back").clicked += () => Run(() => CloseControls(_calibrateBeforePlay));
            _shell.Q<Button>("cancel-journey").clicked += () => Run(() => CloseControls(false));
            _shell.RegisterCallback<NavigationCancelEvent>(HandleCancel);
            _shell.Q<Button>("continue").clicked += () => Run(Continue);
            _shell.Q<Button>("home").clicked += () => Run(() => _machine.ReplaceStateAsync<MainMenuState>());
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

        private void Begin(bool daily)
        {
            if (_busy) return;
            _plan.Select(daily, DateTime.UtcNow);
            _lostInput = false;
            if (NeedsCalibration || !_input.IsAvailable)
            {
                _calibrateBeforePlay = true;
                OpenControls();
            }
            else Run(() => _menu.StartJourneyAsync().AsTask());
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
            await _settings.SaveAsync();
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

        private void CloseMap()
        {
            _showingMap = false;
            ShowState();
            _shell.Q<Button>("chapter").Focus();
        }

        private void HandleCancel(NavigationCancelEvent evt)
        {
            if (_showingMap) CloseMap();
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
                if (!success) _shell.Q<Label>("input-guide").text = "No gravity reading yet. Hold steady and try again, or switch input.";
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
            await boot.OnEnterAsync(CancellationToken.None);
            if (boot.LoadError == null) await _machine.ReplaceStateAsync<MainMenuState>();
            else ShowState();
        }

        private async Task LeavePaused(bool restart)
        {
            if (!_machine.IsInState<PausedState>()) return;
            await _machine.PopStateAsync();
            await _machine.ReplaceStateAsync<MainMenuState>();
            if (!restart) return;
            _plan.Restart();
            await _menu.StartJourneyAsync();
        }

        private async Task Continue()
        {
            if (_machine.CurrentState is LevelCompleteState results && results.SaveFailed)
            {
                await results.OnEnterAsync(CancellationToken.None);
                RefreshLabels();
                if (results.SaveFailed) return;
            }
            if (_plan.Daily) await _machine.ReplaceStateAsync<MainMenuState>();
            else await _machine.ReplaceStateAsync<GameplayState>();
        }

        private async void Run(Func<Task> action)
        {
            if (_busy) return;
            _busy = true;
            try { await action(); }
            catch (System.IO.IOException)
            {
                var error = _shell.Q<Label>("controls-error");
                error.text = "Could not save controls. Check free space and try again.";
                error.RemoveFromClassList("hidden");
            }
            finally { _busy = false; }
        }

        private void StateChanged(IGameState from, IGameState to) => ShowState();

        private void ShowState()
        {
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
            _shell.Q<Button>("chapter").SetEnabled(_machine.IsInState<MainMenuState>());
            if (page == "hud")
            {
                _readingTime = Time.realtimeSinceStartup;
                if (_input.ActiveProvider is TouchJoystickInputProvider touch) touch.Enable();
            }
            var connection = _shell.Q<Label>("connection");
            connection.EnableInClassList("hidden", !_lostInput);
            connection.text = "Input interrupted. Open Controls to switch or recalibrate.";
            _shell.Q<Button>("daily").SetEnabled(_machine.IsInState<MainMenuState>());
            if (_machine.CurrentState is BootState bootState) _shell.Q<Label>("load-message").text = bootState.LoadError;
            foreach (var child in _shell.Children()) child.EnableInClassList("hidden", child.name != page);
            _shell.Q<Button>("play").SetEnabled(_machine.IsInState<MainMenuState>());
            _shell.Q<Button>("menu-controls").SetEnabled(_machine.IsInState<MainMenuState>());
            RefreshLabels();
            if (_editingControls)
            {
                RefreshControls();
                var first = _shell.Q<Button>(_calibrateBeforePlay ? "calibrate" : "input-mode");
                if (first.enabledInHierarchy) first.Focus();
                else _shell.Q<Slider>("sensitivity").Focus();
            }
            else if (_showingMap)
            {
                int current = _progress.CurrentLevel;
                for (int i = 0; i < Chapters.Length; i++)
                {
                    int completed = Mathf.Clamp(current - i * 5, 0, 5);
                    var label = _shell.Q<Label>("region-" + i);
                    label.text = $"{i + 1:00}   {Chapters[i]}      " + (current < i * 5 ? "Locked" : $"{completed} / 5");
                    label.EnableInClassList("here", i == current / 5 % 5);
                }
                var totals = _save.CurrentData.Analytics;
                _shell.Q<Label>("map-stats").text = totals.AnalyticsConsentGranted
                    ? $"{totals.TotalMazesCompleted} clears   ·   {totals.TotalPlayTimeSeconds / 60f:0.0} min played"
                    : $"Journey  ·  Maze {current + 1:00}";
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
            _shell.Q<Button>("chapter").text = $"{Chapters[level / 5 % 5].ToUpperInvariant()}    /    MAP";
            _shell.Q<Label>("welcome").text = _plan.StartError ?? "Guide the pearl to the golden arch.";
            _shell.Q<Button>("daily").text = _plan.CompletedToday ? $"Daily  ·  {_plan.Streak}d streak" : "Daily maze";
            int index = 0;
            foreach (var step in _shell.Q("journey").Children())
            {
                step.EnableInClassList("passed", index < level % 5);
                step.EnableInClassList("current", index++ == level % 5);
            }
            _shell.Q<Button>("play").text = _progress.CurrentLevel == 0 ? "Play" : "Continue journey";
            RefreshHud();
            _shell.Q<Label>("hint").text = MovementGuide() + " " + FeatureGuide();
            _shell.Q<Label>("finished-maze").text = _plan.Daily ? "DAILY MAZE" : $"MAZE {_result.LevelIndex + 1:00}";
            _shell.Q<Label>("score").text = $"{_result.Score:N0} points";
            _shell.Q<Label>("result-stats").text = $"{_result.CompletionTimeSeconds:0.0} s   ·   {_result.MovesUsed} moves\n{_result.CollectiblesFound} / {_result.CollectiblesTotal} crystals   ·   Par {_result.OptimalLength}";
            bool failed = _machine.CurrentState is LevelCompleteState state && state.SaveFailed;
            _shell.Q<Label>("save-status").EnableInClassList("hidden", !failed);
            _shell.Q<Label>("save-status").text = "Could not save progress. Free some space and retry.";
            _shell.Q<Button>("continue").text = failed ? "Retry save" : _plan.Daily ? "Finish" : "Next maze";
            _shell.Q<Button>("home").EnableInClassList("hidden", _plan.Daily);
            _shell.Q<Button>("home").SetEnabled(!failed);
        }

        private string FeatureGuide() => (_plan.Daily ? 1 : _maze / 5 % 5) switch
        {
            1 => "Roll over the gold diamond to open a passage.",
            2 => "The blue diamond is slippery.",
            3 => "Violet diamonds make a one-way jump.",
            4 => "Teal pushes. Amber slows.",
            _ => "Reach the golden arch."
        };

        private string MovementGuide() => _input.ActiveProvider switch
        {
            KeyboardInputProvider => "Move with WASD or the arrow keys.",
            TouchJoystickInputProvider => "Drag from anywhere on the board to roll.",
            null => "Connect an input device.",
            _ => "Tilt your device gently to roll."
        };

        private void RefreshHud()
        {
            if (_shell == null) return;
            _shell.Q<Label>("maze-name").text = _plan.Daily ? "DAILY MAZE" : $"MAZE {_maze + 1:00}";
            _shell.Q<Label>("crystals").text = $"Crystals   {_pickups} / {_totalCrystals}";
        }

        private void RefreshControls()
        {
            _shell.Q<Toggle>("haptics").SetValueWithoutNotify(_settings.HapticsEnabled);
            _shell.Q<Toggle>("reduce-motion").SetValueWithoutNotify(_settings.ReducedMotion);
            var volume = _shell.Q<Slider>("volume");
            volume.SetValueWithoutNotify(_settings.MasterVolume);
            volume.label = $"Sound  {_settings.MasterVolume:P0}";
            var sensitivity = _shell.Q<Slider>("sensitivity");
            sensitivity.SetValueWithoutNotify(_settings.GyroSensitivity);
            sensitivity.label = $"Sensitivity  {_settings.GyroSensitivity:0.0}×";
            bool tilt = _input.ActiveProvider is GyroscopeInputProvider || _input.ActiveProvider is AccelerometerInputProvider;
            var zone = _shell.Q<Slider>("dead-zone");
            zone.EnableInClassList("hidden", !tilt);
            zone.SetValueWithoutNotify(_sensors.DeadZone);
            zone.label = $"Tilt dead zone  {_sensors.DeadZone:P0}";
            _shell.Q<Toggle>("diagnostics").SetValueWithoutNotify(_save.CurrentData.Analytics.AnalyticsConsentGranted);
            bool sampling = _calibration.CurrentPhase == CalibrationScreen.CalibrationPhase.SamplingCountdown;
            var guide = _shell.Q<Label>("input-guide");
            guide.text = MovementGuide();
            if (!_input.IsAvailable) guide.text = "Input disconnected. Choose another input.";
            else if (tilt) guide.text = sampling ? "Hold steady while the sensor takes a reading."
                : NeedsCalibration ? "Hold your phone at a comfortable angle, then calibrate."
                : "Tilt calibrated. You’re ready to roll.";
            var mode = _shell.Q<Button>("input-mode");
            mode.text = "Input   ·   " + _input.ActiveProviderName;
            mode.SetEnabled(_input.GetAvailableProviders().Length > 1 || !_input.IsAvailable);
            var calibrate = _shell.Q<Button>("calibrate");
            calibrate.EnableInClassList("hidden", !tilt);
            calibrate.SetEnabled(!sampling && _input.IsAvailable);
            calibrate.text = NeedsCalibration ? "Calibrate tilt" : "Recalibrate tilt";
            var done = _shell.Q<Button>("back");
            done.text = _calibrateBeforePlay ? "Play" : "Done";
            done.SetEnabled(!_calibrateBeforePlay || (_input.IsAvailable && !NeedsCalibration && !sampling));
            _shell.Q<Button>("cancel-journey").EnableInClassList("hidden", !_calibrateBeforePlay);
        }

        private void Update()
        {
            if (_shell == null) return;
            if (_screenSize.x != Screen.width || _screenSize.y != Screen.height || _safeArea != Screen.safeArea) FitScreen();
            if (_machine.IsInState<GameplayState>())
            {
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
                _lostInput = !_input.IsAvailable || (sensorInput != null && Time.realtimeSinceStartup - _readingTime > 4f);
                if (_lostInput) _hud.RequestPause();
            }
            if (!_editingControls || _calibration.CurrentPhase != CalibrationScreen.CalibrationPhase.SamplingCountdown) return;
            if (AttitudeSensor.current == null)
            {
                _calibration.OnEnterAsync().Forget();
                RefreshControls();
                _shell.Q<Label>("input-guide").text = "Tilt sensor disconnected. Choose another input.";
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
                _shell.Q<Label>("input-guide").text = "No tilt readings. Try calibration again or switch input.";
                _shell.Q<Button>("calibrate").Focus();
                return;
            }
            if (_calibration.CurrentPhase == CalibrationScreen.CalibrationPhase.Confirmed)
            {
                RefreshControls();
                _shell.Q<Button>("back").Focus();
            }
        }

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
            if (paused && _machine != null && _machine.IsInState<GameplayState>()) _hud.RequestPause();
        }

        private void OnDestroy()
        {
            if (_machine != null) _machine.StateChanged -= StateChanged;
            _events?.Dispose();
            if (_panel != null) Destroy(_panel);
        }
    }
}
