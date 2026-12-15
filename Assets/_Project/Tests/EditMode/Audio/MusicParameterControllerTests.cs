using Beatitude.Audio;
using Beatitude.Infrastructure.Events;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Audio
{
    /// <summary>
    /// Unit tests for MusicParameterController reactive parameter interpolation and event handling.
    /// </summary>
    [TestFixture]
    public sealed class MusicParameterControllerTests
    {
        private FMODAudioService _audioService;
        private MusicParameterController _controller;

        [SetUp]
        public void SetUp()
        {
            _audioService = new FMODAudioService();
            _controller = new MusicParameterController(_audioService);
            _controller.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _audioService.Dispose();
        }

        [Test]
        public void OnWallCollision_IncreasesTargetTensionAndPlaysWallHit()
        {
            _controller.OnWallCollision(new WallCollisionEvent
            {
                CellX = 3,
                CellY = 4,
                ImpactForce = 5.0f
            });

            Assert.Greater(_controller.TargetTension, 0f);
            Assert.Contains(AudioEvents.World_WallHit, (System.Collections.ICollection)_audioService.PlayedEventsHistory);

            // Step smoothing forward
            _controller.Step(0.1f);
            Assert.Greater(_controller.CurrentTension, 0f);
            Assert.AreEqual(_controller.CurrentTension, _audioService.GetGlobalParameter(AudioEvents.Param_Tension), 0.001f);
        }

        [Test]
        public void OnCollectiblePickedUp_ReducesTensionAndPlaysOrbChime()
        {
            _controller.OnWallCollision(new WallCollisionEvent { ImpactForce = 5.0f });
            float spikedTension = _controller.TargetTension;

            _controller.OnCollectiblePickedUp(new CollectiblePickedUpEvent
            {
                CollectibleId = "orb_1",
                CellX = 2,
                CellY = 2
            });

            Assert.Less(_controller.TargetTension, spikedTension);
            Assert.Contains(AudioEvents.Collect_Orb, (System.Collections.ICollection)_audioService.PlayedEventsHistory);
        }

        [Test]
        public void OnPlayerPositionChanged_UpdatesSpeedAndProgressSmoothly()
        {
            _controller.OnMazeGenerated(new MazeGeneratedEvent { Width = 10, Height = 10 });
            _controller.OnPlayerPositionChanged(new PlayerPositionChangedEvent
            {
                CellX = 9,
                CellY = 9,
                Velocity = 4.0f
            });

            Assert.AreEqual(1.0f, _controller.TargetProgress, 0.001f);
            Assert.AreEqual(0.5f, _controller.TargetSpeed, 0.001f);

            // Step multiple frames to converge
            for (int i = 0; i < 40; i++)
            {
                _controller.Step(0.05f);
            }

            Assert.AreEqual(1.0f, _controller.CurrentProgress, 0.05f);
            Assert.AreEqual(0.5f, _controller.CurrentSpeed, 0.05f);
        }

        [Test]
        public void LastCrystal_PlaysOneAnswerAndResetsAtTheNextMaze()
        {
            _controller.OnMazeGenerated(new MazeGeneratedEvent { CollectiblesTotal = 2 });
            _controller.OnCollectiblePickedUp(new CollectiblePickedUpEvent());
            _controller.OnCollectiblePickedUp(new CollectiblePickedUpEvent());
            _controller.OnMazeGenerated(new MazeGeneratedEvent { CollectiblesTotal = 1 });
            _controller.OnCollectiblePickedUp(new CollectiblePickedUpEvent());
            CollectionAssert.AreEqual(new[] { AudioEvents.Level_Start, AudioEvents.Collect_Orb,
                AudioEvents.Collect_FullSet, AudioEvents.Level_Start, AudioEvents.Collect_FullSet },
                _audioService.PlayedEventsHistory);
        }

        [Test]
        public void OnLevelCompleted_ResetsTensionAndSetsProgressToOne()
        {
            _controller.OnWallCollision(new WallCollisionEvent { ImpactForce = 5.0f });
            _controller.OnLevelCompleted(new LevelCompletedEvent { LevelIndex = 1 });

            Assert.AreEqual(0f, _controller.TargetTension, 0.001f);
            Assert.AreEqual(1f, _controller.TargetProgress, 0.001f);
            Assert.Contains(AudioEvents.Level_Complete, (System.Collections.ICollection)_audioService.PlayedEventsHistory);
        }
    }
}
