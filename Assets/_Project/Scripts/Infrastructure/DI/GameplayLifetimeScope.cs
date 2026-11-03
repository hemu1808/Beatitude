using Beatitude.Gameplay.Camera;
using Beatitude.Gameplay.Input;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Rendering;
using VContainer;
using VContainer.Unity;

namespace Beatitude.Infrastructure.DI
{
    /// <summary>
    /// Scene lifetime scope for gameplay scenes.
    /// Wires the Gyro Input Pipeline, 2D/3D Renderer Factory, Level Controller, Player Controller, and Camera Controller.
    /// </summary>
    public sealed class GameplayLifetimeScope : LifetimeScope
    {
        /// <summary>
        /// Configures the dependency injection container for gameplay.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            // Input Pipeline Registrations
            builder.Register<SensorSettings>(Lifetime.Scoped);
            builder.Register<SensorSmoothingFilter>(Lifetime.Scoped);
            builder.Register<GyroCalibrator>(Lifetime.Scoped);

            builder.Register<GyroscopeInputProvider>(Lifetime.Scoped).As<IMotionInputProvider>().AsSelf();
            builder.Register<AccelerometerInputProvider>(Lifetime.Scoped).As<IMotionInputProvider>().AsSelf();
            builder.Register<TouchJoystickInputProvider>(Lifetime.Scoped).As<IMotionInputProvider>().AsSelf();
            builder.Register<KeyboardInputProvider>(Lifetime.Scoped).As<IMotionInputProvider>().AsSelf();
            builder.Register<InputRouter>(Lifetime.Scoped);

            // Rendering & Level Lifecycle Registrations
            builder.Register<RendererFactory>(Lifetime.Scoped);
            builder.Register<LevelLoader>(Lifetime.Scoped);
            builder.Register<LevelCompleteEvaluator>(Lifetime.Scoped);
            builder.Register<LevelController>(Lifetime.Scoped);

            // Scene Hierarchy Component Registrations
            builder.RegisterComponentInHierarchy<PlayerController>().As<IPlayerController>().AsSelf();
            builder.RegisterComponentInHierarchy<IsometricCameraController>().As<ICameraController>().AsSelf();
        }
    }
}
