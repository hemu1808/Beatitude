using VContainer;
using VContainer.Unity;

namespace Beatitude.Infrastructure.DI
{
    /// <summary>
    /// Scene scope for UI scenes.
    /// </summary>
    public class UILifetimeScope : LifetimeScope
    {
        /// <summary>
        /// Configures the dependency injection container for UI.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            // Placeholder: builder.Register<ScreenNavigator>(Lifetime.Scoped);
            // Placeholder: register various IScreen implementations here
        }
    }
}
