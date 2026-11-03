using System;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Beatitude.Gameplay.Rendering
{
    /// <summary>
    /// Contract between pure C# maze logic and visual representation.
    /// <see cref="MazeGrid"/> is the single source of truth; renderers consume grid data
    /// and produce 2D or 3D visual output without ever owning game state.
    /// </summary>
    public interface IMazeRenderer : IDisposable
    {
        /// <summary>Gets the rendering mode implemented by this renderer.</summary>
        RenderMode Mode { get; }

        /// <summary>Gets the world-space size of a single grid cell in Unity units.</summary>
        float CellSize { get; }

        /// <summary>
        /// Builds the complete visual representation of <paramref name="grid"/> using <paramref name="biome"/>.
        /// </summary>
        UniTask RenderAsync(MazeGrid grid, BiomeDefinition biome);

        /// <summary>
        /// Updates the visual state of a single cell (e.g., fog-of-war reveal or hint highlight).
        /// </summary>
        void UpdateCell(MazeCell cell, CellVisualState state);

        /// <summary>
        /// Gets the last set <see cref="CellVisualState"/> for <paramref name="cell"/>.
        /// </summary>
        CellVisualState GetCellState(MazeCell cell);

        /// <summary>
        /// Converts a grid cell into its center world-space position.
        /// </summary>
        Vector3 GetWorldPosition(MazeCell cell);

        /// <summary>
        /// Resolves a world-space position to a grid cell if within bounds, or <see cref="Option{MazeCell}.None"/>.
        /// </summary>
        Option<MazeCell> GetCellAtWorldPosition(Vector3 worldPos);

        /// <summary>
        /// Clears all generated visual geometry and resets internal state.
        /// </summary>
        void Clear();
    }
}
