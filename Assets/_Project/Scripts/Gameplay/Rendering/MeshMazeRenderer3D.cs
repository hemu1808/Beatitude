using System.Collections.Generic;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Mechanisms;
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
        [SerializeField] private float _wallHeight = 0.33f;
        private const float _wallThickness = Beatitude.Gameplay.Player.PlayerPhysicsBody.WallThickness;

        private readonly Dictionary<MazeCell, CellVisualState> _cellStates = new Dictionary<MazeCell, CellVisualState>();

        private readonly Dictionary<MazeCell, GameObject> _crystals = new Dictionary<MazeCell, GameObject>();
        private Mesh _crystalMesh;
        private BoardEffects _decor;
        private VoidLantern _lantern;
        internal BoardEffects Decor => _decor ??= new BoardEffects(transform, _sharedDefaultMaterial);
        private Mesh _ghostMesh;
        private GameObject _ghost;
        private MazeGrid _currentGrid;
        private BiomeDefinition _currentBiome;
        private Mesh _floorMesh;
        private Mesh _wallMesh;
        private MeshFilter _floorMeshFilter;
        private MeshFilter _wallMeshFilter;
        private readonly Dictionary<MazeCell, Color> _marks = new Dictionary<MazeCell, Color>();
        private readonly HashSet<MazeCell> _suns = new HashSet<MazeCell>();
        private GardenDuet _duet;
        private GardenBridgeView _bridge;
        private MovingWallMechanism _gate;
        private MazeCell _gateA, _gateB;
        private GameObject _door;
        private Material _doorMaterial;

        private static readonly int PearlPosition = Shader.PropertyToID("_PearlPosition");
        private int _collected;
        private bool _highContrast;
        private BiomeColorPalette FloorPalette => _highContrast
            ? _currentBiome.Palette.WithHighContrast() : _currentBiome.Palette;

        internal void SetHighContrast(bool enabled)
        {
            if (_currentGrid == null || _highContrast == enabled) return;
            _highContrast = enabled;
            // Rebuild just the two colored meshes. Preserve pickups, gates and discovery state.
            Release(_floorMesh);
            Release(_wallMesh);
            BuildProceduralMeshes(_currentGrid, FloorPalette);
        }

        public void ResetFeatures(bool highContrast = false)
        {
            _highContrast = highContrast;
            _marks.Clear();
            _suns.Clear();
            _duet = null;
            _bridge?.Hide();
            _gate = null;
            if (_door != null) _door.SetActive(false);
        }

        public void MarkSun(MazeCell cell) => _suns.Add(cell);

        public void Mark(MazeCell cell, Color color) => _marks[cell] = color;

        public void SetBridge(GardenDuet duet)
        {
            _duet = duet;
            Mark(duet.BridgePlate, new Color(1f, .69f, .21f));
        }

        public void TickBridge(bool reducedMotion)
        {
            if (_duet != null) _bridge?.Pose(_duet, reducedMotion);
        }

        public void SetGate(MazeCell a, MazeCell b, MovingWallMechanism gate, MazeCell? remote = null)
        {
            _gate = gate;
            _gateA = a;
            _gateB = b;
            if (remote.HasValue) Mark(remote.Value, new Color(.10f, .78f, .88f));
            else Mark(a, new Color(1f, 0.69f, 0.21f));
        }

        private bool GateEdge(MazeCell cell, int dx, int dy)
        {
            if (_gate == null) return false;
            var other = new MazeCell(cell.X + dx, cell.Y + dy);
            return (cell == _gateA && other == _gateB) || (cell == _gateB && other == _gateA);
        }

        // A hollow ring stays distinct from the solid player, even where paths overlap.
        public void ShowGhost(float x, float z)
        {
            if (_ghost == null)
            {
                _ghost = new GameObject("Personal best");
                _ghost.transform.SetParent(transform, false);
                _ghostMesh = CreateGhostMesh();
                _ghost.AddComponent<MeshFilter>().sharedMesh = _ghostMesh;
                _ghost.AddComponent<MeshRenderer>().sharedMaterial = _sharedDefaultMaterial;
            }
            if (!_ghost.activeSelf) _ghost.SetActive(true);
            _ghost.transform.localPosition = new Vector3(x, 0.028f, z);
        }

        public void HideGhost()
        {
            if (_ghost != null && _ghost.activeSelf) _ghost.SetActive(false);
        }

        private static Mesh CreateGhostMesh()
        {
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const int segments = 28;
            const float angle = 360f / segments;
            for (int i = 0; i < segments; i++)
            {
                var a = Quaternion.Euler(0, i * angle, 0) * Vector3.forward;
                var b = Quaternion.Euler(0, (i + 1) * angle, 0) * Vector3.forward;
                AddQuad(verts, colors, uvs, tris, a * 0.16f, a * 0.21f, b * 0.21f, b * 0.16f, Color.white);
                AddQuad(verts, colors, uvs, tris, a * 0.21f, a * 0.25f, b * 0.25f, b * 0.21f, new Color(0.36f, 0.15f, 0.56f));
            }
            var mesh = new Mesh { name = "Pace ring" };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        public void SetPearl(Vector3 position, MazeCell cell, bool lantern)
        {
            if (_sharedDefaultMaterial != null) _sharedDefaultMaterial.SetVector(PearlPosition, position);
            _lantern?.Focus(cell, lantern);
        }

        public void TickGate()
        {
            if (_gate == null || _door == null || !_door.activeSelf) return;
            _door.transform.position = (GetWorldPosition(_gateA) + GetWorldPosition(_gateB)) * 0.5f
                + Vector3.up * (_wallHeight * (0.5f - _gate.OpenProgress));
            if (_gate.OpenProgress >= 1f) _door.SetActive(false);
        }

        private void ShowGate()
        {
            if (_gate == null) return;
            if (_door == null)
            {
                _door = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _door.name = "Sun gate";
                _door.transform.SetParent(transform, false);
                _door.GetComponent<Collider>().enabled = false;
                _doorMaterial = new Material(_sharedDefaultMaterial);
                _doorMaterial.SetColor("_Tint", new Color(1f, 0.66f, 0.21f));
                _door.GetComponent<MeshRenderer>().sharedMaterial = _doorMaterial;
            }
            _door.SetActive(true);
            _door.transform.localScale = _gateA.X == _gateB.X
                ? new Vector3(_cellSize, _wallHeight, _wallThickness)
                : new Vector3(_wallThickness, _wallHeight, _cellSize);
            TickGate();
        }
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
            if (_currentBiome.BiomeType == BiomeType.Void && _sharedDefaultMaterial != null)
                _lantern = new VoidLantern(grid, _sharedDefaultMaterial, transform, _cellSize);
            BuildProceduralMeshes(grid, FloorPalette);
            ShowGate();
            if (_duet != null)
            {
                _bridge ??= new GardenBridgeView(transform, _sharedDefaultMaterial);
                _bridge.Show(_cellSize, _duet.BridgePivot);
                TickBridge(false);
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
            _lantern?.Dispose();
            _lantern = null;
            _decor?.Clear();
            _bridge?.Hide();
            if (_door != null) _door.SetActive(false);
            HideGhost();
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

            foreach (var crystal in _crystals.Values)
                Release(crystal);
            _crystals.Clear();
            _collected = 0;
        }

        private void EnsureMeshContainers()
        {
            if (_sharedDefaultMaterial == null)
            {
                Shader shader = Resources.Load<Shader>("Sanctuary/Stone");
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
                // The player uses grid collision. Avoid cooking an unused mesh collider.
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
            Vector3 boardSize = new Vector3(grid.Width * _cellSize, 0.45f, grid.Height * _cellSize);
            Vector3 midpoint = new Vector3((grid.Width - 1) * half, -0.24f, (grid.Height - 1) * half);
            AddVolumetricWallBox(wallVerts, wallColors, wallUvs, wallTris, midpoint,
                boardSize + new Vector3(0.28f, 0f, 0.28f), palette.WallColor, palette.WallShadow);
            AddVolumetricWallBox(wallVerts, wallColors, wallUvs, wallTris, midpoint + Vector3.down * 0.32f,
                new Vector3(boardSize.x + 0.08f, 0.22f, boardSize.z + 0.08f), palette.WallShadow, palette.WallShadow);

            var startCell = grid.StartCell.GetOrElse(new MazeCell(-1, -1));
            var endCell = grid.EndCell.GetOrElse(new MazeCell(-1, -1));

            foreach (MazeCell cell in grid.GetAllCells())
            {
                if (!_cellStates.ContainsKey(cell)) _cellStates[cell] = CellVisualState.Default;
                Vector3 center = new Vector3(cell.X * _cellSize, 0f, cell.Y * _cellSize);

                bool water = _duet != null && cell.Y == _duet.BridgePivot.Y;
                bool bridgeEdge = _duet != null && (cell == _duet.BridgePlate || cell == _duet.BridgePivot);
                Color cellColor = water ? new Color(.06f, .44f, .51f) : palette.PathColor;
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

                // Bake the fork markers into the floor. The eight rays distinguish them from pressure plates.
                if (_suns.Contains(cell))
                {
                    var sun = center + Vector3.up * .008f;
                    var bronze = _highContrast ? palette.WallShadow : new Color(.61f, .25f, .07f);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        var radial = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                        var side = new Vector3(radial.z, 0, -radial.x);
                        var middle = sun + radial * .235f;
                        AddQuad(floorVerts, floorColors, floorUvs, floorTris,
                            sun + radial * .19f, middle - side * .052f, sun + radial * .37f, middle + side * .052f, bronze);
                        var rim = sun + radial * .165f;
                        AddQuad(floorVerts, floorColors, floorUvs, floorTris,
                            sun, rim - side * .0684f, sun + radial * .18f, rim + side * .0684f, new Color(1f, .62f, .03f));
                    }
                }

                if (_marks.TryGetValue(cell, out Color mark))
                {
                    // Concentric inlaid diamonds remain readable without relying on hue alone.
                    for (int ring = 0; ring < 3; ring++)
                    {
                        float r = 0.37f - ring * 0.095f;
                        var origin = center + Vector3.up * (0.005f + ring * 0.003f);
                        AddQuad(floorVerts, floorColors, floorUvs, floorTris,
                            origin + Vector3.left * r, origin + Vector3.forward * r,
                            origin + Vector3.right * r, origin + Vector3.back * r, ring == 1 ? palette.WallShadow : mark);
                    }
                }

                // Deduplicate interior edges: emit North & East for all cells, plus South (y==0) & West (x==0) borders
                if (!bridgeEdge && !grid.IsConnected(cell, Direction.North) && !GateEdge(cell, 0, 1))
                {
                    AddVolumetricWallBox(
                        wallVerts, wallColors, wallUvs, wallTris,
                        new Vector3(center.x, _wallHeight * 0.5f, center.z + half),
                        new Vector3(_cellSize + _wallThickness, _wallHeight, _wallThickness),
                        palette.WallColor, palette.WallShadow);
                }

                // The river reads as a continuous strip. Only the central deck is traversable.
                if ((!water || cell.X == grid.Width - 1) && !grid.IsConnected(cell, Direction.East) && !GateEdge(cell, 1, 0))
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

            IslandArchitecture.Bake(_currentBiome.BiomeType, palette, midpoint, boardSize, _cellSize,
                wallVerts, wallColors, wallUvs, wallTris);

            // A brass arch marks the exit even when start and finish colors appear similar.
            var exit = new Vector3(endCell.X * _cellSize, 0f, endCell.Y * _cellSize);
            var brass = new Color(0.94f, 0.67f, 0.25f);
            // A broken violet halo frames the Void exit. Bake it once into the board mesh.
            if (_currentBiome.BiomeType == BiomeType.Void)
            {
                Vector3 halo = exit + Vector3.up * .022f;
                for (int i = 0; i < 32; i++)
                {
                    float a = i * Mathf.PI / 16f;
                    float b = a + Mathf.PI * .052f;
                    var left = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var right = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                    AddQuad(floorVerts, floorColors, floorUvs, floorTris,
                        halo + left * .375f, halo + left * .44f, halo + right * .44f, halo + right * .375f,
                        i % 4 == 0 ? brass : new Color(.77f, .62f, 1f));
                }
            }
            const float radius = 0.32f;
            const float sill = 0.54f;
            for (int side = -1; side <= 1; side += 2)
                AddVolumetricWallBox(wallVerts, wallColors, wallUvs, wallTris,
                    exit + new Vector3(side * radius, sill * 0.5f, 0f),
                    new Vector3(0.09f, sill, 0.13f), brass, palette.WallShadow);
            for (int i = 0; i < 16; i++)
            {
                float start = i * Mathf.PI / 16;
                float end = (i + 1) * Mathf.PI / 16;
                Vector3 u = new Vector3(Mathf.Cos(start), Mathf.Sin(start), 0f);
                Vector3 v = new Vector3(Mathf.Cos(end), Mathf.Sin(end), 0f);
                Vector3 center = exit + Vector3.up * sill;
                Vector3 front = center + Vector3.back * 0.065f;
                Vector3 back = center + Vector3.forward * 0.065f;
                const float inner = radius - 0.045f;
                const float outer = radius + 0.045f;
                AddQuad(wallVerts, wallColors, wallUvs, wallTris,
                    front + u * inner, front + v * inner, front + v * outer, front + u * outer, brass);
                AddQuad(wallVerts, wallColors, wallUvs, wallTris,
                    front + u * outer, front + v * outer, back + v * outer, back + u * outer, brass);
                AddQuad(wallVerts, wallColors, wallUvs, wallTris,
                    back + u * inner, back + v * inner, front + v * inner, front + u * inner, brass);
                AddQuad(wallVerts, wallColors, wallUvs, wallTris,
                    back + u * outer, back + v * outer, back + v * inner, back + u * inner, brass);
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

        }

        internal static void AddVolumetricWallBox(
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

        internal static void AddQuad(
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

        public void PlaceCrystals(IEnumerable<ICollectible> items, MazeFeatures features = null)
        {
            if (_crystalMesh == null)
            {
                _crystalMesh = new Mesh { name = "Harmonic crystal" };
                _crystalMesh.vertices = new[] { Vector3.up * 0.25f, Vector3.down * 0.25f,
                    Vector3.left * 0.14f, Vector3.forward * 0.14f, Vector3.right * 0.14f, Vector3.back * 0.14f };
                _crystalMesh.triangles = new[] { 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 2, 1, 3, 2, 1, 4, 3, 1, 5, 4, 1, 2, 5 };
                _crystalMesh.colors = new[] { Color.white, new Color(0.76f,0.39f,0.09f), Color.yellow,
                    new Color(1f,0.78f,0.27f), Color.white, new Color(1f,0.7f,0.16f) };
                _crystalMesh.RecalculateNormals();
            }
            foreach (var item in items)
            {
                var crystal = new GameObject("Harmonic crystal");
                crystal.transform.SetParent(transform, false);
                // Offset toward screen right and above the floor symbol in the isometric view.
                // Pickup and removal still use the unmodified cell stored in the registry.
                bool marked = features?.HasFloorMarker(item.Cell) == true;
                var offset = marked ? new Vector3(.28f, .62f, -.18f) : Vector3.up * .32f;
                crystal.transform.position = GetWorldPosition(item.Cell) + offset * _cellSize;
                if (marked) crystal.transform.localScale = Vector3.one * .8f;
                crystal.AddComponent<MeshFilter>().sharedMesh = _crystalMesh;
                crystal.AddComponent<MeshRenderer>().sharedMaterial = _sharedDefaultMaterial;
                _crystals.Add(item.Cell, crystal);
            }
        }

        public void RemoveCrystal(MazeCell cell)
        {
            if (!_crystals.TryGetValue(cell, out GameObject crystal) || !crystal.activeSelf) return;
            crystal.SetActive(false);
            _collected++;
        }

        internal void LightIsland(bool still, bool complete = false)
        {
            var beacon = Vector3.zero;
            float strength = 0;
            if (complete && _currentGrid != null)
            {
                beacon = GetWorldPosition(_currentGrid.EndCell.GetOrElse(default));
                strength = 1;
            }
            else if (_duet != null && _duet.Progress > 0)
            {
                beacon = GetWorldPosition(_duet.BridgePivot);
                strength = still ? (_duet.Phase == GardenDuet.Stage.Open ? .6f : 0) : .25f + .35f * _duet.Progress;
            }
            else if (_gate != null && _gate.OpenProgress > 0)
            {
                beacon = (GetWorldPosition(_gateA) + GetWorldPosition(_gateB)) * .5f;
                strength = still ? (_gate.OpenProgress >= 1 ? .45f : 0) : .45f * _gate.OpenProgress;
            }
            Decor.Respond(_crystals.Count == 0 ? 0 : _collected / (float)_crystals.Count,
                new Vector4(beacon.x, beacon.z, strength, 1 / (_cellSize * _cellSize)), _highContrast, complete, still);
        }

        internal void RestoreCheckpoint(LevelController level, bool reducedMotion)
        {
            _collected = level.Collectibles.CollectedCount;
            foreach (var item in level.Collectibles.GetAll())
                if (_crystals.TryGetValue(item.Cell, out var crystal)) crystal.SetActive(!item.IsCollected);
            if (_gate != null) ShowGate();
            TickBridge(reducedMotion);
            _decor?.ResetTrail();
            HideGhost();
        }

        internal static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private void OnDestroy() => Dispose();

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Clear();
            _decor?.Dispose();
            _bridge?.Dispose();
            Release(_ghostMesh);
            Release(_ghost);
            Release(_doorMaterial);
            Release(_crystalMesh);
            Release(_sharedDefaultMaterial);
        }
    }
}
