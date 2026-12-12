using System;
using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Gameplay.Mechanisms
{
    /// <summary>
    /// Floor pressure plate located at a specific <see cref="MazeCell"/> that triggers
    /// linked <see cref="IMechanism"/> targets when the player orb rolls onto it.
    /// </summary>
    public sealed class PressurePlateMechanism : IMechanism
    {
        private readonly IReadOnlyList<IMechanism> _linkedMechanisms;
        private readonly bool _tickLinked;
        private bool _isActive;

        /// <inheritdoc />
        public string Id { get; }

        /// <inheritdoc />
        public bool IsActive => _isActive;

        /// <summary>Gets the grid cell where this pressure plate resides.</summary>
        public MazeCell TriggerCell { get; }

        public PressurePlateMechanism(
            string id,
            MazeCell triggerCell,
            IReadOnlyList<IMechanism> linkedMechanisms, bool tickLinked = true)
        {
            _tickLinked = tickLinked;
            Id = id ?? "PressurePlate";
            TriggerCell = triggerCell;
            _linkedMechanisms = linkedMechanisms ?? Array.Empty<IMechanism>();
        }

        /// <summary>
        /// Evaluates the player's current cell and activates linked mechanisms if stepped on.
        /// </summary>
        public bool EvaluatePlayerCell(MazeCell playerCell)
        {
            if (!_isActive && playerCell == TriggerCell)
            {
                Activate();
                return true;
            }

            return false;
        }

        /// <inheritdoc />
        public void Activate()
        {
            if (_isActive) return;
            _isActive = true;

            for (int i = 0; i < _linkedMechanisms.Count; i++)
            {
                _linkedMechanisms[i]?.Activate();
            }
        }

        /// <inheritdoc />
        public void Deactivate()
        {
            _isActive = false;
            for (int i = 0; i < _linkedMechanisms.Count; i++)
            {
                _linkedMechanisms[i]?.Deactivate();
            }
        }

        /// <inheritdoc />
        public void Tick(float deltaTime)
        {
            if (!_tickLinked) return;
            for (int i = 0; i < _linkedMechanisms.Count; i++)
            {
                _linkedMechanisms[i]?.Tick(deltaTime);
            }
        }
    }
}
