using System;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Camera;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Player;
using Beatitude.Systems.Analytics;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Beatitude.Gameplay.Rendering
{
    /// <summary>
    /// Creates and hot-swaps <see cref="IMazeRenderer"/> implementations (<see cref="RenderMode.Mode2D"/>
    /// and <see cref="RenderMode.Mode3D"/>) at runtime without reloading the scene.
    /// </summary>
    public sealed class RendererFactory : IDisposable
    {
        private readonly IAnalyticsService _analyticsService;
        private readonly Transform _parentRoot;
        private IMazeRenderer _activeRenderer;
        private GameObject _activeHostObject;
        private bool _disposed;

        /// <summary>Gets the currently active maze renderer instance.</summary>
        public IMazeRenderer ActiveRenderer => _activeRenderer;

        /// <summary>
        /// Initializes a new instance of the <see cref="RendererFactory"/> class.
        /// </summary>
        public RendererFactory(IAnalyticsService analyticsService = null, Transform parentRoot = null)
        {
            _analyticsService = analyticsService;
            _parentRoot = parentRoot;
        }

        /// <summary>
        /// Instantiates and returns a new <see cref="IMazeRenderer"/> for the requested <paramref name="mode"/>.
        /// </summary>
        public UniTask<IMazeRenderer> CreateAsync(RenderMode mode)
        {
            DestroyActiveRenderer();

            _activeHostObject = new GameObject($"MazeRenderer_{mode}");
            if (_parentRoot != null)
            {
                _activeHostObject.transform.SetParent(_parentRoot, worldPositionStays: false);
            }

            _activeRenderer = mode == RenderMode.Mode3D
                ? (IMazeRenderer)_activeHostObject.AddComponent<MeshMazeRenderer3D>()
                : _activeHostObject.AddComponent<TilemapMazeRenderer2D>();

            return UniTask.FromResult(_activeRenderer);
        }

        /// <summary>
        /// Hot-swaps from <paramref name="current"/> to <paramref name="newMode"/> and immediately
        /// re-renders <paramref name="grid"/> with <paramref name="biome"/> without reloading the scene.
        /// </summary>
        public async UniTask<IMazeRenderer> SwitchModeAsync(
            IMazeRenderer current,
            RenderMode newMode,
            MazeGrid grid,
            BiomeDefinition biome = null,
            PlayerController player = null,
            IsometricCameraController cameraController = null)
        {
            string previousMode = current != null ? current.Mode.ToString() : "None";
            MazeCell preservedCell = player != null ? player.CurrentCell : new MazeCell(0, 0);
            current?.Dispose();

            var nextRenderer = await CreateAsync(newMode);
            if (grid != null)
            {
                await nextRenderer.RenderAsync(grid, biome);
            }

            if (player != null)
            {
                player.ActiveRenderMode = newMode;
                Vector3 newWorldPos = nextRenderer.GetWorldPosition(preservedCell);
                player.TeleportTo(newWorldPos, preservedCell);
            }

            if (cameraController != null)
            {
                cameraController.ActiveRenderMode = newMode;
                if (player != null)
                {
                    cameraController.SetTargetPosition(player.WorldPosition);
                }
            }

            _analyticsService?.RecordEvent(
                AnalyticsEvents.RendererModeChanged,
                AnalyticsEvents.RendererModeParams(previousMode, newMode.ToString()));

            return nextRenderer;
        }

        private void DestroyActiveRenderer()
        {
            _activeRenderer?.Dispose();
            _activeRenderer = null;

            if (_activeHostObject != null)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(_activeHostObject);
                }
                else
                {
                    Object.DestroyImmediate(_activeHostObject);
                }

                _activeHostObject = null;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            DestroyActiveRenderer();
        }
    }
}
