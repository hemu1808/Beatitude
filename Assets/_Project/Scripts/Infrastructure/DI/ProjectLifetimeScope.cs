using Beatitude.Audio;
using Beatitude.Core.GameState;
using Beatitude.Core.GameState.States;
using Beatitude.Core.GameState.Transitions;
using Beatitude.Infrastructure.Events;
using Beatitude.Infrastructure.Stubs;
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
    /// Manages application-wide singletons, core state machine, service stubs, and MessagePipe event brokers.
    /// </summary>
    public class ProjectLifetimeScope : LifetimeScope
    {
        /// <summary>
        /// Configures the dependency injection container.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            // Register Services
            builder.Register<StubSaveService>(Lifetime.Singleton).As<ISaveService>();
            builder.Register<StubSettingsService>(Lifetime.Singleton).As<ISettingsService>();
            builder.Register<NullAnalyticsService>(Lifetime.Singleton).As<IAnalyticsService>();
            builder.Register<StubAudioService>(Lifetime.Singleton).As<IAudioService>();
            builder.Register<StubProgressionService>(Lifetime.Singleton).As<IProgressionService>();
            builder.Register<StubLocalizationService>(Lifetime.Singleton).As<ILocalizationService>();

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
