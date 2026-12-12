using System;

namespace Beatitude.Core.MazeGeneration
{
    public static class WeeklyMaze
    {
        private static readonly DateTime Epoch = new DateTime(1970, 1, 5, 0, 0, 0, DateTimeKind.Utc);

        public static MazeChallenge For(DateTime utc)
        {
            int week = (int)((utc.Date - Epoch).TotalDays / 7);
            return new MazeChallenge(unchecked(week * 1664525 + 1013904223), week % 5, 8 + week % 3, 4);
        }
    }
}
