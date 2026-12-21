using System.Collections.Generic;
using Beatitude.Gameplay.Level;
using UnityEngine;

namespace Beatitude.Gameplay.Rendering
{
    /// <summary>Reusable deck and bank stops. The simulation owns both passage edges.</summary>
    internal sealed class GardenBridgeView
    {
        private readonly Transform _deck, _stops;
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
        }

        private void Box(float x, float y, float z, float width, float height, float depth, Color top) =>
            MeshMazeRenderer3D.AddVolumetricWallBox(_vertices, _colors, _uv, _indices,
                new Vector3(x, y, z), new Vector3(width, height, depth), top, Deep);

        private Transform Build(string name, Transform parent, Material material, out Mesh mesh)
        {
            mesh = new Mesh { name = name };
            mesh.SetVertices(_vertices);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uv);
            mesh.SetTriangles(_indices, 0);
            mesh.RecalculateNormals();
            _vertices.Clear();
            _colors.Clear();
            _uv.Clear();
            _indices.Clear();
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        public void Show(float cellSize)
        {
            _lastProgress = -1f;
            _deck.gameObject.SetActive(true);
            _stops.gameObject.SetActive(true);
            var pivot = GardenDuet.Pivot;
            _deck.localPosition = new Vector3(pivot.X, 0, pivot.Y) * cellSize;
            _deck.localScale = _stops.localScale = Vector3.one * cellSize;
        }

        public void Pose(GardenDuet puzzle, bool reducedMotion)
        {
            bool open = puzzle.Phase == GardenDuet.Stage.Open;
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
            _deck.gameObject.SetActive(false);
            _stops.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            MeshMazeRenderer3D.Release(_deckMesh);
            MeshMazeRenderer3D.Release(_stopMesh);
            MeshMazeRenderer3D.Release(_deck.gameObject);
            MeshMazeRenderer3D.Release(_stops.gameObject);
        }
    }
}
