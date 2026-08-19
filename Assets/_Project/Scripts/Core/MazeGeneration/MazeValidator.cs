using System;
using System.Collections.Generic;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>
    /// Represents the result of validating a maze.
    /// </summary>
    public readonly struct ValidationResult
    {
        public bool IsValid { get; }
        public IReadOnlyList<string> Errors { get; }

        private ValidationResult(bool isValid, IReadOnlyList<string> errors)
        {
            IsValid = isValid;
            Errors = errors ?? new List<string>().AsReadOnly();
        }

        public static ValidationResult Valid() => new ValidationResult(true, new List<string>().AsReadOnly());

        public static ValidationResult Invalid(params string[] errors) => new ValidationResult(false, new List<string>(errors).AsReadOnly());
    }

    /// <summary>
    /// Validates maze structural integrity.
    /// </summary>
    public sealed class MazeValidator
    {
        private readonly MazeSolver _solver;

        public MazeValidator(MazeSolver solver)
        {
            _solver = solver ?? throw new ArgumentNullException(nameof(solver));
        }

        /// <summary>
        /// Performs all validation checks on the grid.
        /// </summary>
        public ValidationResult Validate(MazeGrid grid)
        {
            var errors = new List<string>();

            var startOpt = grid.StartCell;
            if (startOpt.IsNone)
            {
                errors.Add("Start cell is not set");
            }

            var endOpt = grid.EndCell;
            if (endOpt.IsNone)
            {
                errors.Add("End cell is not set");
            }

            if (startOpt.IsSome && endOpt.IsSome && startOpt.GetOrElse(default).Equals(endOpt.GetOrElse(default)))
            {
                errors.Add("Start and end cells are the same");
            }

            if (startOpt.IsSome)
            {
                var startCell = startOpt.GetOrElse(default);
                int reachableCount = 0;
                var visited = new HashSet<MazeCell>();
                var queue = new Queue<MazeCell>();

                queue.Enqueue(startCell);
                visited.Add(startCell);

                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    reachableCount++;

                    foreach (var neighbor in grid.GetConnectedNeighbors(current))
                    {
                        if (!visited.Contains(neighbor.neighbor))
                        {
                            visited.Add(neighbor.neighbor);
                            queue.Enqueue(neighbor.neighbor);
                        }
                    }
                }

                if (reachableCount < grid.CellCount)
                {
                    errors.Add($"Grid is not fully connected: {grid.CellCount - reachableCount} cells unreachable");
                }
            }

            var pathOpt = _solver.Solve(grid);
            if (pathOpt.IsNone && startOpt.IsSome && endOpt.IsSome)
            {
                errors.Add("No path exists from start to end");
            }

            if (errors.Count > 0)
            {
                return ValidationResult.Invalid(errors.ToArray());
            }

            return ValidationResult.Valid();
        }
    }
}
