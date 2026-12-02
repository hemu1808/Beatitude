using System;
using System.Collections;
using System.IO;
using Beatitude.Core.GameState;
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
            Assert.That(root.Resolve<MigrationService>().MigrateAndDeserialize("{\"version\":1}").IsSuccess);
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
            var start = player.WorldPosition;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
            for (int i = 0; i < 6; ++i) yield return new WaitForFixedUpdate();
            Assert.That(Vector3.Distance(player.WorldPosition, start), Is.GreaterThan(0.001f));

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
            yield return null;
            Assert.That(machine.IsInState<LevelCompleteState>());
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
            File.WriteAllText(Path.Combine(_directory, "save.json"), "{\"version\":2,\"settings\":{\"inputMode\":\"Keyboard\"}}");
            yield return LoadMain();
            var root = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            var screens = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Submit(screens, "play");
            Submit(screens, "pause");
            Submit(screens, "pause-controls");

            var controls = screens.Q("controls");
            controls.style.height = 300;
            yield return null;
            yield return null;
            var scroll = screens.Q<ScrollView>("preferences");
            Assert.That(scroll.verticalScroller.highValue, Is.GreaterThan(0f));
            var done = screens.Q<Button>("back");
            Assert.That(done.worldBound.yMin, Is.GreaterThanOrEqualTo(scroll.contentViewport.worldBound.yMax - 1f));
            Assert.That(done.worldBound.yMax, Is.LessThanOrEqualTo(controls.worldBound.yMax));

            var camera = Object.FindAnyObjectByType<IsometricCameraController>();
            camera.AddTrauma(0.8f);
            Assert.That(camera.ShakeModel.Trauma, Is.GreaterThan(0f));
            screens.Q<Toggle>("reduce-motion").value = true;
            screens.Q<Slider>("sensitivity").value = 1.7f;
            Assert.AreEqual(1.7f, root.Resolve<SensorSettings>().Sensitivity, 0.001f);
            camera.StepCamera(0.02f);
            camera.AddTrauma(0.8f);
            Assert.AreEqual(0f, camera.ShakeModel.Trauma);
            Submit(screens, "back");
            Assert.That(root.Resolve<IGameStateMachine>().IsInState<PausedState>());
            yield return LoadMain();
            var reloaded = Object.FindAnyObjectByType<ProjectLifetimeScope>().Container;
            Assert.That(reloaded.Resolve<ISettingsService>().ReducedMotion);
            Assert.AreEqual(1.7f, reloaded.Resolve<SensorSettings>().Sensitivity, 0.001f);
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
            Submit(screens, "play");
            Submit(screens, "calibrate");
            var play = screens.Q<Button>("back");
            for (int i = 0; i < 90 && !play.enabledSelf; i++)
            {
                InputSystem.QueueDeltaStateEvent(_attitude.attitude, Quaternion.Euler(5f + 0.01f * i, 0f, 0f));
                yield return null;
            }
            Submit(screens, "back");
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
            Assert.AreEqual(future, File.ReadAllText(path));
            File.WriteAllText(path, "{\"version\":2,\"progression\":{\"currentLevel\":6}}");
            Submit(screens, "retry-load");
            Assert.That(root.Resolve<IGameStateMachine>().IsInState<MainMenuState>());
            Assert.AreEqual(6, root.Resolve<IProgressionService>().CurrentLevel);
        }

        private IEnumerator LoadMain()
        {
            using (LifetimeScope.Enqueue(builder =>
                builder.Register<ISaveService>(r => new LocalSaveService(r.Resolve<MigrationService>(), _directory), Lifetime.Singleton)))
            {
                yield return SceneManager.LoadSceneAsync("Main");
            }
            yield return null;
            yield return null;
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
