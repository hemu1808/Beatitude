using System;
using System.Linq;
using Beatitude.Core.Difficulty;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Player;
using Beatitude.Infrastructure.Events;
using Beatitude.Infrastructure.Stubs;
using Beatitude.Systems.Progression;
using MessagePipe;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Scoring
{
    public sealed class PracticeCheckpointTests : IPlayerController, IPublisher<LevelCompletedEvent>
    {
        private StubSaveService _save;
        private LevelController _level;
        private PlayerPhysicsBody _body;
        private JourneyPlan _plan;
        private LevelCompletedEvent _finish;
        private int _rewinds;

        [SetUp]
        public void Create()
        {
            _save = new StubSaveService();
            _level = new LevelController(new ProgressionService(_save), levelCompletedPublisher: this);
            _body = new PlayerPhysicsBody();
            _plan = new JourneyPlan(_save);
            _level.BindPlayer(this);
            _rewinds = 0;
            _finish = default;
        }

        [TearDown]
        public void Close() => _level.Dispose();

        public Vector3 WorldPosition => new Vector3(_body.Position.x, 0, _body.Position.y);
        public MazeCell CurrentCell => new MazeCell(Mathf.RoundToInt(_body.Position.x), Mathf.RoundToInt(_body.Position.y));
        public float Speed => _body.Speed;
        public void TeleportTo(Vector3 p, MazeCell cell) => _body.ResetAt(new Vector2(p.x, p.z));
        public void ApplyExternalForce(Vector2 force) => _body.AddImpulse(force);
        public void SetSurfaceModifiers(float friction, float drag) => _body.SetSurfaceModifiers(friction, drag);
        public void Publish(LevelCompletedEvent evt) => _finish = evt;

        private void Begin(int sample = -1)
        {
            if (sample >= 0)
            {
                Assert.IsTrue(MazeChallenge.TryParse(MazeChallenge.Samples[sample], out var challenge));
                _plan.SelectChallenge(challenge);
            }
            var level = _plan.Create(0, DifficultySettings.CreateDefault());
            _plan.Race.Begin(level);
            var grid = _level.StartLevel(level);
            _level.ConfigureFeatures(cell => new Vector3(cell.X, 0, cell.Y));
            _body.BindMazeGrid(grid);
            var start = grid.StartCell.GetOrElse(default);
            _body.ResetAt(new Vector2(start.X, start.Y));
            _plan.BindPractice(_level, _body, () => _rewinds++);
        }

        private void Advance(int ticks)
        {
            for (int i = 0; i < ticks; i++) _level.Tick();
        }

        private void Enter(MazeCell cell)
        {
            _body.ResetAt(new Vector2(cell.X, cell.Y));
            _level.OnPlayerEnteredCell(cell);
        }

        [Test]
        public void ReplaySectionUsesLastPriorPhysicsSnapshotAndCannotRankAgain()
        {
            Begin();
            var practice = _plan.Practice;
            var pickup = _level.Collectibles.GetAll().First().Cell;
            Enter(pickup);
            Advance(25);
            practice.Remember();
            Advance(25);
            var exit = _level.CurrentGrid.EndCell.GetOrElse(default);
            Enter(exit);
            _plan.Race.FinishAtTick(50, 4, exit.X, exit.Y);
            Assert.IsFalse(practice.SelectSection(float.NaN));
            Assert.IsTrue(practice.SelectSection(.74f));
            Assert.IsTrue(practice.FromReview);
            Assert.IsTrue(practice.Retry());
            Assert.AreEqual(25, _level.ElapsedTicks);
            Assert.AreEqual(pickup, CurrentCell);
            Assert.AreEqual(1, _level.Collectibles.CollectedCount);
            Assert.IsTrue(_plan.Race.Assisted);
            Assert.IsNull(_plan.Race.Finished);
            Assert.AreEqual(1, _plan.Race.Recent.Count);
        }

        [Test]
        public void RetryRestoresInventoryTimeAndComboWithoutDoubleCountingOrStaleBoards()
        {
            Begin();
            var notes = _level.Collectibles.GetAll().ToArray();
            var practice = _plan.Practice;
            Assert.IsFalse(practice.Retry());
            Enter(notes[0].Cell);
            Advance(45);
            float left = _level.Combo.TimeRemainingSeconds;
            Assert.IsTrue(practice.Mark());
            for (int repeat = 0; repeat < 3; repeat++)
            {
                Enter(notes[1].Cell);
                Advance(280);
                Assert.IsTrue(practice.Retry());
                Assert.AreEqual(.9f, _plan.Race.Elapsed, .0001f);
                Assert.AreEqual(45, _level.ElapsedTicks);
                Assert.AreEqual(1, _level.Combo.StreakCount);
                Assert.AreEqual(left, _level.Combo.TimeRemainingSeconds);
                Assert.AreEqual(1, _level.Collectibles.CollectedCount);
                Assert.IsTrue(notes[0].IsCollected);
                Assert.IsFalse(notes[1].IsCollected);
                Assert.AreEqual(notes[0].Cell, _level.HintPath(true)[0]);
            }
            Assert.AreEqual(3, _rewinds);
            Begin(1);
            Assert.IsFalse(practice.Retry());
            Assert.IsFalse(practice.Mark());
            Assert.IsFalse(_plan.Practicing);
        }

        [Test]
        public void PracticingTheFinaleNeverUnlocksTheNextChapter()
        {
            var progress = _save.CurrentData.Progression;
            progress.CurrentLevel = 9;
            var data = _plan.Create(9, DifficultySettings.CreateDefault());
            _plan.Race.Begin(data);
            var grid = _level.StartLevel(data);
            _level.ConfigureFeatures(cell => new Vector3(cell.X, 0, cell.Y));
            _body.BindMazeGrid(grid);
            _body.ResetAt(new Vector2(3, 0));
            _plan.BindPractice(_level, _body);
            Assert.IsTrue(_plan.Practice.Mark());
            Assert.IsFalse(_plan.Campaign);
            _plan.RequestHint();
            for (int i = 0; i < _plan.Duet.Par && !_level.IsCompleted; i++)
            {
                Advance(GardenDuet.TurnTicks);
                Enter(_level.HintPath()[1]);
            }
            Assert.IsTrue(_level.IsCompleted && _finish.Practice);
            _plan.AwardClear(_finish);
            _plan.Complete(data.Seed, 1f);
            Assert.AreEqual(9, progress.CurrentLevel);
            Assert.AreEqual(CampaignPuzzle.Bells.Code, progress.AttemptBoard);
            Assert.IsFalse(progress.AttemptHint);
            Assert.IsFalse(progress.UnlockedBiomes.Contains(2));
            Assert.AreEqual(0, _plan.Mastery.Atlas.Count);
            Assert.IsTrue(_plan.Practice.Retry());
            Assert.AreEqual(GardenDuet.Stage.Switch, _plan.Duet.Phase);
        }

        [Test]
        public void ChangingSelectionImmediatelyInvalidatesOldCheckpointBeforeNextGridLoads()
        {
            Begin();
            var previous = _plan.Practice;
            Assert.IsTrue(previous.Mark());
            _plan.SelectDuet();
            Assert.IsFalse(previous.Retry());
            Assert.IsFalse(previous.Mark());
            Assert.IsFalse(_plan.Practicing);
            Assert.AreEqual(0, _rewinds);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PracticeClearCannotAdvanceOrCompeteAndCanBeReplayed(bool daily)
        {
            _plan.Select(daily, new DateTime(2026, 12, 20));
            Begin();
            Advance(10);
            _plan.Practice.Mark();
            _plan.RequestHint();
            Assert.IsFalse(_plan.Campaign);
            Assert.IsFalse(_save.CurrentData.Progression.AttemptHint);
            Enter(_level.CurrentGrid.EndCell.GetOrElse(default));
            Assert.IsTrue(_level.IsCompleted);
            Assert.IsTrue(_finish.Practice);
            _plan.Race.FinishAtTick(10, 1, 4, 4);
            _plan.Complete(12, 1f);
            Assert.IsNull(_plan.Race.Finished);
            Assert.IsEmpty(_plan.Race.Recent);
            Assert.IsEmpty(_save.CurrentData.Progression.LevelBestScores);
            Assert.AreEqual(0, _save.CurrentData.Progression.CurrentLevel);
            Assert.AreEqual(0, _plan.Streak);
            Assert.IsFalse(_plan.Practice.Mark());
            Assert.IsTrue(_plan.Practice.Retry());
            Assert.IsFalse(_level.IsCompleted);
            Assert.IsFalse(_plan.HintActive);
        }

        [Test]
        public void BellGardenRestoresBothMechanismsAndWaitsForTheExactOpeningTicks()
        {
            var board = GardenBoard.Bells();
            _plan.SelectGarden(board);
            Begin();
            var puzzle = _plan.Duet;
            var door = puzzle.Door.Value;
            var grid = _level.CurrentGrid;
            var practice = _plan.Practice;
            Assert.IsTrue(practice.Mark());
            void ApproachSwitch()
            {
                var path = new MazeSolver().SolveFrom(grid, CurrentCell, door.trigger).GetOrElse(null);
                for (int i = 1; i < path.Count; i++) Enter(path[i]);
            }

            ApproachSwitch();
            Advance(GardenDuet.GateTicks);
            Assert.IsTrue(grid.IsConnected(door.a, door.b));
            Assert.IsTrue(practice.Retry());
            Assert.AreEqual(GardenDuet.Stage.Switch, puzzle.Phase);
            Assert.IsFalse(grid.IsConnected(door.a, door.b));
            Assert.IsFalse(_level.Gate.IsActive);

            Assert.AreEqual(0, puzzle.CollectedMask);
            ApproachSwitch();
            Advance(8);
            Assert.IsTrue(practice.Mark());
            Advance(GardenDuet.GateTicks);
            Assert.IsTrue(practice.Retry());
            Assert.AreEqual(8f / GardenDuet.GateTicks, _level.Gate.OpenProgress);
            Advance(GardenDuet.GateTicks - 9);
            Assert.IsFalse(grid.IsConnected(door.a, door.b));
            _level.Tick();
            Assert.IsTrue(grid.IsConnected(door.a, door.b));

            for (int step = 0; step < puzzle.Par && puzzle.Phase != GardenDuet.Stage.Turning; step++)
                Enter(_level.HintPath()[1]);
            Assert.AreEqual(GardenDuet.Stage.Turning, puzzle.Phase);
            Advance(13);
            Assert.IsTrue(practice.Mark());
            Advance(GardenDuet.TurnTicks);
            Assert.IsTrue(grid.IsConnected(puzzle.BridgePivot, puzzle.BridgeLanding));
            Assert.AreEqual(3, puzzle.CollectedMask);
            Assert.IsTrue(practice.Retry());
            Assert.AreEqual(3, puzzle.CollectedMask);
            Assert.IsTrue(grid.IsConnected(door.a, door.b));
            Assert.IsFalse(grid.IsConnected(puzzle.BridgePivot, puzzle.BridgeLanding));
            Advance(GardenDuet.TurnTicks - 14);
            Assert.IsFalse(grid.IsConnected(puzzle.BridgePlate, puzzle.BridgePivot));
            _level.Tick();
            Assert.IsTrue(grid.IsConnected(puzzle.BridgePlate, puzzle.BridgePivot));
            Assert.IsTrue(grid.IsConnected(puzzle.BridgePivot, puzzle.BridgeLanding));
        }

        [Test]
        public void GateRestoresThePlateAndPassageEvenMidSlide()
        {
            Begin(1);
            var (plate, wall) = _level.Features.Gate.Value;
            _plan.Practice.Mark();
            Enter(plate);
            Advance(35);
            Assert.IsTrue(_level.CurrentGrid.IsConnected(plate, wall));
            _plan.Practice.Retry();
            Assert.IsFalse(_level.CurrentGrid.IsConnected(plate, wall));
            Assert.IsFalse(_level.Gate.IsActive);
            Enter(plate);
            Advance(7);
            float halfway = _level.Gate.OpenProgress;
            Assert.Greater(halfway, 0);
            _plan.Practice.Mark();
            Advance(35);
            _plan.Practice.Retry();
            Assert.AreEqual(halfway, _level.Gate.OpenProgress);
            Assert.IsTrue(_level.CurrentGrid.IsConnected(plate, wall));
        }

        [Test]
        public void SkyLoomRestoresTheWindAndBothSurfaceTypes()
        {
            _save.CurrentData.Progression.CurrentLevel = 24;
            var data = _plan.Create(24, DifficultySettings.CreateDefault());
            _plan.Race.Begin(data);
            var grid = _level.StartLevel(data);
            var features = _level.ConfigureFeatures(c => new Vector3(c.X, 0, c.Y));
            _body.BindMazeGrid(grid);
            _body.ResetAt(Vector2.zero);
            _plan.BindPractice(_level, _body);
            Assert.AreEqual(4, grid.GetConnectedNeighbors(_level.Wind.Pivot).Count);
            Assert.AreEqual(4, features.SandCells.Count);
            Assert.AreEqual(11, features.IceCells.Count);
            for (int i = 0; i < 16; i++) Enter(_level.HintPath()[1]);
            Assert.AreEqual(_level.Wind.Pivot, CurrentCell);
            Advance(85);
            Assert.IsTrue(_plan.Practice.Mark());
            Advance(112);
            var angle = _level.Wind.CurrentAngleDegrees;
            var velocity = _body.Velocity;
            Assert.Greater(velocity.magnitude, 0);
            Enter(new MazeCell(5, 4));
            Enter(new MazeCell(6, 4));
            Assert.IsTrue(_plan.Practice.Retry());
            Assert.AreEqual(_level.Wind.Pivot, CurrentCell);
            Advance(112);
            Assert.AreEqual(angle, _level.Wind.CurrentAngleDegrees);
            Assert.AreEqual(velocity, _body.Velocity);
        }

        [Test]
        public void EclipseWellRewindsTheJumpAndRestoresTheReturnDetour()
        {
            _save.CurrentData.Progression.CurrentLevel = 19;
            var data = _plan.Create(19, DifficultySettings.CreateDefault());
            _plan.Race.Begin(data);
            var grid = _level.StartLevel(data);
            var portal = _level.ConfigureFeatures(c => new Vector3(c.X, 0, c.Y)).Portal.Value;
            _body.BindMazeGrid(grid);
            _body.ResetAt(Vector2.zero);
            _plan.BindPractice(_level, _body);
            for (int x = 1; x < 8; x++) Enter(new MazeCell(x, 0));
            Assert.IsTrue(_plan.Practice.Mark());
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(_level.HasActivePortal);
                Enter(portal.entry);
                Assert.AreEqual(portal.landing, CurrentCell);
                Assert.IsFalse(_level.HasActivePortal);
                Assert.AreEqual(new MazeCell(0, 7), _level.HintPath()[1]);
                Assert.AreEqual(new MazeCell(2, 7), _level.HintPath(true)[1]);
                if (i == 0) Assert.IsTrue(_plan.Practice.Retry());
            }
            Assert.IsTrue(_plan.Practice.Mark());
            for (int x = 2; x <= 6; x++) Enter(new MazeCell(x, 7));
            Assert.AreEqual(1, _level.Collectibles.CollectedCount);
            Assert.IsTrue(_plan.Practice.Retry());
            Assert.IsFalse(_level.HasActivePortal);
            Assert.AreEqual(0, _level.Collectibles.CollectedCount);
            Assert.AreEqual(portal.landing, CurrentCell);
        }

        [Test]
        public void AConsumedPortalResetsEveryTimeIncludingItsCooldown()
        {
            Begin(3);
            var pair = _level.Features.Portal.Value;
            _plan.Practice.Mark();
            for (int repeat = 0; repeat < 3; repeat++)
            {
                Enter(pair.entry);
                Assert.AreEqual(pair.landing, CurrentCell);
                Assert.IsFalse(_level.HasActivePortal);
                _plan.Practice.Retry();
                Assert.IsTrue(_level.HasActivePortal);
            }
            Enter(pair.entry);
            _plan.Practice.Mark();
            _plan.Practice.Retry();
            Assert.IsFalse(_level.HasActivePortal);
        }

        [Test]
        public void WindAndBodyRepeatFromTheMiddleOfATurn()
        {
            Begin(4);
            Enter(_level.Wind.Pivot);
            Advance(85);
            _body.AddImpulse(new Vector2(.45f, -.2f));
            _plan.Practice.Mark();
            var position = _body.Position;
            var velocity = _body.Velocity;
            float angle = _level.Wind.CurrentAngleDegrees;
            Advance(130);
            var after = _body.Velocity;
            float end = _level.Wind.CurrentAngleDegrees;
            _plan.Practice.Retry();
            Assert.AreEqual(position, _body.Position);
            Assert.AreEqual(velocity, _body.Velocity);
            Assert.AreEqual(angle, _level.Wind.CurrentAngleDegrees);
            Advance(130);
            Assert.AreEqual(end, _level.Wind.CurrentAngleDegrees);
            Assert.AreEqual(after, _body.Velocity);
        }

        [Test]
        public void IceRestoresMotionAndSurfaceResponse()
        {
            Begin(2);
            Enter(_level.Features.Ice.Value);
            _body.AddImpulse(Vector2.right);
            _plan.Practice.Mark();
            var expected = _body.Step(Vector2.right, LevelController.StepSeconds);
            Enter(_level.CurrentGrid.StartCell.GetOrElse(default));
            _plan.Practice.Retry();
            Assert.AreEqual(expected, _body.Step(Vector2.right, LevelController.StepSeconds));
        }

        [Test]
        public void GardenDuetClosesBothEdgesOnRetryAndLocksAfterTheRemainingTicks()
        {
            _plan.SelectDuet();
            Begin();
            _plan.Practice.Mark();
            foreach (int x in new[] { 2, 1, 0, 1, 2, 3, 4, 3, 2 }) Enter(new MazeCell(x, 1));
            Advance(10);
            _plan.Practice.Mark();
            Advance(GardenDuet.TurnTicks);
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(GardenDuet.Stage.Open, _level.Duet.Phase);
                _plan.Practice.Retry();
                Assert.AreEqual(GardenDuet.Stage.Turning, _level.Duet.Phase);
                Assert.IsFalse(_level.CurrentGrid.IsConnected(GardenDuet.Plate, GardenDuet.Pivot));
                Assert.IsFalse(_level.CurrentGrid.IsConnected(GardenDuet.Pivot, GardenDuet.Landing));
                Advance(GardenDuet.TurnTicks - 11);
                Assert.AreEqual(GardenDuet.Stage.Turning, _level.Duet.Phase);
                Advance(1);
                Assert.AreEqual(GardenDuet.Stage.Open, _level.Duet.Phase);
            }
        }
    }
}
