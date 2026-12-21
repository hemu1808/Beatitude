using System;
using System.Collections.Generic;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>Estimate splits from recorded positions. Never interpolate a visit across a portal.</summary>
    public sealed class ReplayCoach
    {
        public readonly struct Section
        {
            public readonly MazeCell From, To;
            public readonly float Start, End, OtherStart, OtherEnd;
            public float Seconds => End - Start;
            public float Difference => Seconds - (OtherEnd - OtherStart);

            internal Section(MazeCell from, MazeCell to, float start, float end, float otherStart, float otherEnd)
            {
                From = from;
                To = to;
                Start = start;
                End = end;
                OtherStart = otherStart;
                OtherEnd = otherEnd;
            }
        }

        // Two arrival times can each move by a sample. Do not recommend a time loss inside that band.
        public const float Tolerance = 2f / GhostTrack.Rate;
        private readonly Section[] _sections;
        public int Count => _sections.Length;
        public Section this[int index] => _sections[index];
        public int Focus { get; }
        public bool Comparing { get; }

        public ReplayCoach(IReadOnlyList<MazeCell> route, GhostTrack main, GhostTrack other = null)
        {
            _sections = Array.Empty<Section>();
            Comparing = other != null;
            if (route == null || route.Count < 3 || main == null || !(main.Duration > 0)) return;
            var anchors = new List<(MazeCell cell, float time, float other)>(route.Count)
                { (route[0], 0f, 0f) };
            for (int i = 1; i < route.Count - 1; i++)
            {
                var last = anchors[anchors.Count - 1];
                float t = main.FirstVisit(route[i]);
                if (!(t > last.time && t < main.Duration)) continue;
                float comparison = other?.FirstVisit(route[i]) ?? 0f;
                if (Comparing && !(comparison > last.other && comparison < other.Duration)) continue;
                anchors.Add((route[i], t, comparison));
            }

            // Use exact recorded finish times, including partial final samples. Without a shared
            // interior marker the total time already shown in review is the only honest comparison.
            if (anchors.Count < 2) return;
            anchors.Add((route[route.Count - 1], main.Duration, other?.Duration ?? 0f));
            int count = Math.Min(4, Math.Max(2, (anchors.Count - 1) / 3));
            _sections = new Section[count];
            int longest = 0, loss = 0;
            for (int i = 0; i < count; i++)
            {
                var a = anchors[i * (anchors.Count - 1) / count];
                var b = anchors[(i + 1) * (anchors.Count - 1) / count];
                var section = new Section(a.cell, b.cell, a.time, b.time, a.other, b.other);
                _sections[i] = section;
                if (section.Seconds > _sections[longest].Seconds) longest = i;
                if (section.Difference > _sections[loss].Difference) loss = i;
            }
            Focus = Comparing && _sections[loss].Difference > Tolerance ? loss : longest;
        }
    }
}
