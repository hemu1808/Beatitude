using VContainer;
using VContainer.Unity;

namespace Beatitude.Infrastructure.DI
{
    /// <summary>
    /// Scene scope for gameplay scenes.
    /// </summary>
    public class GameplayLifetimeScope : LifetimeScope
    {
        /// <summary>
        /// Configures the dependency injection container for gameplay.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            // Placeholder: builder.Register<MazeRenderer>(Lifetime.Scoped).As<IMazeRenderer>();
            // Placeholder: builder.Register<MotionInputProvider>(Lifetime.Scoped).As<IMotionInputProvider>();
            // Placeholder: builder.RegisterComponentInHierarchy<PlayerController>();
        }
    }
}
