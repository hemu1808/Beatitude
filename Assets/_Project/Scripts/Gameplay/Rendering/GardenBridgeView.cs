using System.Collections.Generic;
using Beatitude.Gameplay.Level;
using UnityEngine;

namespace Beatitude.Gameplay.Rendering
{
    /// <summary>Reusable deck and bank stops. The simulation owns both passage edges.</summary>
    internal sealed class GardenBridgeView
    {
        private readonly Transform _deck, _stops, _lilies;
        private readonly Mesh _lilyMesh;
        private int _lastBloom = -1;
        private readonly Mesh _deckMesh, _stopMesh;
        private float _lastProgress = -1f;
        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<Color> _colors = new();
        private readonly List<int> _indices = new();
        private static readonly Color Brass = new(.98f, .68f, .21f);
        private static readonly Color Deep = new(.08f, .28f, .28f);

        public GardenBridgeView(Transform parent, Material material)
        {
            // A dark keel, alternating timber slats, brass rails and a two-note inlay.
            Box(0, -.017f, 0, .76f, .068f, .98f, Deep);
            for (int i = -3; i <= 3; i++)
                Box(0, .025f, i * .14f, .68f, .026f, .126f,
                    i % 2 == 0 ? new Color(1f, .89f, .64f) : new Color(.88f, .69f, .45f));
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Box(sign * .356f, .052f, 0, .05f, .09f, .98f, Brass);
                Box(0, .044f, sign * .14f, .16f, .016f, .063f, Deep);
            }
            _deck = Build("Duet turntable", parent, material, out _deckMesh);
            for (int sign = -1; sign <= 1; sign += 2)
                Box(0, .134f, sign * .5f, 1, .268f, .14f, Brass);
            _stops = Build("Duet bank stops", parent, material, out _stopMesh);
            _lilies = Build("Garden water lilies", parent, material, out _lilyMesh);
        }

        private void Box(float x, float y, float z, float width, float height, float depth, Color top) =>
            MeshMazeRenderer3D.AddVolumetricWallBox(_vertices, _colors, _uv, _indices,
                new Vector3(x, y, z), new Vector3(width, height, depth), top, Deep);

        private Transform Build(string name, Transform parent, Material material, out Mesh mesh)
        {
            mesh = new Mesh { name = name };
            UpdateMesh(mesh);
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private void UpdateMesh(Mesh mesh)
        {
            if (_vertices.Count == 0) return;
            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uv);
            mesh.SetTriangles(_indices, 0);
            mesh.RecalculateNormals();
            _vertices.Clear();
            _colors.Clear();
            _uv.Clear();
            _indices.Clear();
        }

        // One reusable mesh. Only a pickup, a bridge lock or a rewind changes the flowers.
        private void Bloom(GardenDuet puzzle, bool open)
        {
            int mask = puzzle.CollectedMask;
            int key = mask * 2 + (open ? 1 : 0);
            if (key == _lastBloom) return;
            _lastBloom = key;
            for (int i = 0; i < puzzle.NoteCount; i++)
            {
                var pos = puzzle.Lily(i);
                var center = new Vector3(pos.x, .014f, pos.y);
                bool flower = (mask & (1 << i)) != 0;
                float span = puzzle.NoteCount >= 5 ? .16f : .23f;
                for (int k = 0; k < 11; k++)
                {
                    float angle = (k + i * 3) * Mathf.PI / 6f;
                    var left = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    var right = new Vector3(Mathf.Sin(angle + Mathf.PI / 6f), 0, Mathf.Cos(angle + Mathf.PI / 6f));
                    Triangle(center, center + left * span, center + right * span,
                        Color.Lerp(new Color(.25f, .55f, .28f), new Color(.57f, .76f, .32f), k / 10f));
                }
                center.y += .014f;
                for (int k = 0; k < 8; k++)
                {
                    float angle = k * Mathf.PI / 4f;
                    var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    var side = new Vector3(radial.z, 0, -radial.x);
                    float length = flower ? span * .79f : .046f;
                    var tip = center + radial * length + Vector3.up * (flower ? .055f : .11f);
                    var ridge = (center + tip) / 2 + Vector3.up * .018f;
                    var lip = side * (length * .24f);
                    Triangle(center, ridge - lip, tip, flower ? new Color(1f, .64f, .6f) : new Color(.87f, .55f, .49f));
                    Triangle(center, tip, ridge + lip, new Color(1f, .91f, .78f));
                }
                if (flower) Box(pos.x, .064f, pos.y, .07f, .042f, .07f, open ? Color.white : Brass);
            }
            UpdateMesh(_lilyMesh);
        }

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int index = _vertices.Count;
            _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
            for (int i = 0; i < 3; i++)
            {
                _indices.Add(index + i);
                _uv.Add(Vector2.zero);
                _colors.Add(color);
            }
        }

        public void Show(float cellSize, Beatitude.Core.MazeGeneration.MazeCell pivot)
        {
            _lastProgress = -1f;
            _lastBloom = -1;
            _lilies.localScale = Vector3.one * cellSize;
            _lilies.gameObject.SetActive(true);
            _deck.gameObject.SetActive(true);
            _stops.gameObject.SetActive(true);
            _deck.localPosition = new Vector3(pivot.X, 0, pivot.Y) * cellSize;
            _deck.localScale = _stops.localScale = Vector3.one * cellSize;
        }

        public void Pose(GardenDuet puzzle, bool reducedMotion)
        {
            bool open = puzzle.Phase == GardenDuet.Stage.Open;
            Bloom(puzzle, open);
            float progress = reducedMotion && !open ? 0f : puzzle.Progress;
            if (_lastProgress == progress) return;
            _lastProgress = progress;
            _deck.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(90f, 0f, progress), 0);
            _stops.localPosition = _deck.localPosition +
                Vector3.down * (.28f * _deck.localScale.y * Mathf.InverseLerp(.8f, 1f, progress));
            if (_stops.gameObject.activeSelf == open) _stops.gameObject.SetActive(!open);
        }

        public void Hide()
        {
            _lilies.gameObject.SetActive(false);
            _deck.gameObject.SetActive(false);
            _stops.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            MeshMazeRenderer3D.Release(_lilyMesh);
            MeshMazeRenderer3D.Release(_lilies.gameObject);
            MeshMazeRenderer3D.Release(_deckMesh);
            MeshMazeRenderer3D.Release(_stopMesh);
            MeshMazeRenderer3D.Release(_deck.gameObject);
            MeshMazeRenderer3D.Release(_stops.gameObject);
        }
    }
}
