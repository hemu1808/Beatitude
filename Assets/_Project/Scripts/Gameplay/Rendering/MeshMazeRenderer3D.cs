using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Beatitude.Gameplay.Rendering
{
    /// <summary>
    /// 3D procedural mesh maze renderer operating in the XZ plane for isometric 3D presentation.
    /// Builds batched, vertex-colored floor quads and deduplicated 3D volumetric wall prisms
    /// directly from <see cref="MazeGrid"/> topology (Monument Valley flat-shaded look).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MeshMazeRenderer3D : MonoBehaviour, IMazeRenderer
    {
        [SerializeField] private float _cellSize = 1.0f;
        [SerializeField] private float _wallHeight = 0.85f;
        [SerializeField] private float _wallThickness = 0.14f;

        private readonly Dictionary<MazeCell, CellVisualState> _cellStates = new Dictionary<MazeCell, CellVisualState>();

        private MazeGrid _currentGrid;
        private BiomeDefinition _currentBiome;
        private Mesh _floorMesh;
        private Mesh _wallMesh;
        private MeshFilter _floorMeshFilter;
        private MeshFilter _wallMeshFilter;
        private MeshCollider _wallMeshCollider;
        private Material _sharedDefaultMaterial;
        private bool _disposed;

        /// <inheritdoc />
        public RenderMode Mode => RenderMode.Mode3D;

        /// <inheritdoc />
        public float CellSize
        {
            get => _cellSize;
            set => _cellSize = Mathf.Max(0.1f, value);
        }

        /// <summary>Gets the procedurally generated batched floor mesh.</summary>
        public Mesh GeneratedFloorMesh => _floorMesh;

        /// <summary>Gets the procedurally generated batched wall mesh.</summary>
        public Mesh GeneratedWallMesh => _wallMesh;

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

            EnsureMeshContainers();
            BuildProceduralMeshes(grid, _currentBiome.Palette);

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
            Vector3 local = new Vector3(cell.X * _cellSize, 0f, cell.Y * _cellSize);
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
            int gz = Mathf.RoundToInt(local.z / _cellSize);

            return _currentGrid.GetCell(gx, gz);
        }

        /// <inheritdoc />
        public void Clear()
        {
            _cellStates.Clear();
            _currentGrid = null;

            if (_floorMesh != null)
            {
                if (Application.isPlaying) Destroy(_floorMesh);
                else DestroyImmediate(_floorMesh);
                _floorMesh = null;
            }

            if (_wallMesh != null)
            {
                if (Application.isPlaying) Destroy(_wallMesh);
                else DestroyImmediate(_wallMesh);
                _wallMesh = null;
            }

            if (_sharedDefaultMaterial != null)
            {
                if (Application.isPlaying) Destroy(_sharedDefaultMaterial);
                else DestroyImmediate(_sharedDefaultMaterial);
                _sharedDefaultMaterial = null;
            }
        }

        private void EnsureMeshContainers()
        {
            if (_sharedDefaultMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                                ?? Shader.Find("Sprites/Default")
                                ?? Shader.Find("Standard");
                if (shader != null)
                {
                    _sharedDefaultMaterial = new Material(shader) { name = "MazeProceduralMaterial3D" };
                }
            }

            if (_floorMeshFilter == null)
            {
                var floorGo = new GameObject("FloorBatch3D");
                floorGo.transform.SetParent(transform, worldPositionStays: false);
                _floorMeshFilter = floorGo.AddComponent<MeshFilter>();
                var floorRenderer = floorGo.AddComponent<MeshRenderer>();
                if (_sharedDefaultMaterial != null)
                {
                    floorRenderer.sharedMaterial = _sharedDefaultMaterial;
                }
            }

            if (_wallMeshFilter == null)
            {
                var wallGo = new GameObject("WallBatch3D");
                wallGo.transform.SetParent(transform, worldPositionStays: false);
                _wallMeshFilter = wallGo.AddComponent<MeshFilter>();
                var wallRenderer = wallGo.AddComponent<MeshRenderer>();
                if (_sharedDefaultMaterial != null)
                {
                    wallRenderer.sharedMaterial = _sharedDefaultMaterial;
                }
                _wallMeshCollider = wallGo.AddComponent<MeshCollider>();
            }
        }

        private void BuildProceduralMeshes(MazeGrid grid, BiomeColorPalette palette)
        {
            var floorVerts = new List<Vector3>(grid.CellCount * 4);
            var floorColors = new List<Color>(grid.CellCount * 4);
            var floorUvs = new List<Vector2>(grid.CellCount * 4);
            var floorTris = new List<int>(grid.CellCount * 6);

            var wallVerts = new List<Vector3>();
            var wallColors = new List<Color>();
            var wallUvs = new List<Vector2>();
            var wallTris = new List<int>();

            float half = _cellSize * 0.5f;
            float halfThick = _wallThickness * 0.5f;

            var startCell = grid.StartCell.GetOrElse(new MazeCell(-1, -1));
            var endCell = grid.EndCell.GetOrElse(new MazeCell(-1, -1));

            foreach (MazeCell cell in grid.GetAllCells())
            {
                _cellStates[cell] = CellVisualState.Default;
                Vector3 center = new Vector3(cell.X * _cellSize, 0f, cell.Y * _cellSize);

                Color cellColor = palette.PathColor;
                if (cell == startCell) cellColor = palette.StartTile;
                else if (cell == endCell) cellColor = palette.EndTile;

                AddQuad(
                    floorVerts,
                    floorColors,
                    floorUvs,
                    floorTris,
                    center + new Vector3(-half, 0f, -half),
                    center + new Vector3(-half, 0f, half),
                    center + new Vector3(half, 0f, half),
                    center + new Vector3(half, 0f, -half),
                    cellColor);

                // Deduplicate interior edges: emit North & East for all cells, plus South (y==0) & West (x==0) borders
                if (!grid.IsConnected(cell, Direction.North))
                {
                    AddVolumetricWallBox(
                        wallVerts, wallColors, wallUvs, wallTris,
                        new Vector3(center.x, _wallHeight * 0.5f, center.z + half),
                        new Vector3(_cellSize + _wallThickness, _wallHeight, _wallThickness),
                        palette.WallColor, palette.WallShadow);
                }

                if (!grid.IsConnected(cell, Direction.East))
                {
                    AddVolumetricWallBox(
                        wallVerts, wallColors, wallUvs, wallTris,
                        new Vector3(center.x + half, _wallHeight * 0.5f, center.z),
                        new Vector3(_wallThickness, _wallHeight, _cellSize + _wallThickness),
                        palette.WallColor, palette.WallShadow);
                }

                if (cell.Y == 0 && !grid.IsConnected(cell, Direction.South))
                {
                    AddVolumetricWallBox(
                        wallVerts, wallColors, wallUvs, wallTris,
                        new Vector3(center.x, _wallHeight * 0.5f, center.z - half),
                        new Vector3(_cellSize + _wallThickness, _wallHeight, _wallThickness),
                        palette.WallColor, palette.WallShadow);
                }

                if (cell.X == 0 && !grid.IsConnected(cell, Direction.West))
                {
                    AddVolumetricWallBox(
                        wallVerts, wallColors, wallUvs, wallTris,
                        new Vector3(center.x - half, _wallHeight * 0.5f, center.z),
                        new Vector3(_wallThickness, _wallHeight, _cellSize + _wallThickness),
                        palette.WallColor, palette.WallShadow);
                }
            }

            _floorMesh = new Mesh { name = "MazeFloorMesh3D" };
            _floorMesh.MarkDynamic();
            _floorMesh.SetVertices(floorVerts);
            _floorMesh.SetColors(floorColors);
            _floorMesh.SetUVs(0, floorUvs);
            _floorMesh.SetTriangles(floorTris, 0);
            _floorMesh.RecalculateNormals();
            _floorMesh.RecalculateBounds();
            _floorMeshFilter.sharedMesh = _floorMesh;

            _wallMesh = new Mesh { name = "MazeWallMesh3D" };
            _wallMesh.MarkDynamic();
            _wallMesh.SetVertices(wallVerts);
            _wallMesh.SetColors(wallColors);
            _wallMesh.SetUVs(0, wallUvs);
            _wallMesh.SetTriangles(wallTris, 0);
            _wallMesh.RecalculateNormals();
            _wallMesh.RecalculateBounds();
            _wallMeshFilter.sharedMesh = _wallMesh;
            if (_wallMeshCollider != null && wallVerts.Count > 0)
            {
                _wallMeshCollider.sharedMesh = _wallMesh;
            }
        }

        private static void AddVolumetricWallBox(
            List<Vector3> verts,
            List<Color> colors,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 boxCenter,
            Vector3 size,
            Color topColor,
            Color sideShadowColor)
        {
            Vector3 ext = size * 0.5f;

            Vector3 p0 = boxCenter + new Vector3(-ext.x, -ext.y, -ext.z);
            Vector3 p1 = boxCenter + new Vector3(-ext.x, -ext.y, ext.z);
            Vector3 p2 = boxCenter + new Vector3(ext.x, -ext.y, ext.z);
            Vector3 p3 = boxCenter + new Vector3(ext.x, -ext.y, -ext.z);

            Vector3 p4 = boxCenter + new Vector3(-ext.x, ext.y, -ext.z);
            Vector3 p5 = boxCenter + new Vector3(-ext.x, ext.y, ext.z);
            Vector3 p6 = boxCenter + new Vector3(ext.x, ext.y, ext.z);
            Vector3 p7 = boxCenter + new Vector3(ext.x, ext.y, -ext.z);

            // Top face (Monument Valley illuminated cap)
            AddQuad(verts, colors, uvs, tris, p4, p5, p6, p7, topColor);

            // 4 vertical side faces (shaded terracotta extrusion)
            Color northSouthShade = Color.Lerp(topColor, sideShadowColor, 0.55f);
            AddQuad(verts, colors, uvs, tris, p0, p4, p7, p3, northSouthShade); // South face
            AddQuad(verts, colors, uvs, tris, p2, p6, p5, p1, northSouthShade); // North face
            AddQuad(verts, colors, uvs, tris, p3, p7, p6, p2, sideShadowColor); // East face
            AddQuad(verts, colors, uvs, tris, p1, p5, p4, p0, sideShadowColor); // West face
        }

        private static void AddQuad(
            List<Vector3> verts,
            List<Color> colors,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 v0,
            Vector3 v1,
            Vector3 v2,
            Vector3 v3,
            Color color)
        {
            int idx = verts.Count;
            verts.Add(v0);
            verts.Add(v1);
            verts.Add(v2);
            verts.Add(v3);

            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);

            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(1f, 0f));

            tris.Add(idx + 0);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
            tris.Add(idx + 0);
            tris.Add(idx + 2);
            tris.Add(idx + 3);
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
