using System;
using System.Collections;
using System.IO;
using Beatitude.Core.GameState;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.GameState.States;
using Beatitude.Gameplay.Camera;
using Beatitude.Gameplay.Input;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Rendering;
using Beatitude.Infrastructure.DI;
using Beatitude.Systems.Progression;
using Beatitude.Systems.Save;
using Beatitude.Systems.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Beatitude.Tests.PlayMode
{
    public sealed class MainSceneJourneyTests
    {
        private string _directory;
        private Keyboard _keyboard;
        private AttitudeSensor _attitude;
        private Touchscreen _touchscreen;

        [SetUp]
        public void CreateSaveDirectory()
        {
            _directory = Path.Combine(Path.GetTempPath(), "BeatitudeJourney-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [UnityTest]
        public IEnumerator MainScene_PlaysPausesSavesAndReopensAtNextMaze()
        {
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{\"version\":1,\"progression\":{\"currentLevel\":2,\"highestUnlockedLevel\":2},\"settings\":{\"inputMode\":\"Keyboard\"}}");
            _keyboard = InputSystem.AddDevice<Keyboard>();

            yield return LoadMain();
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            Assert.That(root.Resolve<BiomeProgressionTree>().Unlocks.Count, Is.EqualTo(5));
            Assert.That(root.Resolve<MigrationService>().MigrateAndDeserialize("{\"version\":1}").IsFailure);
            Assert.That(root.Resolve<IProgressionService>().CurrentLevel, Is.EqualTo(2));
            var machine = root.Resolve<IGameStateMachine>();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(machine.IsInState<MainMenuState>());
            Submit(screens, "play");
            yield return null;
            var board = Object.FindAnyObjectByType<MeshMazeRenderer3D>();
            Assert.That(board.GeneratedFloorMesh.vertexCount, Is.GreaterThan(0));
            var player = Object.FindAnyObjectByType<PlayerController>();
            var level = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container.Resolve<LevelController>();
            Assert.AreEqual(LevelController.StepSeconds, Time.fixedDeltaTime, .000001f);
            int initialTicks = level.ElapsedTicks;
            var start = player.WorldPosition;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
            for (int i = 0; i < 6; ++i) yield return new WaitForFixedUpdate();
            Assert.That(Vector3.Distance(player.WorldPosition, start), Is.GreaterThan(0.001f));
            Assert.AreEqual(initialTicks + 6, level.ElapsedTicks);

            Submit(screens, "pause");
            var pausedPosition = player.WorldPosition;
            float pausedAt = level.ElapsedTimeSeconds;
            for (int i = 0; i < 4; ++i) yield return new WaitForFixedUpdate();
            Assert.That(machine.IsInState<PausedState>());
            Assert.AreEqual(pausedPosition, player.WorldPosition);
            Assert.AreEqual(pausedAt, level.ElapsedTimeSeconds);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Submit(screens, "resume");
            yield return null;
            Assert.That(machine.IsInState<GameplayState>());

            // Keep the smoke test short while entering the exit through real keyboard and physics input.
            var exit = level.CurrentGrid.EndCell.GetOrElse(default);
            var approach = level.CurrentGrid.GetConnectedNeighbors(exit)[0].neighbor;
            player.TeleportTo(board.GetWorldPosition(approach), approach);
            var direction = Quaternion.Euler(0f, -Camera.main.transform.eulerAngles.y, 0f) *
                (board.GetWorldPosition(exit) - board.GetWorldPosition(approach));
            var heading = new KeyboardState(direction.x > 0 ? Key.D : Key.A, direction.z > 0 ? Key.W : Key.S);
            InputSystem.QueueStateEvent(_keyboard, heading);
            for (int i = 0; i < 70 && !level.IsCompleted; i++) yield return new WaitForFixedUpdate();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return WaitForPage(screens, "result");
            Assert.That(machine.IsInState<LevelCompleteState>());
            Assert.AreEqual(level.ElapsedTicks / 50f, root.Resolve<JourneyPlan>().Race.Finished.Seconds);
            Assert.AreEqual(level.ElapsedTicks, root.Resolve<JourneyPlan>().Race.Finished.CompletionTicks);
            Assert.That(screens.Q("result").ClassListContains("hidden"), Is.False);
            Submit(screens, "continue");
            yield return null;
            Assert.That(machine.IsInState<GameplayState>());
            Assert.That(level.IsCompleted, Is.False);
            yield return LoadMain();
            var reloaded = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            Assert.That(reloaded.Resolve<IProgressionService>().CurrentLevel, Is.EqualTo(3));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Controls_ApplyDuringPlayFitAShortPanelAndPersistAcrossLaunch()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            File.WriteAllText(Path.Combine(_directory, "save.json"), "{\"version\":2,\"progression\":{\"currentLevel\":0},\"settings\":{\"inputMode\":\"Keyboard\",\"gyroSmoothing\":0.7}}");
            yield return LoadMain();
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Submit(screens, "play");
            Submit(screens, "pause");
            Submit(screens, "pause-controls");

            Assert.AreEqual(.7f, root.Resolve<SensorSmoothingFilter>().Alpha, .0001f);
            var controls = screens.Q("controls");
            controls.style.height = 300;
            yield return null;
            yield return null;
            var scroll = screens.Q<ScrollView>("preferences");
            Assert.That(scroll.verticalScroller.highValue, Is.GreaterThan(0f));
            Submit(screens, "language");
            Assert.AreEqual("Listo", screens.Q<Button>("back").text);
            Assert.AreEqual("Alto contraste", screens.Q<Toggle>("high-contrast").label);
            screens.Q<Toggle>("diagnostics").Focus();
            yield return null;
            yield return null;
            Assert.Greater(scroll.scrollOffset.y, 0);
            Submit(screens, "language");
            Assert.AreEqual("Terminé", screens.Q<Button>("back").text);
            var done = screens.Q<Button>("back");
            Assert.That(done.worldBound.yMin, Is.GreaterThanOrEqualTo(scroll.contentViewport.worldBound.yMax - 1f));
            Assert.That(done.worldBound.yMax, Is.LessThanOrEqualTo(controls.worldBound.yMax));

            var camera = Object.FindAnyObjectByType<IsometricCameraController>();
            camera.AddTrauma(0.8f);
            Assert.That(camera.ShakeModel.Trauma, Is.GreaterThan(0f));
            screens.Q<Toggle>("reduce-motion").value = true;
            screens.Q<Toggle>("larger-text").value = true;
            screens.Q<Toggle>("high-contrast").value = true;
            Assert.IsTrue(screens.Q("shell").ClassListContains("large-type"));
            Assert.IsTrue(screens.Q("shell").ClassListContains("strong-contrast"));
            screens.Q<Slider>("sensitivity").value = 1.7f;
            Assert.AreEqual(1.7f, root.Resolve<SensorSettings>().Sensitivity, 0.001f);
            camera.StepCamera(0.02f);
            camera.AddTrauma(0.8f);
            Assert.AreEqual(0f, camera.ShakeModel.Trauma);
            Submit(screens, "back");
            yield return WaitForPage(screens, "pause-page");
            Assert.That(root.Resolve<IGameStateMachine>().IsInState<PausedState>());
            yield return LoadMain();
            var reloaded = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            Assert.That(reloaded.Resolve<ISettingsService>().ReducedMotion);
            var restored = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.AreEqual("Commandes", restored.Q<Button>("menu-controls").text);
            Assert.IsTrue(restored.Q<Toggle>("larger-text").value);
            Assert.IsTrue(restored.Q<Toggle>("high-contrast").value);
            Assert.IsTrue(reloaded.Resolve<JourneyPlan>().HighContrast);
            Assert.AreEqual(1.7f, reloaded.Resolve<SensorSettings>().Sensitivity, 0.001f);
        }

        [UnityTest]
        public IEnumerator TouchSteering_StartsOnlyOnTheBoardAndCancelsOnPause()
        {
            _touchscreen = InputSystem.AddDevice<Touchscreen>();
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{'version':2,'progression':{'currentLevel':0},'settings':{'inputMode':'Touch Joystick'}}");
            yield return LoadMain();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var touch = (TouchJoystickInputProvider)root.Resolve<InputRouter>().ActiveProvider;
            Submit(screens, "play");
            yield return null;
            yield return null;

            IEnumerator SendTouch(int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 position)
            {
                InputSystem.QueueStateEvent(_touchscreen, new TouchState
                    { touchId = id, phase = phase, position = position });
                yield return null;
                yield return null;
            }

            var size = screens.panel.visualTree.contentRect.size;
            var hint = screens.Q<Button>("path").worldBound.center;
            var button = new Vector2(hint.x / size.x * Screen.width, (1f - hint.y / size.y) * Screen.height);
            var center = new Vector2(Screen.width, Screen.height) * .5f;
            yield return SendTouch(1, UnityEngine.InputSystem.TouchPhase.Began, button);
            yield return SendTouch(1, UnityEngine.InputSystem.TouchPhase.Moved, center);
            Assert.IsFalse(touch.IsDragging);
            yield return SendTouch(1, UnityEngine.InputSystem.TouchPhase.Ended, center);
            yield return SendTouch(2, UnityEngine.InputSystem.TouchPhase.Began, center);
            yield return SendTouch(2, UnityEngine.InputSystem.TouchPhase.Moved, center + Vector2.up * 30);
            Assert.IsTrue(touch.IsDragging);
            Assert.Greater(touch.GetTiltVector().y, 0f);
            Submit(screens, "pause");
            yield return null;
            Assert.IsFalse(touch.IsDragging);
            Assert.AreEqual(Vector2.zero, touch.GetTiltVector());
            yield return SendTouch(2, UnityEngine.InputSystem.TouchPhase.Ended, center);
            Submit(screens, "pause-controls");
            Submit(screens, "steering-profile");
            Assert.AreEqual(SteeringProfile.Precision, root.Resolve<SensorSettings>().TouchProfile);
            Submit(screens, "steering-profile");
            Assert.AreEqual(SteeringProfile.ShortReach, root.Resolve<SensorSettings>().TouchProfile);
            Submit(screens, "back");
            yield return WaitForPage(screens, "pause-page");
            yield return LoadMain();
            var saved = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container.Resolve<SensorSettings>();
            Assert.AreEqual(SteeringProfile.ShortReach, saved.TouchProfile);
            Assert.AreEqual(SteeringProfile.Classic, saved.TiltProfile);
        }

        [UnityTest]
        public IEnumerator FirstTiltJourney_CanLeaveCalibrationOrFinishBeforePlaying()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _attitude = InputSystem.AddDevice<AttitudeSensor>();
            InputSystem.DisableDevice(_attitude);
            yield return LoadMain();
            Assert.That(_attitude.enabled);
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var machine = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container.Resolve<IGameStateMachine>();
            Submit(screens, "play");
            Assert.That(screens.Q<Button>("back").enabledSelf, Is.False);
            Submit(screens, "calibrate");
            Submit(screens, "cancel-journey");
            yield return WaitForPage(screens, "menu");
            Assert.That(machine.IsInState<MainMenuState>());
            Assert.That(screens.Q("controls").ClassListContains("hidden"));
            Submit(screens, "menu-controls");
            Submit(screens, "input-mode");
            Assert.That(_attitude.enabled, Is.False);
            var router = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container.Resolve<InputRouter>();
            int choices = router.GetAvailableProviders().Length;
            for (int i = 0; i < choices && !(router.ActiveProvider is GyroscopeInputProvider); i++) Submit(screens, "input-mode");
            Assert.That(_attitude.enabled);
            Submit(screens, "back");
            yield return WaitForPage(screens, "menu");
            Submit(screens, "play");
            Submit(screens, "calibrate");
            var play = screens.Q<Button>("back");
            for (int i = 0; i < 90 && !play.enabledSelf; i++)
            {
                InputSystem.QueueDeltaStateEvent(_attitude.attitude, Quaternion.Euler(5f + 0.01f * i, 0f, 0f));
                yield return null;
            }
            Assert.IsFalse(screens.Q("tilt-preview").ClassListContains("hidden"));
            Assert.AreEqual("Centered", screens.Q<Label>("tilt-direction").text);
            for (int i = 0; i < 6; i++)
            {
                InputSystem.QueueDeltaStateEvent(_attitude.attitude, Quaternion.Euler(5f, 24f, 0f));
                yield return null;
            }
            Assert.AreNotEqual("Centered", screens.Q<Label>("tilt-direction").text);
            Submit(screens, "back");
            yield return WaitForPage(screens, "hud");
            Assert.That(machine.IsInState<GameplayState>());
        }

        [UnityTest]
        public IEnumerator FutureSave_ShowsRecoveryAndRetriesWithoutStartingANewJourney()
        {
            const string future = "{\"version\":999,\"futureChapter\":23}";
            string path = Path.Combine(_directory, "save.json");
            File.WriteAllText(path, future);
            yield return LoadMain();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            Assert.That(root.Resolve<IGameStateMachine>().IsInState<BootState>());
            Assert.That(screens.Q("load-error").ClassListContains("hidden"), Is.False);
            StringAssert.Contains("newer version", screens.Q<Label>("load-message").text);
            Submit(screens, "retry-load");
            var retry = screens.Q<Button>("retry-load");
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!retry.enabledSelf && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(retry.enabledSelf);
            Assert.AreEqual(future, File.ReadAllText(path));
            File.WriteAllText(path, "{\"version\":2,\"progression\":{\"currentLevel\":6}}");
            Submit(screens, "retry-load");
            yield return WaitForPage(screens, "menu");
            Assert.That(root.Resolve<IGameStateMachine>().IsInState<MainMenuState>());
            Assert.AreEqual(6, root.Resolve<IProgressionService>().CurrentLevel);
        }

        [UnityTest]
        public IEnumerator CheckpointCanRetryFromResultsAndPauseUntilRestart()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{'version':2,'progression':{'currentLevel':0},'settings':{'inputMode':'Keyboard','reducedMotion':true}}");
            yield return LoadMain();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var plan = root.Resolve<JourneyPlan>();
            Submit(screens, "play");
            yield return WaitForPage(screens, "hud");
            yield return null;
            var level = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container.Resolve<LevelController>();
            var grid = level.CurrentGrid;
            Submit(screens, "pause");
            yield return WaitForPage(screens, "pause-page");
            Submit(screens, "practice-mark");
            yield return WaitForPage(screens, "hud");
            yield return null;
            Assert.IsTrue(plan.Practicing);
            Assert.AreEqual("PRACTICE", screens.Q<Label>("maze-name").text);
            level.OnPlayerEnteredCell(grid.EndCell.GetOrElse(default));
            yield return WaitForPage(screens, "result");
            yield return null;
            Assert.AreEqual("Retry checkpoint", screens.Q<Button>("race-again").text);
            Assert.IsNull(plan.Race.Finished);
            Assert.AreEqual(0, root.Resolve<IProgressionService>().CurrentLevel);
            Submit(screens, "race-again");
            yield return WaitForPage(screens, "hud");
            yield return null;
            Assert.AreSame(grid, level.CurrentGrid);
            Assert.IsFalse(level.IsCompleted);
            Submit(screens, "pause");
            yield return WaitForPage(screens, "pause-page");
            Submit(screens, "practice-retry");
            yield return WaitForPage(screens, "hud");
            yield return null;
            Assert.IsTrue(plan.Practicing);
            Submit(screens, "pause");
            yield return WaitForPage(screens, "pause-page");
            Submit(screens, "restart");
            yield return WaitForPage(screens, "hud");
            yield return null;
            Assert.IsFalse(plan.Practicing);
            Assert.AreEqual(0, root.Resolve<IProgressionService>().CurrentLevel);
        }

        [UnityTest]
        public IEnumerator FirstMaze_TouchSteeringThroughScheduledTicksPersistsClear()
        {
            _touchscreen = InputSystem.AddDevice<Touchscreen>();
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{'version':2,'progression':{'currentLevel':0},'settings':{'inputMode':'Touch Joystick'}}");
            yield return LoadMain();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var touch = (TouchJoystickInputProvider)root.Resolve<InputRouter>().ActiveProvider;
            Submit(screens, "play");
            yield return WaitForPage(screens, "hud");
            yield return null;
            var level = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container.Resolve<LevelController>();
            var player = Object.FindAnyObjectByType<PlayerController>();
            var route = new Beatitude.Core.MazeGeneration.MazeSolver().Solve(level.CurrentGrid).GetOrElse(null);
            var origin = new Vector2(Screen.width, Screen.height) * .5f;
            Assert.IsTrue(touch.BeginDrag(1, origin, 160));
            var step = new WaitForFixedUpdate();
            for (int i = 1; i < route.Count && !level.IsCompleted; i++)
            {
                var goal = new Vector2(route[i].X, route[i].Y);
                for (int tick = 0; tick < 150 && !level.IsCompleted; tick++)
                {
                    var delta = goal - player.PhysicsBody.Position;
                    if (delta.magnitude < .03f) break;
                    var drive = Vector2.ClampMagnitude(delta * 4f - player.PhysicsBody.Velocity * .75f, 1);
                    float yaw = UnityEngine.Camera.main.transform.eulerAngles.y;
                    var screen = Quaternion.Euler(0, -yaw, 0) * new Vector3(drive.x, 0, drive.y);
                    touch.MoveDrag(1, origin + 80 * new Vector2(screen.x, screen.z));
                    yield return step;
                }
                Assert.AreEqual(route[i], player.CurrentCell);
            }
            touch.CancelDrag();
            yield return WaitForPage(screens, "result");
            Assert.AreEqual(10, player.MovesCount);
            yield return LoadMain();
            var reloaded = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            Assert.AreEqual(1, reloaded.Resolve<IProgressionService>().CurrentLevel);
            Assert.AreEqual(1, reloaded.Resolve<JourneyPlan>().Race.Recent.Count);
        }

        [UnityTest]
        public IEnumerator FirstMaze_FromSpawnThroughEveryPassage_SavesOnce()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{'version':2,'progression':{'currentLevel':0},'settings':{'inputMode':'Keyboard'}}");
            yield return LoadMain();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Submit(screens, "play");
            yield return null;
            var scope = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container;
            var level = scope.Resolve<LevelController>();
            var simulation = scope.Resolve<IFixedTickable>();
            var route = new Beatitude.Core.MazeGeneration.MazeSolver().Solve(level.CurrentGrid).GetOrElse(null);
            var player = Object.FindAnyObjectByType<PlayerController>();
            for (int i = 1; i < route.Count && !level.IsCompleted; i++)
            {
                var goal = new Vector2(route[i].X, route[i].Y);
                for (int tick = 0; tick < 120 && !level.IsCompleted; tick++)
                {
                    Vector2 remaining = goal - player.PhysicsBody.Position;
                    if (remaining.magnitude < 0.025f) break;
                    player.ApplyExternalForce(Vector2.ClampMagnitude(remaining * 3f - player.PhysicsBody.Velocity, 0.3f));
                    simulation.FixedTick();
                }
                Assert.AreEqual(route[i], player.CurrentCell);
            }
            yield return WaitForPage(screens, "result");
            Assert.AreEqual(10, player.MovesCount);
            Assert.IsTrue(level.IsCompleted);
            StringAssert.Contains("Par 10", screens.Q<Label>("result-stats").text);
            yield return null;
            Submit(screens, "review-result");
            yield return WaitForPage(screens, "review");
            Assert.IsFalse(screens.Q("review-sections").ClassListContains("hidden"));
            Submit(screens, "review-jump");
            Assert.AreEqual("Play", screens.Q<Button>("review-toggle").text);
            string first = screens.Q<Label>("review-summary").text;
            Submit(screens, "review-next");
            Assert.AreNotEqual(first, screens.Q<Label>("review-summary").text);
            Submit(screens, "review-back");
            yield return WaitForPage(screens, "result");
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var plan = root.Resolve<JourneyPlan>();
            string code = plan.Race.Board.Code;
            Submit(screens, "review-result");
            yield return WaitForPage(screens, "review");
            Submit(screens, "review-practice");
            yield return WaitForPage(screens, "hud");
            Assert.IsTrue(plan.Practicing);
            Assert.IsNull(plan.Race.Finished);
            Submit(screens, "pause");
            yield return WaitForPage(screens, "pause-page");
            Submit(screens, "restart");
            yield return WaitForPage(screens, "hud");
            yield return null;
            Assert.AreEqual(code, plan.Race.Board.Code);
            Assert.IsFalse(plan.Campaign);
            Assert.IsFalse(plan.Practicing);
            Assert.AreEqual(1, root.Resolve<IProgressionService>().CurrentLevel);
            yield return LoadMain();
            Assert.AreEqual(1, Object.FindAnyObjectByType<ProjectLifetimeScope>().Container.Resolve<IProgressionService>().CurrentLevel);
        }

        [UnityTest]
        public IEnumerator Daily_RestartAndLeave_PreserveJourney()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{'version':2,'progression':{'currentLevel':8},'settings':{'inputMode':'Keyboard'}}");
            yield return LoadMain();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            Submit(screens, "daily");
            yield return null;
            var level = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container.Resolve<LevelController>();
            Assert.AreEqual(7, level.CurrentGrid.Width);
            Assert.AreEqual(2, level.Mechanisms.Count);
            Submit(screens, "pause");
            yield return null;
            Submit(screens, "restart");
            yield return null;
            Assert.AreEqual(1, root.Resolve<JourneyPlan>().Retries);
            Submit(screens, "pause");
            yield return null;
            Submit(screens, "leave");
            yield return null;
            Assert.IsTrue(root.Resolve<IGameStateMachine>().IsInState<MainMenuState>());
            Assert.AreEqual(8, root.Resolve<IProgressionService>().CurrentLevel);
        }

        [UnityTest]
        public IEnumerator ChallengeCode_RejectsTyposThenReplaysWithoutAdvancingStory()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{'version':2,'progression':{'currentLevel':8},'settings':{'inputMode':'Keyboard'}}");
            yield return LoadMain();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            Submit(screens, "challenges");
            yield return null;
            Assert.AreEqual(5, screens.Q("sample-mazes").childCount);
            var code = screens.Q<TextField>("challenge-code");
            code.value = "B1-0000-7T80-5H";
            Assert.IsFalse(screens.Q<Button>("play-challenge").enabledSelf);
            code.value = "B1-0000-7T80-5K";
            Assert.AreEqual("Stone Sanctuary", screens.Q<Label>("preview-title").text);
            Submit(screens, "play-challenge");
            yield return null;
            var level = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container.Resolve<LevelController>();
            Assert.AreEqual(5, level.CurrentGrid.Width);
            Assert.AreEqual(2, level.Collectibles.TotalCount);
            // Leave a measurable trace even on a fast headless player.
            yield return new WaitForSeconds(0.4f);
            level.OnPlayerEnteredCell(level.CurrentGrid.EndCell.GetOrElse(default));
            yield return WaitForPage(screens, "result");
            Assert.IsTrue(root.Resolve<IGameStateMachine>().IsInState<LevelCompleteState>());
            Assert.AreEqual(8, root.Resolve<IProgressionService>().CurrentLevel);
            Submit(screens, "review-result");
            yield return null;
            Assert.IsFalse(screens.Q("review").ClassListContains("hidden"));
            StringAssert.StartsWith("Last run", screens.Q<Label>("review-main").text);
            Submit(screens, "review-back");
            Assert.IsTrue(root.Resolve<IGameStateMachine>().IsInState<LevelCompleteState>());
            Submit(screens, "race-again");
            yield return null;
            var race = root.Resolve<JourneyPlan>().Race;
            Assert.AreEqual("B1-0000-7T80-5K", race.Board.Code);
            Assert.IsNotNull(race.Previous);
            Assert.IsNotEmpty(race.Previous.Ghost);
            yield return LoadMain();
            screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Submit(screens, "challenges");
            yield return null;
            Assert.AreEqual(1, screens.Q("recent-mazes").childCount);
            Submit(screens, "watch-run");
            yield return null;
            Assert.IsFalse(screens.Q("review").ClassListContains("hidden"));
            StringAssert.StartsWith("Best run", screens.Q<Label>("review-main").text);
            screens.Q<Slider>("review-seek").value = .5f;
            Assert.AreEqual("Play", screens.Q<Button>("review-toggle").text);
            Submit(screens, "review-speed");
            Assert.AreEqual("2×", screens.Q<Button>("review-speed").text);
            Submit(screens, "review-back");
            Assert.AreEqual("B1-0000-7T80-5K", screens.Q<TextField>("challenge-code").value);
        }

        [UnityTest]
        public IEnumerator AtlasAndWeekly_OpenOfflineAndHintsExcludeRankedRuns()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{'version':2,'progression':{'currentLevel':0},'settings':{'inputMode':'Keyboard'}}");
            yield return LoadMain();
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Submit(screens, "menu-controls");
            screens.Q<Slider>("music").value = .45f;
            screens.Q<Slider>("effects").value = .28f;
            var fullView = screens.Q<Toggle>("show-full-void");
            var reduce = screens.Q<Toggle>("reduce-motion");
            Assert.IsFalse(fullView.value);
            reduce.value = true;
            Assert.IsTrue(fullView.value);
            Assert.IsFalse(fullView.enabledSelf);
            reduce.value = false;
            Assert.IsTrue(fullView.enabledSelf);
            Assert.IsFalse(fullView.value);
            fullView.value = true;
            Assert.IsFalse(root.Resolve<JourneyPlan>().UseLantern);
            var crystalRoute = screens.Q<Toggle>("hint-via-crystals");
            Assert.IsFalse(crystalRoute.value);
            crystalRoute.value = true;
            Assert.IsTrue(root.Resolve<JourneyPlan>().HintViaCrystals);
            Submit(screens, "back");
            yield return WaitForPage(screens, "menu");
            Assert.AreEqual(.45f, root.Resolve<ISettingsService>().MusicVolume, .001f);
            Assert.AreEqual(.28f, root.Resolve<ISettingsService>().SfxVolume, .001f);
            Submit(screens, "chapter");
            Submit(screens, "next-island");
            Assert.AreEqual("Hanging Garden", screens.Q<Label>("island-title").text);
            Assert.AreEqual(6, screens.Q("medals").childCount);
#if !FMOD_LIVE
            Submit(screens, "open-music");
            Assert.IsFalse(screens.Q<Button>("island-theme").enabledSelf);
            Submit(screens, "beat-0");
            Submit(screens, "beat-3");
            var mastery = root.Resolve<JourneyPlan>().Mastery;
            Assert.AreEqual("10010000", mastery.Melody(1));
            mastery.Award(new Beatitude.Core.MazeGeneration.MazeChallenge(33, 1, 7, 3), -1, false, false, false, false);
            Submit(screens, "open-music");
            Submit(screens, "open-music");
            Submit(screens, "island-theme");
            Assert.AreEqual(mastery.UnlockedTheme(1), mastery.Melody(1));
            Submit(screens, "undo-music");
            Assert.AreEqual("10010000", mastery.Melody(1));
            Submit(screens, "clear-music");
            Assert.IsNull(root.Resolve<JourneyPlan>().Mastery.Melody(1));
            Submit(screens, "beat-1");
#endif
            Submit(screens, "close-map");
            yield return WaitForPage(screens, "menu");
            Submit(screens, "challenges");
            Submit(screens, "open-online");
            Assert.IsFalse(screens.Q<Button>("post-week").enabledSelf);
            Submit(screens, "weekly-play");
            yield return null;
            var race = root.Resolve<JourneyPlan>().Race;
            Assert.AreEqual(Beatitude.Core.MazeGeneration.WeeklyMaze.For(DateTime.UtcNow).Code, race.Board.Code);
            Assert.IsFalse(race.Assisted);
            Submit(screens, "path");
            Assert.IsTrue(race.Assisted);
            StringAssert.Contains("crystals", screens.Q<Label>("hint").text);
            yield return null;
            yield return null;
            Assert.IsTrue(race.Assisted);
            var level = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container.Resolve<LevelController>();
            level.OnPlayerEnteredCell(level.CurrentGrid.EndCell.GetOrElse(default));
            yield return WaitForPage(screens, "result");
            Assert.IsNull(race.Finished);
            Assert.AreEqual(0, root.Resolve<IProgressionService>().CurrentLevel);
            StringAssert.Contains("Unranked", screens.Q<Label>("personal-best").text);
        }

        [UnityTest]
        public IEnumerator HangingGardenFinaleSavesTheUnlockAndReplaysFromTheAtlas()
        {
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{'version':2,'progression':{'currentLevel':7,'highestUnlockedLevel':7,'unlockedBiomes':[0,1]}," +
                "'settings':{'inputMode':'Keyboard'}}");
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return LoadMain();
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var plan = root.Resolve<JourneyPlan>();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var level = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container.Resolve<LevelController>();
            var player = Object.FindAnyObjectByType<PlayerController>();
            Submit(screens, "play");
            foreach (var puzzle in CampaignPuzzle.Gardens)
            {
                yield return WaitForPage(screens, "hud");
                yield return null;
                Assert.AreSame(puzzle, plan.ChapterPuzzle);
                Assert.AreEqual(puzzle.Title, level.Duet.Title);
                Assert.IsTrue(plan.Campaign);
                for (int i = 0; i < level.Duet.Par && !level.IsCompleted; i++)
                {
                    if (level.Duet.Phase == GardenDuet.Stage.Turning || level.Gate?.IsActive == true && level.Gate.OpenProgress < 1f)
                        for (int t = 0; t <= GardenDuet.TurnTicks; t++) yield return new WaitForFixedUpdate();
                    var target = level.HintPath()[1];
                    player.TeleportTo(new Vector3(target.X, 0, target.Y), target);
                    level.OnPlayerEnteredCell(target);
                }
                yield return WaitForPage(screens, "result");
                Assert.AreEqual(puzzle.Code, plan.Mastery.Atlas[puzzle.Index]);
                Assert.AreEqual(puzzle.Index + 1, root.Resolve<IProgressionService>().CurrentLevel);
                Assert.IsNull(plan.Race.Board);
                Assert.AreEqual(puzzle.Finale ? "Enter Crystal Cavern" : "Next maze", screens.Q<Button>("continue").text);
                Submit(screens, "continue");
            }
            yield return WaitForPage(screens, "hud");
            yield return null;
            Assert.IsNull(level.Duet);
            Assert.AreEqual((int)BiomeType.Crystal, plan.Race.Board.Biome);
            yield return LoadMain();
            var reloaded = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var current = reloaded.Resolve<JourneyPlan>();
            Assert.AreEqual(10, reloaded.Resolve<IProgressionService>().CurrentLevel);
            screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Submit(screens, "chapter");
            Submit(screens, "previous-island");
            var replay = (Button)screens.Q("island-mazes")[4];
            Assert.AreEqual("10", replay.text);
            Assert.IsTrue(replay.enabledInHierarchy);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = replay;
                replay.SendEvent(submit);
            }
            yield return WaitForPage(screens, "hud");
            Assert.IsTrue(current.StandalonePuzzle);
            Assert.AreEqual(CampaignPuzzle.Bells.Title, current.Duet.Title);
            Assert.AreEqual(10, reloaded.Resolve<IProgressionService>().CurrentLevel);
        }

        [UnityTest]
        public IEnumerator DuetTurnsTheDeckAndReplaysWithoutCreatingARace() => PlayGarden(false);

        [UnityTest]
        public IEnumerator BellGardenLowersTheWallAndKeepsTheSelectedPuzzleOnReplay() => PlayGarden(true);

        private IEnumerator PlayGarden(bool bells)
        {
            File.WriteAllText(Path.Combine(_directory, "save.json"),
                "{\"version\":1,\"progression\":{\"currentLevel\":0},\"settings\":{\"inputMode\":\"Keyboard\"}}");
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return LoadMain();
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Submit(screens, "challenges");
            Submit(screens, bells ? "bell-garden" : "garden-duet");
            yield return WaitForPage(screens, "hud");
            yield return null;
            var scope = Object.FindAnyObjectByType<GameplayLifetimeScope>().Container;
            var level = scope.Resolve<LevelController>();
            var deck = GameObject.Find("Duet turntable").transform;
            var stops = GameObject.Find("Duet bank stops");
            Assert.IsTrue(stops.activeSelf);
            var initial = deck.localRotation;
            var player = Object.FindAnyObjectByType<PlayerController>();
            string title = bells ? "Bell Garden" : "Garden Duet";
            Assert.AreEqual(title, level.Duet.Title);
            var door = bells ? GameObject.Find("Sun gate") : null;
            if (bells) Assert.IsTrue(door.activeSelf);
            for (int i = 0; i < level.Duet.Par && !level.IsCompleted; i++)
            {
                if (bells && level.Gate.IsActive && level.Gate.OpenProgress < 1f)
                {
                    for (int t = 0; t <= GardenDuet.GateTicks; t++) yield return new WaitForFixedUpdate();
                    yield return null;
                    Assert.IsFalse(door.activeSelf);
                }
                if (level.Duet.Phase == GardenDuet.Stage.Turning)
                {
                    for (int t = 0; t <= GardenDuet.TurnTicks; t++) yield return new WaitForFixedUpdate();
                    yield return null;
                    Assert.IsFalse(stops.activeSelf);
                    Assert.AreEqual(90f, Quaternion.Angle(initial, deck.localRotation), .01f);
                }
                var target = level.HintPath()[1];
                player.TeleportTo(new Vector3(target.X, 0, target.Y), target);
                level.OnPlayerEnteredCell(target);
            }
            yield return WaitForPage(screens, "result");
            Assert.IsTrue(screens.Q<Button>("copy-result").ClassListContains("hidden"));
            Assert.IsTrue(screens.Q<Button>("review-result").ClassListContains("hidden"));
            Submit(screens, "race-again");
            yield return WaitForPage(screens, "hud");
            yield return null;
            Assert.AreEqual(title, level.Duet.Title);
            Assert.AreEqual(bells ? GardenDuet.Stage.Switch : GardenDuet.Stage.Collect, level.Duet.Phase);
            if (bells) Assert.IsTrue(door.activeSelf);
            Assert.IsTrue(stops.activeSelf);
            Assert.AreEqual(0f, Quaternion.Angle(initial, deck.localRotation), .01f);
        }

        private IEnumerator LoadMain()
        {
            using (LifetimeScope.Enqueue(builder =>
                builder.Register<ISaveService>(r => new LocalSaveService(r.Resolve<MigrationService>(), _directory), Lifetime.Singleton)))
            {
                yield return SceneManager.LoadSceneAsync("Main");
            }
            yield return null;
            var machine = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container.Resolve<IGameStateMachine>();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!machine.IsInState<MainMenuState>() &&
                !(machine.CurrentState is BootState boot && boot.LoadError != null) &&
                Time.realtimeSinceStartup < deadline) yield return null;
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            yield return WaitForPage(screens, machine.IsInState<MainMenuState>() ? "menu" : "load-error");
        }

        private static IEnumerator WaitForPage(VisualElement screens, string name)
        {
            var page = screens.Q(name);
            float deadline = Time.realtimeSinceStartup + 5f;
            while (page.ClassListContains("hidden") && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(page.ClassListContains("hidden"), name);
        }

        private static void Submit(VisualElement screens, string name)
        {
            var button = screens.Q<Button>(name);
            Assert.That(button.enabledInHierarchy, Is.True, name);
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_keyboard != null && _keyboard.added) InputSystem.RemoveDevice(_keyboard);
            if (_attitude != null && _attitude.added) InputSystem.RemoveDevice(_attitude);
            if (_touchscreen != null && _touchscreen.added) InputSystem.RemoveDevice(_touchscreen);
            var main = SceneManager.GetSceneByName("Main");
            if (main.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Journey cleanup"));
                yield return SceneManager.UnloadSceneAsync(main);
            }
            if (_directory != null && Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }
    }
}
