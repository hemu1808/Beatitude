using Beatitude.Audio;
using Beatitude.Core.Difficulty;
using Beatitude.Core.GameState;
using Beatitude.Core.GameState.States;
using Beatitude.Core.GameState.Transitions;
using Beatitude.Core.Pathfinding;
using Beatitude.Core.Scoring;
using Beatitude.Infrastructure.AssetManagement;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Analytics;
using Beatitude.Systems.Localization;
using Beatitude.Systems.Progression;
using Beatitude.Systems.Save;
using Beatitude.Systems.Settings;
using MessagePipe;
using VContainer;
using VContainer.Unity;

namespace Beatitude.Infrastructure.DI
{
    /// <summary>
    /// Root lifetime scope for the entire project.
    /// Manages application-wide singletons, core state machine, production services, and MessagePipe event brokers.
    /// </summary>
    public class ProjectLifetimeScope : LifetimeScope
    {
        /// <summary>
        /// Configures the dependency injection container.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            // Register Save & Migration Services
            builder.Register<MigrationService>(Lifetime.Singleton);
            builder.Register<LocalSaveService>(Lifetime.Singleton).As<ISaveService>();

            // Register Settings, Accessibility, Analytics, Progression, Localization & Asset Loader
            builder.Register<AccessibilitySettings>(Lifetime.Singleton);
            builder.Register<SettingsService>(Lifetime.Singleton).As<ISettingsService>();
            builder.Register<UnityAnalyticsService>(Lifetime.Singleton).As<IAnalyticsService>().AsImplementedInterfaces();
            builder.Register<BiomeProgressionTree>(Lifetime.Singleton);
            builder.Register<ProgressionService>(Lifetime.Singleton).As<IProgressionService>();
            builder.Register<LocalizationService>(Lifetime.Singleton).As<ILocalizationService>();
            builder.Register<AddressableLoader>(Lifetime.Singleton).As<IAddressableLoader>().AsImplementedInterfaces();

            // Register Core Scoring, Pathfinding & Adaptive Difficulty Engine
            builder.Register<ScoreCalculator>(Lifetime.Singleton).As<IScoreCalculator>();
            builder.Register<LeaderboardRepository>(Lifetime.Singleton);
            builder.Register<AStarPathfinder>(Lifetime.Singleton).As<IPathfinder>();
            builder.Register<PlayerPerformanceTracker>(Lifetime.Singleton);
            builder.Register<AdaptiveDifficultyEngine>(Lifetime.Singleton).As<IDifficultyProvider>();

            // Register Audio & Haptic Services
            builder.Register<FMODAudioService>(Lifetime.Singleton).As<IAudioService>().AsImplementedInterfaces();
            builder.Register<MusicParameterController>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<AmbienceController>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<HapticFeedbackService>(Lifetime.Singleton).As<IHapticFeedbackService>().AsImplementedInterfaces();

            // Register MessagePipe Infrastructure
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

            // Register State Transition Validator
            builder.Register<StateTransitionValidator>(Lifetime.Singleton).As<IStateTransitionValidator>();

            // Register Individual Game States
            builder.Register<BootState>(Lifetime.Singleton).AsSelf().As<IGameState>();
            builder.Register<MainMenuState>(Lifetime.Singleton).AsSelf().As<IGameState>();
            builder.Register<GameplayState>(Lifetime.Singleton).AsSelf().As<IGameState>();
            builder.Register<PausedState>(Lifetime.Singleton).AsSelf().As<IGameState>();
            builder.Register<LevelCompleteState>(Lifetime.Singleton).AsSelf().As<IGameState>();
            builder.Register<GameOverState>(Lifetime.Singleton).AsSelf().As<IGameState>();

            // Register Game State Machine (resolves IEnumerable<IGameState>)
            builder.Register<GameStateMachine>(Lifetime.Singleton).As<IGameStateMachine>();
        }
    }
}
