using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Input;
using Beatitude.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests verifying PlayerController movement driven by an injected IMotionInputProvider.
    /// </summary>
    [TestFixture]
    public sealed class PlayerMovementTests
    {
        private sealed class FixedTiltInputProvider : IMotionInputProvider
        {
            private readonly Vector2 _tilt;
            public FixedTiltInputProvider(Vector2 tilt) => _tilt = tilt;
            public bool IsAvailable => true;
            public string DisplayName => "FixedTilt";
            public int Priority => 100;
            public bool IsEnabled { get; private set; } = true;
            public Vector2 GetTiltVector() => _tilt;
            public void Enable() => IsEnabled = true;
            public void Disable() => IsEnabled = false;
        }

        [Test]
        public void PlayerController_TiltedRight_AdvancesWorldPositionAndCellCoordinates()
        {
            var playerGo = new GameObject("TestPlayerOrb");
            try
            {
                var controller = playerGo.AddComponent<PlayerController>();
                controller.Construct(new FixedTiltInputProvider(new Vector2(1.0f, 0.0f)));

                for (int i = 0; i < 40; i++)
                {
                    controller.StepPhysics(0.02f);
                }

                Assert.Greater(controller.WorldPosition.x, 1.0f);
                Assert.Greater(controller.CurrentCell.X, 0);
                Assert.Greater(controller.MovesCount, 0);
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void PlayerController_BoundToClosedMazeGrid_ClampsPositionAgainstCorridorWalls()
        {
            var playerGo = new GameObject("TestPlayerOrbWallClamp");
            try
            {
                // 2x2 grid with NO connections carved -> player in (0,0) must be blocked by East wall
                var grid = new MazeGrid(2, 2);
                var controller = playerGo.AddComponent<PlayerController>();
                controller.Construct(new FixedTiltInputProvider(new Vector2(1.0f, 0.0f)));
                controller.BindMazeGrid(grid);

                for (int i = 0; i < 40; i++)
                {
                    controller.StepPhysics(0.02f);
                }

                Assert.LessOrEqual(controller.WorldPosition.x, 0.5f);
                Assert.AreEqual(new MazeCell(0, 0), controller.CurrentCell);
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
            }
        }
    }
}
