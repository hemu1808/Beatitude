using System.Threading.Tasks;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Rendering;
using Beatitude.Systems.Analytics;
using NUnit.Framework;
using UnityEngine;
using RenderMode = Beatitude.Gameplay.Rendering.RenderMode;

namespace Beatitude.Tests.EditMode.Rendering
{
    /// <summary>
    /// EditMode unit tests for TilemapMazeRenderer2D, MeshMazeRenderer3D, and RendererFactory mode hot-swapping.
    /// </summary>
    [TestFixture]
    public sealed class MazeRendererTests
    {
        private MazeGrid _grid;
        private BiomeDefinition _biome;

        [SetUp]
        public void SetUp()
        {
            _grid = new MazeGrid(4, 4);
            var algo = new RecursiveBacktrackerAlgorithm();
            algo.Generate(_grid, new SeededRandom(42));
            _biome = BiomeDefinition.CreatePreset(BiomeType.Stone);
        }

        [TearDown]
        public void TearDown()
        {
            if (_biome != null)
            {
                Object.DestroyImmediate(_biome);
            }
        }

        [Test]
        public async Task TilemapMazeRenderer2D_RendersCellsAndMapsWorldCoordinates()
        {
            var host = new GameObject("Test2DRenderer");
            try
            {
                var renderer = host.AddComponent<TilemapMazeRenderer2D>();
                renderer.CellSize = 2.0f;

                await renderer.RenderAsync(_grid, _biome);

                Assert.AreEqual(RenderMode.Mode2D, renderer.Mode);
                Assert.AreEqual(16, renderer.SpawnedCellObjectCount);

                var targetCell = new MazeCell(2, 3);
                Vector3 worldPos = renderer.GetWorldPosition(targetCell);
                Assert.AreEqual(new Vector3(4.0f, 6.0f, 0.0f), worldPos);

                var resolved = renderer.GetCellAtWorldPosition(new Vector3(4.1f, 5.9f, 0.0f));
                Assert.IsTrue(resolved.IsSome);
                Assert.AreEqual(targetCell, resolved.GetOrElse(default));

                var outOfBounds = renderer.GetCellAtWorldPosition(new Vector3(50f, 50f, 0f));
                Assert.IsTrue(outOfBounds.IsNone);

                renderer.UpdateCell(targetCell, CellVisualState.Revealed);
                Assert.AreEqual(CellVisualState.Revealed, renderer.GetCellState(targetCell));

                renderer.Dispose();
                Assert.AreEqual(0, renderer.SpawnedCellObjectCount);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public async Task VoidLightMap_FollowsThePearlAndIsClearedOnBiomeChange()
        {
            var host = new GameObject("Void test");
            var world = BiomeDefinition.CreatePreset(BiomeType.Void);
            try
            {
                var renderer = host.AddComponent<MeshMazeRenderer3D>();
                await renderer.RenderAsync(_grid, world);
                var stone = host.transform.Find("FloorBatch3D").GetComponent<MeshRenderer>().sharedMaterial;
                var start = new MazeCell(0, 0);
                var end = new MazeCell(3, 3);
                renderer.SetPearl(renderer.GetWorldPosition(start), start, true);
                var texture = (Texture2D)stone.GetTexture("_LanternMap");
                Assert.AreEqual(1, texture.GetPixel(0, 0).r);
                Assert.AreEqual(0, texture.GetPixel(3, 3).r);
                Assert.AreEqual(1, texture.GetPixel(3, 3).g);
                renderer.SetPearl(renderer.GetWorldPosition(end), end, true);
                Assert.AreSame(texture, stone.GetTexture("_LanternMap"));
                Assert.That(texture.GetPixel(0, 0).r, Is.InRange(.4f, .5f));
                Assert.AreEqual(1, texture.GetPixel(3, 3).r);
                renderer.SetPearl(renderer.GetWorldPosition(end), end, false);
                Assert.AreEqual(Vector4.zero, stone.GetVector("_LanternShape"));
                renderer.SetPearl(renderer.GetWorldPosition(end), end, true);
                Assert.Greater(stone.GetVector("_LanternShape").x, 0);
                await renderer.RenderAsync(_grid, _biome);
                Assert.AreEqual(Vector4.zero, stone.GetVector("_LanternShape"));
                Assert.IsTrue(texture == null);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(world);
            }
        }

        [TestCase(BiomeType.Stone)]
        [TestCase(BiomeType.Garden)]
        [TestCase(BiomeType.Crystal)]
        [TestCase(BiomeType.Void)]
        [TestCase(BiomeType.Cloud)]
        public async Task Architecture_ExtendsBeyondIslandWithinMeshBudget(BiomeType type)
        {
            var host = new GameObject("Perimeter");
            var biome = BiomeDefinition.CreatePreset(type);
            try
            {
                var renderer = host.AddComponent<MeshMazeRenderer3D>();
                await renderer.RenderAsync(_grid, biome);
                var mesh = renderer.GeneratedWallMesh;
                Assert.Less(mesh.bounds.min.y, -.65f);
                Assert.Less(mesh.bounds.min.x, -.7f);
                Assert.Less(mesh.vertexCount, 3000);
                Assert.AreEqual(1, mesh.subMeshCount);
                Assert.AreEqual(0, host.GetComponentsInChildren<Collider>().Length);
                renderer.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(biome);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public async Task MeshMazeRenderer3D_BuildsProceduralFloorAndWallMeshes()
        {
            var host = new GameObject("Test3DRenderer");
            try
            {
                var renderer = host.AddComponent<MeshMazeRenderer3D>();
                renderer.CellSize = 1.0f;

                await renderer.RenderAsync(_grid, _biome);

                Assert.AreEqual(RenderMode.Mode3D, renderer.Mode);
                Assert.IsNotNull(renderer.GeneratedFloorMesh);
                Assert.IsNotNull(renderer.GeneratedWallMesh);

                // 16 cells * 4 vertices per floor quad = 64 vertices
                Assert.AreEqual(64, renderer.GeneratedFloorMesh.vertexCount);
                Assert.Greater(renderer.GeneratedWallMesh.vertexCount, 0);

                // XZ plane mapping check
                var cell = new MazeCell(3, 1);
                Assert.AreEqual(new Vector3(3f, 0f, 1f), renderer.GetWorldPosition(cell));

                var resolved = renderer.GetCellAtWorldPosition(new Vector3(3.05f, 0f, 0.95f));
                Assert.IsTrue(resolved.IsSome);
                Assert.AreEqual(cell, resolved.GetOrElse(default));

                renderer.Dispose();
                Assert.IsNull(renderer.GeneratedFloorMesh);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public async Task RendererFactory_SwitchModeAsync_HotSwaps2DTo3DAndRecordsAnalytics()
        {
            using var analytics = new UnityAnalyticsService();
            using var factory = new RendererFactory(analytics);

            var renderer2D = await factory.CreateAsync(RenderMode.Mode2D);
            await renderer2D.RenderAsync(_grid, _biome);
            Assert.AreEqual(RenderMode.Mode2D, factory.ActiveRenderer.Mode);

            var renderer3D = await factory.SwitchModeAsync(renderer2D, RenderMode.Mode3D, _grid, _biome);
            Assert.AreEqual(RenderMode.Mode3D, renderer3D.Mode);
            Assert.AreEqual(RenderMode.Mode3D, factory.ActiveRenderer.Mode);

            Assert.AreEqual(1, analytics.RecordedEvents.Count);
            Assert.AreEqual(AnalyticsEvents.RendererModeChanged, analytics.RecordedEvents[0].EventName);
            Assert.AreEqual("Mode2D", analytics.RecordedEvents[0].Parameters["from_mode"]);
            Assert.AreEqual("Mode3D", analytics.RecordedEvents[0].Parameters["to_mode"]);
        }
    }
}
