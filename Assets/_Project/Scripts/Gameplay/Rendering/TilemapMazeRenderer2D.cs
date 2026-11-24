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
        private readonly Dictionary<MazeCell, GameObject> _cellObjects = new Dictionary<MazeCell, GameObject>();
        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();

        private MazeGrid _currentGrid;
        private BiomeDefinition _currentBiome;
        private Texture2D _unitTexture;
        private Sprite _unitSprite;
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
        public int SpawnedCellObjectCount => _cellObjects.Count;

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
            EnsureUnitSprite();

            float half = _cellSize * 0.5f;
            const float wallThickness = 0.12f;
            BiomeColorPalette palette = _currentBiome.Palette;
            MazeCell startCell = grid.StartCell.GetOrElse(new MazeCell(-1, -1));
            MazeCell endCell = grid.EndCell.GetOrElse(new MazeCell(-1, -1));

            foreach (MazeCell cell in grid.GetAllCells())
            {
                _cellStates[cell] = CellVisualState.Default;

                var cellGo = new GameObject($"Cell2D_{cell.X}_{cell.Y}");
                cellGo.transform.SetParent(transform, worldPositionStays: false);

                Vector3 targetLocalPos = new Vector3(cell.X * _cellSize, cell.Y * _cellSize, 0f);
                cellGo.transform.localPosition = targetLocalPos;

                Color floorColor = palette.PathColor;
                if (cell == startCell) floorColor = palette.StartTile;
                else if (cell == endCell) floorColor = palette.EndTile;
                AddVisualQuad(cellGo, "Floor", Vector2.zero, new Vector2(_cellSize, _cellSize), floorColor, sortingOrder: 0);

                var animator = cellGo.AddComponent<TileAnimator>();
                float staggerDelay = (cell.X + cell.Y) * _revealStaggerPerTileSeconds;
                animator.PlayReveal(targetLocalPos, staggerDelay);

                // Generate 2D wall colliders and visuals on missing connections
                if (!grid.IsConnected(cell, Direction.North))
                {
                    AddWall2D(cellGo, new Vector2(0f, half), new Vector2(_cellSize + wallThickness, wallThickness), palette.WallColor);
                }
                if (!grid.IsConnected(cell, Direction.East))
                {
                    AddWall2D(cellGo, new Vector2(half, 0f), new Vector2(wallThickness, _cellSize + wallThickness), palette.WallColor);
                }
                if (cell.Y == 0 && !grid.IsConnected(cell, Direction.South))
                {
                    AddWall2D(cellGo, new Vector2(0f, -half), new Vector2(_cellSize + wallThickness, wallThickness), palette.WallColor);
                }
                if (cell.X == 0 && !grid.IsConnected(cell, Direction.West))
                {
                    AddWall2D(cellGo, new Vector2(-half, 0f), new Vector2(wallThickness, _cellSize + wallThickness), palette.WallColor);
                }

                _cellObjects[cell] = cellGo;
                _spawnedObjects.Add(cellGo);
            }

            return UniTask.CompletedTask;
        }

        private void EnsureUnitSprite()
        {
            if (_unitSprite != null)
            {
                return;
            }

            _unitTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "TilemapMazeRenderer2D_UnitTex",
                filterMode = FilterMode.Point
            };
            _unitTexture.SetPixel(0, 0, Color.white);
            _unitTexture.Apply();

            _unitSprite = Sprite.Create(
                _unitTexture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit: 1f);
            _unitSprite.name = "TilemapMazeRenderer2D_UnitSprite";
        }

        private void AddWall2D(GameObject cellGo, Vector2 offset, Vector2 size, Color wallColor)
        {
            var collider = cellGo.AddComponent<BoxCollider2D>();
            collider.offset = offset;
            collider.size = size;

            AddVisualQuad(cellGo, "Wall", offset, size, wallColor, sortingOrder: 2);
        }

        private void AddVisualQuad(GameObject parent, string childName, Vector2 offset, Vector2 size, Color color, int sortingOrder)
        {
            var visualGo = new GameObject(childName);
            visualGo.transform.SetParent(parent.transform, worldPositionStays: false);
            visualGo.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            visualGo.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = _unitSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
        }

        /// <inheritdoc />
        public void UpdateCell(MazeCell cell, CellVisualState state)
        {
            if (_currentGrid == null) return;
            if (_currentGrid.GetCell(cell.X, cell.Y).IsSome)
            {
                _cellStates[cell] = state;
                if (_cellObjects.TryGetValue(cell, out GameObject cellGo) && cellGo != null)
                {
                    cellGo.SetActive(state != CellVisualState.Hidden);
                }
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
            _cellObjects.Clear();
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
            DestroyUnitSprite();
        }

        private void OnDestroy()
        {
            DestroyUnitSprite();
        }

        private void DestroyUnitSprite()
        {
            if (_unitSprite != null)
            {
                if (Application.isPlaying) Destroy(_unitSprite);
                else DestroyImmediate(_unitSprite);
                _unitSprite = null;
            }

            if (_unitTexture != null)
            {
                if (Application.isPlaying) Destroy(_unitTexture);
                else DestroyImmediate(_unitTexture);
                _unitTexture = null;
            }
        }
    }
}
