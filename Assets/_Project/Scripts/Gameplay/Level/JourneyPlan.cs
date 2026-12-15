using System;
using Beatitude.Core.Difficulty;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Seed;
using Beatitude.Systems.Save;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Only campaign runs update adaptive difficulty and journey progress.</summary>
    public sealed class JourneyPlan
    {
        private static readonly int[] Sizes = { 5, 5, 6, 7, 8 };
        private static readonly int[] Seeds = { 1001, 8920, 24758, 32677, 56434 };
        private readonly ISaveService _save;
        private readonly DailySeedProvider _daily = new DailySeedProvider();
        private DateTime _date;
        private float _hintUntil;

        public JourneyPlan(ISaveService save)
        {
            _save = save;
            Race = new MazeRace(save);
        }

        public Mastery Mastery => _save.CurrentData.Mastery;
        public bool ReducedMotion => _save.CurrentData.Settings.ReducedMotion;
        public bool UseLantern => !ReducedMotion && !_save.CurrentData.Settings.ShowFullVoid;
        public int Awards { get; set; }
        public bool HintViaCrystals => _save.CurrentData.Settings.HintViaCrystals;
        public bool HintActive => Race.Elapsed < _hintUntil;

        public void RequestHint()
        {
            // The player may cross the arch before the renderer's next tick.
            Race.Assisted = true;
            _hintUntil = Race.Elapsed + 5f;
        }

        public MazeRace Race { get; }
        public MazeChallenge Challenge { get; private set; }
        public bool Campaign => !Daily && Challenge == null;
        public bool Daily { get; private set; }
        public int Retries { get; private set; }
        public void Restart() => Retries++;
        public int Streak => _save.CurrentData.DailyChallenge.CurrentStreak;
        public bool CompletedToday => _save.CurrentData.DailyChallenge.LastCompletedSeed == _daily.GetTodaySeed();
        public string StartError { get; set; }

        public void Select(bool daily, DateTime utc)
        {
            Race.Rival = null;
            Challenge = null;
            Daily = daily;
            Retries = 0;
            _date = utc.Date;
            StartError = null;
        }

        public void SelectChallenge(MazeChallenge maze, MazeBest rival = null)
        {
            Select(false, default);
            Race.Rival = rival;
            Challenge = maze ?? throw new ArgumentNullException(nameof(maze));
        }

        public LevelData Create(int index, DifficultySettings settings)
        {
            _hintUntil = 0f;
            Awards = 0;
            if (Challenge != null) return LevelData.FromChallenge(Challenge);
            if (Daily)
                return new LevelData { IsDaily = true, Width = 7, Height = 7, Seed = _daily.GetDailySeed(_date),
                    Biome = BiomeType.Garden, CollectibleCount = 3, RouteTiming = true };

            index = Math.Max(0, index);
            bool guided = index < Sizes.Length;
            int chapterLimit = Math.Min(8 + index / 5, 12);
            int size = guided ? Sizes[index] : Math.Min(chapterLimit, settings.MazeWidth);
            return new LevelData
            {
                LevelIndex = index, Width = size, Height = size,
                Seed = guided ? Seeds[index] : unchecked(1001 + index * 7919),
                Biome = (BiomeType)((index / 5) % 5),
                CollectibleCount = guided ? (index < 3 ? 2 : 3) : settings.CollectibleCount,
                RouteTiming = true
            };
        }

        public void Complete(int seed, float difficulty)
        {
            Retries = 0;
            if (Challenge != null) return;
            if (Campaign)
            {
                _save.CurrentData.Progression.Difficulty = difficulty;
                return;
            }
            var record = _save.CurrentData.DailyChallenge;
            if (record.LastCompletedSeed == seed) return;
            record.CurrentStreak = record.LastCompletedSeed == _daily.GetDailySeed(_date.AddDays(-1))
                ? record.CurrentStreak + 1 : 1;
            record.LastCompletedSeed = seed;
            record.BestStreak = Math.Max(record.BestStreak, record.CurrentStreak);
        }
    }
}
