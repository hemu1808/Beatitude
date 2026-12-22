using System.Collections.Generic;
using Beatitude.Gameplay.Level;
using UnityEngine;

namespace Beatitude.Gameplay.Rendering
{
    // Perimeter relief is baked with the walls. Nothing here participates in the maze graph.
    internal static class IslandArchitecture
    {
        internal static void Bake(BiomeType biome, BiomeColorPalette palette, Vector3 center,
            Vector3 size, float cell, List<Vector3> vertices, List<Color> colors, List<Vector2> uv, List<int> indices)
        {
            var stone = palette.WallColor;
            var shade = palette.WallShadow;
            var rim = Color.Lerp(stone, Color.white, .48f);
            var copper = new Color(.87f, .51f, .31f);
            var jade = new Color(.25f, .62f, .48f);
            var moon = new Color(.69f, .55f, .95f);
            var ice = new Color(.55f, .87f, 1f);

            // Keep the inner edge outside the playable tiles even on smaller grids.
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var foot = new Vector3(center.x + x * (size.x * .5f + .15f * cell), 0,
                    center.z + z * (size.z * .5f + .15f * cell));
                void Tier(float y, float height, float bottom, float top, Color tint, float dx = 0, float dz = 0)
                {
                    var origin = foot + new Vector3(x * dx, y, z * dz) * cell;
                    var crown = origin + Vector3.up * (height * cell);
                    var a = new Vector3(-1, 0, -1);
                    var b = new Vector3(-1, 0, 1);
                    var c = new Vector3(1, 0, 1);
                    var d = new Vector3(1, 0, -1);
                    bottom *= cell;
                    top *= cell;
                    void Face(Vector3 u, Vector3 v, float shadow)
                    {
                        MeshMazeRenderer3D.AddQuad(vertices, colors, uv, indices,
                            origin + u * bottom, origin + v * bottom, crown + v * top, crown + u * top,
                            Color.Lerp(tint, shade, shadow));
                    }
                    Face(a, b, .38f);
                    Face(b, c, .21f);
                    Face(c, d, .38f);
                    Face(d, a, .21f);
                    MeshMazeRenderer3D.AddQuad(vertices, colors, uv, indices,
                        crown + a * top, crown + b * top, crown + c * top, crown + d * top, tint);
                }

                switch (biome)
                {
                    case BiomeType.Garden:
                        Tier(-.57f, .69f, .12f, .19f, stone);
                        Tier(.12f, .09f, .21f, .21f, rim);
                        Tier(.21f, .16f, .2f, .09f, jade);
                        // Two hanging tendrils of unequal length, outside the planter.
                        for (int i = 0; i < 5; ++i)
                        {
                            var leaf = i % 2 == 0 ? jade : Color.Lerp(jade, rim, .44f);
                            Tier(.09f - i * .145f, .16f, .025f, .087f, leaf, .21f, i % 2 * .06f);
                            if (i < 3) Tier(.09f - i * .145f, .16f, .025f, .087f, leaf, -.07f, .21f);
                        }
                        break;
                    case BiomeType.Crystal:
                        Tier(-.89f, .87f, .014f, .19f, shade);
                        Tier(-.02f, .34f, .19f, .13f, stone);
                        Tier(.32f, .24f, .13f, .009f, ice);
                        Tier(-.44f, .71f, .08f, .017f, rim, .21f, .06f);
                        Tier(-.37f, .55f, .085f, .012f, ice, -.05f, .21f);
                        break;
                    case BiomeType.Void:
                        Tier(-.91f, .99f, .057f, .18f, shade);
                        Tier(.08f, .037f, .18f, .18f, moon);
                        Tier(.115f, .13f, .18f, .12f, shade);
                        Tier(.33f, .13f, .009f, .105f, stone);
                        Tier(.46f, .13f, .105f, .009f, moon);
                        break;
                    case BiomeType.Cloud:
                        Tier(-.69f, .85f, .083f, .13f, rim);
                        for (int i = 0; i < 3; i++)
                            Tier(.16f + i * .123f, .123f, .218f - .05f * i, .075f - .029f * i, i == 1 ? stone : rim);
                        break;
                    default:
                        Tier(-.69f, .85f, .2f, .16f, stone);
                        Tier(.16f, .09f, .21f, .21f, rim);
                        Tier(.25f, .17f, .21f, .065f, copper);
                        break;
                }
            }

            var band = biome switch
            {
                BiomeType.Garden => jade, BiomeType.Void => moon,
                BiomeType.Crystal => ice, BiomeType.Cloud => rim, _ => copper
            };
            // A narrow continuous cornice and a repeating frieze below the parapet.
            for (int axis = 0; axis < 2; axis++)
            for (int side = -1; side <= 1; side += 2)
            {
                var along = axis == 0 ? Vector3.right : Vector3.forward;
                var outwards = axis == 0 ? Vector3.forward : Vector3.right;
                float length = axis == 0 ? size.x : size.z;
                float depth = axis == 0 ? size.z : size.x;
                var edge = center + outwards * (side * (depth * .5f + .15f));
                void Trim(float offset, float y, float width, float height, Color tint)
                {
                    MeshMazeRenderer3D.AddVolumetricWallBox(vertices, colors, uv, indices,
                        edge + along * offset + Vector3.up * y,
                        along * width + Vector3.up * height + outwards * .05f, tint, Color.Lerp(tint, shade, .25f));
                }
                Trim(0, .113f, length, .044f, band);
                int count = Mathf.RoundToInt(length / cell);
                for (int i = 0; i < count; i++)
                {
                    float offset = (i + .5f) * cell - length * .5f;
                    float drop = biome == BiomeType.Stone ? .17f : i % 2 == 0 ? .1f : .25f;
                    Trim(offset, .09f - drop * .5f, (biome == BiomeType.Stone ? .61f : .14f) * cell,
                        drop, biome == BiomeType.Void ? shade : rim);
                }
            }
        }
    }
}
