using System;
using System.Threading.Tasks;
using Beatitude.Core.Difficulty;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Seed;
using Beatitude.Systems.Save;
using Beatitude.Gameplay.Player;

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
        public bool HighContrast => _save.CurrentData.Settings.HighContrast;
        public bool UseLantern => !ReducedMotion && !_save.CurrentData.Settings.ShowFullVoid;
        public int Awards { get; set; }
        public bool HintViaCrystals => _save.CurrentData.Settings.HintViaCrystals;
        public bool HintActive => Race.Elapsed < _hintUntil;

        public void RequestHint()
        {
            // The player may cross the arch before the renderer's next tick.
            Race.Assisted = true;
            if (Campaign && _save != null) _save.CurrentData.Progression.AttemptHint = true;
            _hintUntil = Race.Elapsed + 5f;
        }

        public PracticeSession Practice { get; private set; }
        public bool Practicing => Practice?.Active == true;
        public event Action<int> PracticeRestored;

        public void BindPractice(LevelController level, PlayerPhysicsBody body, Action syncPresentation = null)
        {
            EndAttempt();
            Practice = new PracticeSession(level, body, Race, () =>
            {
                _hintUntil = 0;
                syncPresentation?.Invoke();
                PracticeRestored?.Invoke(level.Collectibles.CollectedCount);
            });
        }

        internal void EndAttempt()
        {
            Practice?.End();
            Practice = null;
        }

        public MazeRace Race { get; }
        public MazeChallenge Challenge { get; private set; }
        public GardenDuet Duet { get; private set; }
        public bool Campaign => !Daily && Challenge == null && Duet == null && !Practicing;
        public bool Daily { get; private set; }
        public int Retries { get; private set; }
        public bool UsedAssistance => Race.Assisted || (Campaign && _save?.CurrentData.Progression.AttemptHint == true);

        public void Restart()
        {
            Retries++;
            if (Campaign && _save != null) _save.CurrentData.Progression.AttemptRetries = Retries;
        }
        public int Streak => _save.CurrentData.DailyChallenge.CurrentStreak;
        public bool CompletedToday => _save.CurrentData.DailyChallenge.LastCompletedSeed == _daily.GetTodaySeed();
        public string StartError { get; set; }

        public void Select(bool daily, DateTime utc)
        {
            EndAttempt();
            Race.Rival = null;
            Challenge = null;
            Duet = null;
            Daily = daily;
            Retries = 0;
            _date = utc.Date;
            StartError = null;
        }

        public void SelectDuet()
        {
            Select(false, default);
            Duet = new GardenDuet();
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
            if (Duet != null) return Duet.Level();
            if (Challenge != null) return LevelData.FromChallenge(Challenge);
            if (Daily)
                return new LevelData { IsDaily = true, Width = 7, Height = 7, Seed = _daily.GetDailySeed(_date),
                    Biome = BiomeType.Garden, CollectibleCount = 3, RouteTiming = true };

            index = Math.Max(0, index);
            var progress = _save?.CurrentData.Progression;
            bool current = progress != null && progress.CurrentLevel == index;
            var board = CampaignBoard(index, settings, current ? progress.AttemptBoard : null);
            if (current)
            {
                progress.AttemptBoard = board.Code;
                Retries = Math.Min(1000, Math.Max(0, progress.AttemptRetries));
            }
            return new LevelData
            {
                LevelIndex = index, Seed = board.Seed, Biome = (BiomeType)board.Biome,
                Width = board.Size, Height = board.Size, CollectibleCount = board.Crystals, RouteTiming = true
            };
        }

        // Prepare the next code at boot and before committing a campaign clear. The worker
        // receives only values and an immutable string, never the live save or a Unity object.
        public async Task PrepareCampaignAsync(DifficultySettings settings)
        {
            var progress = _save.CurrentData.Progression;
            int index = progress.CurrentLevel;
            if (index < Sizes.Length) return;
            string saved = progress.AttemptBoard;
#if UNITY_WEBGL && !UNITY_EDITOR
            var board = await Task.FromResult(CampaignBoard(index, settings, saved));
#else
            var board = await Task.Run(() => CampaignBoard(index, settings, saved));
#endif
            if (progress.CurrentLevel == index && progress.AttemptBoard == saved)
                progress.AttemptBoard = board.Code;
        }

        private static MazeChallenge CampaignBoard(int index, DifficultySettings settings, string code)
        {
            bool guided = index < Sizes.Length;
            int chapterLimit = Math.Min(8 + index / 5, 12);
            int size = guided ? Sizes[index] : Math.Max(5, Math.Min(chapterLimit, settings.MazeWidth));
            var level = new LevelData
            {
                LevelIndex = index, Width = size, Height = size,
                Seed = guided ? Seeds[index] : unchecked(1001 + index * 7919),
                Biome = (BiomeType)((index / 5) % 5),
                CollectibleCount = guided ? (index < 3 ? 2 : 3) : Math.Max(2, Math.Min(MazeChallenge.MaxCrystals, settings.CollectibleCount)),
                RouteTiming = true
            };

            if (!guided && MazeChallenge.TryParse(code, out var saved) &&
                saved.Biome == (int)level.Biome && saved.Size <= chapterLimit)
                return saved;
            if (!guided) level.Seed = CampaignSelector.SelectSeed(level, settings.TargetDifficultyScore);
            return new MazeChallenge(level.Seed, (int)level.Biome, level.Width, level.CollectibleCount);
        }

        public void Complete(int seed, float difficulty)
        {
            Retries = 0;
            if (Challenge != null || Duet != null || Practicing) return;
            if (Campaign)
            {
                var progress = _save.CurrentData.Progression;
                progress.Difficulty = difficulty;
                progress.AttemptBoard = null;
                progress.AttemptRetries = 0;
                progress.AttemptHint = false;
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
