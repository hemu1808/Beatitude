using System.Collections.Generic;
using Beatitude.Audio;
using Beatitude.Core.Difficulty;
using Beatitude.Core.GameState;
using Beatitude.Core.GameState.States;
using Beatitude.Core.Pathfinding;
using Beatitude.Core.Scoring;
using Beatitude.Gameplay.Input;
using Beatitude.Gameplay.Level;
using Beatitude.Infrastructure.AssetManagement;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Analytics;
using Beatitude.Systems.Localization;
using Beatitude.Systems.Progression;
using Beatitude.Systems.Save;
using Beatitude.Systems.Settings;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Beatitude.Infrastructure.DI
{
    /// <summary>
    /// Root lifetime scope for the entire project.
    /// Manages application-wide singletons, core state machine, production services, and MessagePipe event brokers.
    /// Runs before child <see cref="LifetimeScope"/> components (-5000) so <see cref="LifetimeScope.Parent"/> is always built first.
    /// </summary>
    [DefaultExecutionOrder(-5100)]
    public class ProjectLifetimeScope : LifetimeScope
    {
        /// <summary>
        /// Configures the dependency injection container.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            // Register MessagePipe Infrastructure First
            var options = builder.RegisterMessagePipe();

            // Register Event Brokers (GameplayEvents)
            builder.RegisterMessageBroker<PlayerPositionChangedEvent>(options);
            builder.RegisterMessageBroker<WallCollisionEvent>(options);
            builder.RegisterMessageBroker<CollectiblePickedUpEvent>(options);
            builder.RegisterMessageBroker<LevelCompletedEvent>(options);
            builder.RegisterMessageBroker<GameStateChangedEvent>(options);
            builder.RegisterMessageBroker<MazeGeneratedEvent>(options);

            // Register Event Brokers (UIEvents)
            builder.RegisterMessageBroker<ScreenPushedEvent>(options);
            builder.RegisterMessageBroker<ScreenPoppedEvent>(options);
            builder.RegisterMessageBroker<SettingsChangedEvent>(options);
            builder.RegisterMessageBroker<PauseRequestedEvent>(options);
            builder.RegisterMessageBroker<ResumeRequestedEvent>(options);

            // Register Event Brokers (AudioEvents)
            builder.RegisterMessageBroker<MusicParameterChangedEvent>(options);
            builder.RegisterMessageBroker<BiomeChangedEvent>(options);
            builder.RegisterMessageBroker<AudioVolumeChangedEvent>(options);

            // Register Event Brokers (ProgressionEvents)
            builder.RegisterMessageBroker<LevelUnlockedEvent>(options);
            builder.RegisterMessageBroker<BiomeUnlockedEvent>(options);
            builder.RegisterMessageBroker<AchievementUnlockedEvent>(options);

            // Register Save & Migration Services
            builder.Register(_ => new MigrationService(), Lifetime.Singleton);
            builder.Register(r => new LocalSaveService(r.Resolve<MigrationService>()), Lifetime.Singleton)
                .As<ISaveService>()
                .AsSelf();

            // Register Settings, Accessibility, Analytics, Progression, Localization & Asset Loader
            builder.Register<AccessibilitySettings>(Lifetime.Singleton);
            builder.Register(r => new SettingsService(
                r.Resolve<ISaveService>(),
                r.Resolve<IPublisher<SettingsChangedEvent>>(),
                r.Resolve<IPublisher<AudioVolumeChangedEvent>>()), Lifetime.Singleton)
                .As<ISettingsService>().AsSelf();

            builder.Register(r => new UnityAnalyticsService(
                r.Resolve<ISubscriber<MazeGeneratedEvent>>(),
                r.Resolve<ISubscriber<LevelCompletedEvent>>(),
                r.Resolve<ISubscriber<CollectiblePickedUpEvent>>(),
                r.Resolve<ISaveService>()), Lifetime.Singleton)
                .AsImplementedInterfaces();

            builder.Register(_ => new BiomeProgressionTree(), Lifetime.Singleton);
            builder.Register(r => new ProgressionService(
                r.Resolve<ISaveService>(),
                r.Resolve<BiomeProgressionTree>(),
                r.Resolve<IPublisher<LevelUnlockedEvent>>(),
                r.Resolve<IPublisher<BiomeUnlockedEvent>>()), Lifetime.Singleton)
                .As<IProgressionService>().AsSelf();

            builder.Register(r => new LocalizationService(), Lifetime.Singleton)
                .As<ILocalizationService>();

            builder.Register<AddressableLoader>(Lifetime.Singleton)
                .AsImplementedInterfaces();

            // Register Core Scoring, Pathfinding & Adaptive Difficulty Engine
            builder.Register<ScoreCalculator>(Lifetime.Singleton).As<IScoreCalculator>();
            builder.Register(_ => new LeaderboardRepository(10), Lifetime.Singleton);
            builder.Register<AStarPathfinder>(Lifetime.Singleton).As<IPathfinder>();
            builder.Register(_ => new PlayerPerformanceTracker(5), Lifetime.Singleton);
            builder.Register<JourneyPlan>(Lifetime.Singleton);
            builder.Register(r => new AdaptiveDifficultyEngine(r.Resolve<PlayerPerformanceTracker>()), Lifetime.Singleton)
                .As<IDifficultyProvider>();

            // Register Shared Sensor Calibration & Motion Input Pipeline
            builder.Register<SensorSettings>(Lifetime.Singleton);
            builder.Register(r => new SensorSmoothingFilter(r.Resolve<SensorSettings>().SmoothingAlpha), Lifetime.Singleton);
            builder.Register(r => new GyroCalibrator(r.Resolve<SensorSettings>().CalibrationFrameCount), Lifetime.Singleton);
            builder.Register<GyroscopeInputProvider>(Lifetime.Singleton).AsSelf();
            builder.Register<AccelerometerInputProvider>(Lifetime.Singleton).AsSelf();
            builder.Register<TouchJoystickInputProvider>(Lifetime.Singleton).AsSelf();
            builder.Register<KeyboardInputProvider>(Lifetime.Singleton).AsSelf();
            builder.Register(r =>
            {
                var providers = new IMotionInputProvider[]
                {
                    r.Resolve<GyroscopeInputProvider>(),
                    r.Resolve<AccelerometerInputProvider>(),
                    r.Resolve<TouchJoystickInputProvider>(),
                    r.Resolve<KeyboardInputProvider>()
                };
                return new InputRouter(
                    providers,
                    r.Resolve<ISettingsService>(),
                    r.Resolve<ISubscriber<SettingsChangedEvent>>(),
                    r.Resolve<SensorSettings>());
            }, Lifetime.Singleton).AsSelf().As<IMotionInputProvider>();

            // Register Audio & Haptic Services
            builder.RegisterComponentOnNewGameObject<SanctuaryChimes>(Lifetime.Singleton, "Sanctuary audio")
                .UnderTransform(transform);
            builder.Register(r => new FMODAudioService(
                r.Resolve<IPublisher<MusicParameterChangedEvent>>(),
                r.Resolve<IPublisher<AudioVolumeChangedEvent>>(),
                r.Resolve<ISubscriber<AudioVolumeChangedEvent>>(),
                r.Resolve<SanctuaryChimes>()), Lifetime.Singleton)
                .AsImplementedInterfaces();

            builder.Register(r => new MusicParameterController(
                r.Resolve<IAudioService>(),
                r.Resolve<ISubscriber<PlayerPositionChangedEvent>>(),
                r.Resolve<ISubscriber<WallCollisionEvent>>(),
                r.Resolve<ISubscriber<CollectiblePickedUpEvent>>(),
                r.Resolve<ISubscriber<BiomeChangedEvent>>(),
                r.Resolve<ISubscriber<LevelCompletedEvent>>(),
                r.Resolve<ISubscriber<MazeGeneratedEvent>>()), Lifetime.Singleton)
                .AsSelf()
                .AsImplementedInterfaces();

            builder.Register(r => new AmbienceController(
                r.Resolve<IAudioService>(),
                r.Resolve<ISubscriber<BiomeChangedEvent>>(),
                r.Resolve<ISubscriber<GameStateChangedEvent>>()), Lifetime.Singleton)
                .AsSelf()
                .AsImplementedInterfaces();

            builder.Register(r => new HapticFeedbackService(
                r.Resolve<ISettingsService>(),
                r.Resolve<ISubscriber<WallCollisionEvent>>(),
                r.Resolve<ISubscriber<CollectiblePickedUpEvent>>(),
                r.Resolve<ISubscriber<LevelCompletedEvent>>()), Lifetime.Singleton)
                .AsImplementedInterfaces();

            // Register State Transition Validator
            builder.Register<StateTransitionValidator>(Lifetime.Singleton).As<IStateTransitionValidator>();

            // Register Individual Game States with Pure C# Delegate Hooks
            builder.Register(r =>
            {
                var save = r.Resolve<ISaveService>();
                var settings = r.Resolve<SettingsService>();
                var progression = r.Resolve<ProgressionService>();
                var audio = r.Resolve<IAudioService>();
                return new BootState(async _ =>
                {
                    await save.LoadAsync();
                    var difficulty = r.Resolve<IDifficultyProvider>();
                    if (difficulty is AdaptiveDifficultyEngine engine)
                        engine.Restore(save.CurrentData.Progression.Difficulty);
                    await r.Resolve<JourneyPlan>().PrepareCampaignAsync(difficulty.GetNextMazeSettings());
#if ENABLE_PROFILER && UNITY_5_3_OR_NEWER
                    using var scope = new Unity.Profiling.ProfilerMarker("Beatitude.BootSettings").Auto();
#endif
                    settings.ApplyLoadedData();
                    progression.ApplyLoadedData();
                    var sensors = r.Resolve<SensorSettings>();
                    sensors.DeadZone = save.CurrentData.Settings.DeadZone;
                    sensors.InvertTiltY = save.CurrentData.Settings.InvertTiltY;
                    sensors.TiltProfile = save.CurrentData.Settings.TiltProfile;
                    sensors.TouchProfile = save.CurrentData.Settings.TouchProfile;
                    sensors.SmoothingAlpha = Mathf.Clamp(save.CurrentData.Settings.GyroSmoothing, 0.1f, 0.9f);
                    r.Resolve<SensorSmoothingFilter>().SetAlpha(sensors.SmoothingAlpha);
                    r.Resolve<InputRouter>().Initialize(settings.InputMode);
                    r.Resolve<SanctuaryChimes>().LoadMusic(save.CurrentData.Mastery);
                    audio.SetMasterVolume(settings.MasterVolume);
                    audio.SetMusicVolume(settings.MusicVolume);
                    audio.SetSfxVolume(settings.SfxVolume);
                });
            }, Lifetime.Singleton).AsSelf().As<IGameState>();

            builder.Register<MainMenuState>(Lifetime.Singleton).AsSelf().As<IGameState>();

            builder.Register(r =>
            {
                var analytics = r.Resolve<IAnalyticsService>();
                return new GameplayState(
                    onEnter: () =>
                    {
                        analytics.RecordEvent("gameplay_started");
                    },
                    onExit: () => analytics.RecordEvent("gameplay_ended"));
            }, Lifetime.Singleton).AsSelf().As<IGameState>();

            builder.Register<PausedState>(Lifetime.Singleton).AsSelf().As<IGameState>();

            builder.Register(r =>
            {
                var progression = r.Resolve<IProgressionService>();
                var plan = r.Resolve<JourneyPlan>();
                var difficulty = r.Resolve<IDifficultyProvider>();
                return new LevelCompleteState(async _ =>
                {
                    if (plan.StandalonePuzzle || plan.Practicing) return;
                    if (plan.Campaign) await plan.PrepareCampaignAsync(difficulty.GetNextMazeSettings());
                    await progression.SaveAsync();
                });
            }, Lifetime.Singleton).AsSelf().As<IGameState>();

            builder.Register<GameOverState>(Lifetime.Singleton).AsSelf().As<IGameState>();

            // Register Game State Machine and Bridge StateChanged + Pause/Resume Events
            builder.Register(r =>
            {
                var states = r.Resolve<IEnumerable<IGameState>>();
                var validator = r.Resolve<IStateTransitionValidator>();
                var statePublisher = r.Resolve<IPublisher<GameStateChangedEvent>>();
                var pauseSubscriber = r.Resolve<ISubscriber<PauseRequestedEvent>>();
                var resumeSubscriber = r.Resolve<ISubscriber<ResumeRequestedEvent>>();
                var machine = new GameStateMachine(states, validator);
                machine.StateChanged += (from, to) =>
                {
                    statePublisher.Publish(new GameStateChangedEvent
                    {
                        FromState = from?.GetType().Name ?? string.Empty,
                        ToState = to?.GetType().Name ?? string.Empty
                    });
                };

                pauseSubscriber.Subscribe(evt =>
                {
                    if (machine.IsInState<GameplayState>())
                    {
                        _ = machine.PushStateAsync<PausedState>();
                    }
                });

                resumeSubscriber.Subscribe(evt =>
                {
                    if (machine.IsInState<PausedState>())
                    {
                        _ = machine.PopStateAsync();
                    }
                });

                return machine;
            }, Lifetime.Singleton).As<IGameStateMachine>();
        }
    }
}
