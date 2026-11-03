using Beatitude.UI;
using Beatitude.UI.Screens;
using VContainer;
using VContainer.Unity;

namespace Beatitude.Infrastructure.DI
{
    /// <summary>
    /// Scene lifetime scope for UI navigation and screens.
    /// Registers all <see cref="IScreen"/> implementations and the stack-based <see cref="ScreenNavigator"/>.
    /// </summary>
    public sealed class UILifetimeScope : LifetimeScope
    {
        /// <summary>
        /// Configures the dependency injection container for UI.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<MainMenuScreen>(Lifetime.Scoped).AsSelf().As<IScreen>();
            builder.Register<GameplayHUDScreen>(Lifetime.Scoped).AsSelf().As<IScreen>();
            builder.Register<PauseScreen>(Lifetime.Scoped).AsSelf().As<IScreen>();
            builder.Register<LevelCompleteScreen>(Lifetime.Scoped).AsSelf().As<IScreen>();
            builder.Register<SettingsScreen>(Lifetime.Scoped).AsSelf().As<IScreen>();
            builder.Register<CalibrationScreen>(Lifetime.Scoped).AsSelf().As<IScreen>();
            builder.Register<LeaderboardScreen>(Lifetime.Scoped).AsSelf().As<IScreen>();

            builder.Register<ScreenNavigator>(Lifetime.Scoped);
        }
    }
}
