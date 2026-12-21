using System;
using Beatitude.Gameplay.Level;
using Beatitude.Core.MazeGeneration;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    [TestFixture]
    public sealed class GardenBoardTests
    {
        // A revision that changes paths or pickups needs its own ID. Existing attempts keep the old layout.
        [TestCase(7, "G1-DUET", 16, 16, "BG1|5|2|22|2|-1|-1|-1|5,9|3131211110000003111211110")]
        [TestCase(8, "G1-REEDS", 21, 25, "BG1|6|3|35|3|4|1|7|12,29|111110310312111110000000311110111110")]
        [TestCase(9, "G1-BELLS", 31, 39, "BG1|7|3|46|4|14|4|5|9,20,42|3131232310300211110100000000311311211211121111110")]
        public void ChapterSlotsHaveStableIdentitiesAndIncreasingRouteLengths(
            int slot, string code, int direct, int full, string layout)
        {
            var puzzle = CampaignPuzzle.Saved(slot, code);
            Assert.IsNotNull(puzzle);
            Assert.IsNull(CampaignPuzzle.Saved(slot + 1, code));
            Assert.IsNull(CampaignPuzzle.Saved(slot, null));
            Assert.IsNull(CampaignPuzzle.At(slot + 25));
            var board = GardenBoard.FromPuzzle(puzzle);
            Assert.AreEqual(layout, board.Export());
            Assert.IsTrue(GardenBoard.TryRead(layout, out var loaded, out var error), error);
            var report = loaded.Analyze();
            Assert.AreEqual(direct, report.Direct.Count - 1);
            Assert.AreEqual(full, report.Collection.Count - 1);
            if (puzzle == CampaignPuzzle.Reeds)
            {
                Assert.AreEqual(loaded.Switch, loaded.Id(report.Direct[1]));
                CollectionAssert.DoesNotContain(report.Direct, loaded.Cell(29));
                CollectionAssert.Contains(report.Collection, loaded.Cell(29));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WorkshopRoundTripKeepsTopologyAndBothLegalRoutes(bool bells)
        {
            var source = bells ? GardenBoard.Bells() : GardenBoard.Duet();
            var original = source.Analyze();
            Assert.IsTrue(original.Valid, original.Error);
            string text = source.Export();
            Assert.IsTrue(GardenBoard.TryRead(text + "\n", out var restored, out var error), error);
            Assert.AreEqual(text, restored.Export());
            var result = restored.Analyze();
            Assert.AreEqual(source.Size * (source.Size - 1) + 1, result.Reachable);
            Assert.Greater(result.Difficulty.JunctionCount, 0);
            CollectionAssert.AreEqual(original.Direct, result.Direct);
            CollectionAssert.AreEqual(original.Collection, result.Collection);
            if (bells)
            {
                Assert.Greater(result.Collection.Count, result.Direct.Count);
                CollectionAssert.DoesNotContain(result.Direct, source.Cell(42));
                CollectionAssert.Contains(result.Collection, source.Cell(42));
            }
            else Assert.AreEqual(16, result.Direct.Count - 1);
        }

        [Test]
        public void EveryLilyClearsTheDeckAndOtherFlowersEvenOnSmallBoards()
        {
            for (int n = GardenBoard.MinSize; n <= GardenBoard.MaxSize; n++)
            for (int x = 0; x < n; x++)
            {
                var board = new GardenBoard(n) { BridgeColumn = x };
                for (int count = 1; count <= 5; count++)
                {
                    board.Notes.Add(count);
                    for (int i = 0; i < count; i++)
                    {
                        var lily = board.Lily(i);
                        Assert.AreNotEqual(x, lily.x);
                        Assert.That(lily.x, Is.InRange(0f, n - 1f));
                        for (int other = 0; other < i; other++) Assert.AreNotEqual(board.Lily(other), lily);
                    }
                }
            }
        }

        [Test]
        public void SwitchLockedBehindItsOwnWallCannotBeExported()
        {
            var board = GardenBoard.Bells();
            board.Switch = 6;
            var report = board.Analyze();
            Assert.IsFalse(report.Valid);
            Assert.AreEqual(0, report.Direct.Count);
            StringAssert.Contains("unreachable", report.Error);
            Assert.Throws<InvalidOperationException>(() => board.Export());
        }

        [Test]
        public void ReachingTheExitEndsTheSearchEvenWhenARewardLiesBeyondIt()
        {
            var board = GardenBoard.Duet();
            board.Notes.Add(21);
            board.SetPath(20, 21, false);
            board.SetPath(20, 15, true);
            var report = board.Analyze();
            Assert.IsFalse(report.Valid);
            Assert.Greater(report.Direct.Count, 0);
            Assert.AreEqual(0, report.Collection.Count);
            StringAssert.Contains("crystal", report.Error);
        }

        [Test]
        public void OverlappingMarkersAndPathsThroughWaterAreDiagnosed()
        {
            var board = GardenBoard.Duet();
            board.Notes.Add(board.Plate);
            StringAssert.Contains("Overlapping", board.Analyze().Error);
            board.Notes.Remove(board.Plate);
            board.Paths[board.Pivot] = 1;
            StringAssert.Contains("river", board.Analyze().Error);
            Assert.Throws<ArgumentException>(() => board.SetPath(4, 5, true));
            Assert.Throws<ArgumentException>(() => board.SetPath(board.Plate, board.Pivot, true));
        }

        [Test]
        public void BadFilesLeaveTheDesignerWithoutAPartiallyLoadedBoard()
        {
            string valid = GardenBoard.Bells().Export();
            foreach (var text in new[] { "", null, new string('1', 1024), "BG1|abc", valid + "0",
                valid.Replace("BG1", "BG2"), valid.Replace("BG1|7|", "BG1|2147483648|"),
                valid.Substring(0, valid.Length - 1) + "9" })
            {
                Assert.IsFalse(GardenBoard.TryRead(text, out var board, out var error));
                Assert.IsNull(board);
                Assert.IsNotEmpty(error);
            }
        }
    }
}
