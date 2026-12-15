using System;
using Beatitude.Core.MazeGeneration;
using UnityEngine;

namespace Beatitude.Gameplay.Rendering
{
    /// <summary>One texel per maze cell. The floor, walls and ornaments share the same light map.</summary>
    internal sealed class VoidLantern : IDisposable
    {
        private readonly LanternField _field;
        private readonly Material _stone;
        private readonly Texture2D _map;
        private readonly Color32[] _pixels;
        private readonly MazeCell _exit;
        private readonly Vector4 _shape;
        private bool _enabled;

        public VoidLantern(MazeGrid grid, Material stone, Transform board, float cellSize)
        {
            _stone = stone;
            _field = new LanternField(grid);
            _exit = grid.EndCell.GetOrElse(new MazeCell(-1, -1));
            _pixels = new Color32[grid.CellCount];
            _map = new Texture2D(grid.Width, grid.Height, TextureFormat.RGBA32, false, true)
            {
                name = "Obsidian passages", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            _shape = new Vector4(1f / grid.Width, 1f / grid.Height, 1f / cellSize, 0);
            _stone.SetMatrix("_LanternBoard", board.worldToLocalMatrix);
            _stone.SetTexture("_LanternMap", _map);
        }

        public void Focus(MazeCell cell, bool enabled)
        {
            if (_enabled != enabled)
            {
                _enabled = enabled;
                _stone.SetVector("_LanternShape", enabled ? _shape : Vector4.zero);
            }
            if (!enabled || !_field.MoveTo(cell)) return;

            int i = 0;
            for (int y = 0; y < _map.height; y++)
            for (int x = 0; x < _map.width; x++)
            {
                var p = new MazeCell(x, y);
                byte light = _field[p] switch
                {
                    LanternField.Light.Lit => (byte)255,
                    LanternField.Light.Remembered => (byte)108,
                    _ => (byte)0
                };
                // The arch remains a landmark without revealing a path to it.
                _pixels[i++] = new Color32(light, p == _exit ? (byte)255 : (byte)0, 0, 255);
            }
            _map.SetPixels32(_pixels);
            _map.Apply(false, false);
        }

        public void Dispose()
        {
            _stone.SetVector("_LanternShape", Vector4.zero);
            _stone.SetTexture("_LanternMap", null);
            if (Application.isPlaying) UnityEngine.Object.Destroy(_map);
            else UnityEngine.Object.DestroyImmediate(_map);
        }
    }
}
