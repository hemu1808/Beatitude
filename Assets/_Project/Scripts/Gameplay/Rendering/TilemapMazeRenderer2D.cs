using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Tiles;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Beatitude.Gameplay.Rendering
{
    /// <summary>
    /// 2D maze renderer operating in the XY plane.
    /// Consumes a <see cref="MazeGrid"/> and generates floor tiles, missing-connection walls,
    /// and staggered <see cref="TileAnimator"/> entrance animations tinted by <see cref="BiomeDefinition"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TilemapMazeRenderer2D : MonoBehaviour, IMazeRenderer
    {
        [SerializeField] private float _cellSize = 1.0f;
        [SerializeField] private float _revealStaggerPerTileSeconds = 0.02f;

        private readonly Dictionary<MazeCell, CellVisualState> _cellStates = new Dictionary<MazeCell, CellVisualState>();
        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();

        private MazeGrid _currentGrid;
        private BiomeDefinition _currentBiome;
        private bool _disposed;

        /// <inheritdoc />
        public RenderMode Mode => RenderMode.Mode2D;

        /// <inheritdoc />
        public float CellSize
        {
            get => _cellSize;
            set => _cellSize = Mathf.Max(0.1f, value);
        }

        /// <summary>Gets the number of spawned 2D cell GameObjects.</summary>
        public int SpawnedCellObjectCount => _spawnedObjects.Count;

        /// <inheritdoc />
        public UniTask RenderAsync(MazeGrid grid, BiomeDefinition biome)
        {
            Clear();

            if (grid == null)
            {
                return UniTask.CompletedTask;
            }

            _currentGrid = grid;
            _currentBiome = biome != null ? biome : BiomeDefinition.CreatePreset(BiomeType.Stone);

            foreach (MazeCell cell in grid.GetAllCells())
            {
                _cellStates[cell] = CellVisualState.Default;

                var cellGo = new GameObject($"Cell2D_{cell.X}_{cell.Y}");
                cellGo.transform.SetParent(transform, worldPositionStays: false);

                Vector3 targetLocalPos = new Vector3(cell.X * _cellSize, cell.Y * _cellSize, 0f);
                cellGo.transform.localPosition = targetLocalPos;

                var animator = cellGo.AddComponent<TileAnimator>();
                float staggerDelay = (cell.X + cell.Y) * _revealStaggerPerTileSeconds;
                animator.PlayReveal(targetLocalPos, staggerDelay);

                _spawnedObjects.Add(cellGo);
            }

            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public void UpdateCell(MazeCell cell, CellVisualState state)
        {
            if (_currentGrid == null) return;
            if (_currentGrid.GetCell(cell.X, cell.Y).IsSome)
            {
                _cellStates[cell] = state;
            }
        }

        /// <inheritdoc />
        public CellVisualState GetCellState(MazeCell cell)
        {
            return _cellStates.TryGetValue(cell, out CellVisualState state)
                ? state
                : CellVisualState.Default;
        }

        /// <inheritdoc />
        public Vector3 GetWorldPosition(MazeCell cell)
        {
            Vector3 local = new Vector3(cell.X * _cellSize, cell.Y * _cellSize, 0f);
            return transform != null ? transform.TransformPoint(local) : local;
        }

        /// <inheritdoc />
        public Option<MazeCell> GetCellAtWorldPosition(Vector3 worldPos)
        {
            if (_currentGrid == null)
            {
                return Option<MazeCell>.None;
            }

            Vector3 local = transform != null ? transform.InverseTransformPoint(worldPos) : worldPos;
            int gx = Mathf.RoundToInt(local.x / _cellSize);
            int gy = Mathf.RoundToInt(local.y / _cellSize);

            return _currentGrid.GetCell(gx, gy);
        }

        /// <inheritdoc />
        public void Clear()
        {
            _cellStates.Clear();
            _currentGrid = null;

            for (int i = _spawnedObjects.Count - 1; i >= 0; i--)
            {
                if (_spawnedObjects[i] != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(_spawnedObjects[i]);
                    }
                    else
                    {
                        DestroyImmediate(_spawnedObjects[i]);
                    }
                }
            }

            _spawnedObjects.Clear();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Clear();
        }
    }
}
