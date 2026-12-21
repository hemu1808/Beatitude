using Beatitude.Core.MazeGeneration;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    public sealed class ReplayCoachTests
    {
        private static MazeCell[] Route(int length)
        {
            var cells = new MazeCell[length];
            for (int i = 0; i < cells.Length; i++) cells[i] = new MazeCell(i, 0);
            return cells;
        }

        private static GhostTrack Track(params (float t, int x)[] positions)
        {
            var track = new GhostTrack();
            foreach (var p in positions) track.Record(p.t, p.x, 0f);
            var end = positions[positions.Length - 1];
            return GhostTrack.Decode(track.Finish(end.x, 0f), end.t, 8);
        }

        [Test]
        public void ComparesSectionDurationsRatherThanAccumulatedTime()
        {
            var run = Track((0,0), (1,1), (2,2), (3,3), (4,4), (6,4), (7,5), (8.04f,6));
            var best = Track((0,0), (1,1), (2,2), (3,3), (4,4), (5,5), (6,6));
            var coach = new ReplayCoach(Route(7), run, best);
            Assert.IsTrue(coach.Comparing);
            Assert.AreEqual(2, coach.Count);
            Assert.AreEqual(1, coach.Focus);
            Assert.AreEqual(0, coach[0].Difference, .0001f);
            Assert.AreEqual(2.04f, coach[1].Difference, .0001f);
            Assert.AreEqual(8.04f, coach[1].End);
            Assert.AreEqual(coach[0].End, coach[1].Start);
            Assert.AreEqual(new MazeCell(3,0), coach[1].From);
        }

        [Test]
        public void DoesNotInferArrivalsInsideAPortalJumpOrADifferentRoute()
        {
            var shortcut = Track((0,0), (1,1), (2,5), (3,6));
            var other = Track((0,0), (2,1), (3,2), (4,3), (5,4), (6,5), (7,6));
            var coach = new ReplayCoach(Route(7), shortcut, other);
            Assert.AreEqual(2, coach.Count);
            Assert.AreEqual(new MazeCell(1,0), coach[0].To);
            Assert.AreEqual(1, coach[0].OtherEnd, .001);
            var jump = Track((0,0), (1,6));
            Assert.AreEqual(0, new ReplayCoach(Route(7), jump, other).Count);
        }

        [Test]
        public void SoloReviewFocusesLongestSectionAndKeepsTotalTime()
        {
            var run = Track((0,0), (4,1), (5,2), (6,3), (7,4));
            var coach = new ReplayCoach(Route(5), run);
            Assert.IsFalse(coach.Comparing);
            Assert.AreEqual(0, coach.Focus);
            Assert.AreEqual(7, coach[0].Seconds + coach[1].Seconds, .0001f);
            Assert.AreEqual(0, new ReplayCoach(Route(5), null).Count);
            Assert.AreEqual(0, new ReplayCoach(Route(2), run).Count);
        }

        [Test]
        public void BacktrackingCannotCreateNegativeOrRepeatedSplits()
        {
            var run = Track((0,0), (1,2), (2,1), (3,3), (4,4), (5,5), (6,6));
            var coach = new ReplayCoach(Route(7), run, run);
            Assert.Greater(coach.Count, 1);
            for (int i = 0; i < coach.Count; i++)
            {
                Assert.Greater(coach[i].Seconds, 0);
                Assert.Zero(coach[i].Difference);
            }
        }
    }
}
