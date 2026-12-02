using System.Collections.Generic;
using Beatitude.Audio;
using Beatitude.Core.GameState;
using Beatitude.Core.Scoring;
using Beatitude.Gameplay.Input;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Localization;
using Beatitude.Systems.Settings;
using Beatitude.UI;
using Beatitude.UI.Screens;
using MessagePipe;
using VContainer;
using VContainer.Unity;

namespace Beatitude.Infrastructure.DI
{
    /// <summary>
    /// Scene lifetime scope for UI navigation and screens.
    /// Registers all <see cref="IScreen"/> implementations and the stack-based <see cref="ScreenNavigator"/>
    /// without circular constructor dependencies.
    /// </summary>
    [UnityEngine.RequireComponent(typeof(SanctuaryView))]
    public sealed class UILifetimeScope : LifetimeScope
    {
        /// <summary>
        /// Configures the dependency injection container for UI.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(GetComponent<SanctuaryView>());

            builder.Register(r => new MainMenuScreen(r.Resolve<IGameStateMachine>()), Lifetime.Scoped)
                .AsSelf()
                .As<IScreen>();

            builder.Register(r => new GameplayHUDScreen(
                r.Resolve<ISubscriber<PlayerPositionChangedEvent>>(),
                r.Resolve<ISubscriber<CollectiblePickedUpEvent>>(),
                r.Resolve<IPublisher<PauseRequestedEvent>>()), Lifetime.Scoped)
                .AsSelf()
                .As<IScreen>();

            builder.Register(r => new PauseScreen(r.Resolve<IPublisher<ResumeRequestedEvent>>()), Lifetime.Scoped)
                .AsSelf()
                .As<IScreen>();

            builder.Register(_ => new LevelCompleteScreen(), Lifetime.Scoped)
                .AsSelf()
                .As<IScreen>();

            builder.Register(r => new SettingsScreen(
                r.Resolve<ISettingsService>(),
                r.Resolve<ILocalizationService>()), Lifetime.Scoped)
                .AsSelf()
                .As<IScreen>();

            builder.Register(r => new CalibrationScreen(
                r.Resolve<GyroCalibrator>(),
                r.Resolve<IMotionInputProvider>()), Lifetime.Scoped)
                .AsSelf()
                .As<IScreen>();

            builder.Register(r => new LeaderboardScreen(r.Resolve<LeaderboardRepository>()), Lifetime.Scoped)
                .AsSelf()
                .As<IScreen>();

            builder.Register(r => new ScreenNavigator(
                r.Resolve<IEnumerable<IScreen>>(),
                r.Resolve<IAudioService>(),
                r.Resolve<IPublisher<ScreenPushedEvent>>(),
                r.Resolve<IPublisher<ScreenPoppedEvent>>()), Lifetime.Scoped);
        }
    }
}
