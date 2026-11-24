using Beatitude.Audio;
using Beatitude.Gameplay.Camera;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Rendering;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Analytics;
using Beatitude.Systems.Progression;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Beatitude.Infrastructure.DI
{
    /// <summary>
    /// Scene lifetime scope for gameplay scenes.
    /// Wires the 2D/3D Renderer Factory, Level Controller, Player Controller, and Camera Controller.
    /// Sensor calibration and InputRouter are inherited from <see cref="ProjectLifetimeScope"/>.
    /// </summary>
    public sealed class GameplayLifetimeScope : LifetimeScope
    {
        [SerializeField] private CameraSettings _cameraSettings;

        /// <summary>
        /// Configures the dependency injection container for gameplay.
        /// </summary>
        /// <param name="builder">The container builder.</param>
        protected override void Configure(IContainerBuilder builder)
        {
            // Camera configuration: IsometricCameraController.Construct takes CameraSettings,
            // so it must always be resolvable. Fall back to runtime defaults when no asset is assigned.
            builder.RegisterInstance(_cameraSettings != null
                ? _cameraSettings
                : ScriptableObject.CreateInstance<CameraSettings>());

            // Rendering & Level Lifecycle Registrations
            builder.Register(r => new RendererFactory(r.Resolve<IAnalyticsService>()), Lifetime.Scoped);
            builder.Register<LevelLoader>(Lifetime.Scoped);
            builder.Register<LevelCompleteEvaluator>(Lifetime.Scoped);
            builder.Register(r => new LevelController(
                r.Resolve<IProgressionService>(),
                r.Resolve<IPublisher<MazeGeneratedEvent>>(),
                r.Resolve<IPublisher<CollectiblePickedUpEvent>>(),
                r.Resolve<IPublisher<LevelCompletedEvent>>(),
                r.Resolve<IPublisher<BiomeChangedEvent>>(),
                r.Resolve<ISubscriber<PlayerPositionChangedEvent>>(),
                r.Resolve<IAudioService>()), Lifetime.Scoped)
                .AsSelf()
                .AsImplementedInterfaces();

            // Scene Hierarchy Component Registrations
            builder.RegisterComponentInHierarchy<PlayerController>().As<IPlayerController>().AsSelf();
            builder.RegisterComponentInHierarchy<IsometricCameraController>().As<ICameraController>().AsSelf();

            // Session lifecycle entry point (generates/renders maze on entering GameplayState and ticks LevelController)
            builder.RegisterEntryPoint<GameplaySessionRunner>();
        }
    }
}
