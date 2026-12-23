using System;
using System.Threading.Tasks;
using Beatitude.Core.Difficulty;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Seed;
using Beatitude.Systems.Save;
using Beatitude.Infrastructure.Events;
using Beatitude.Gameplay.Player;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Only campaign runs update adaptive difficulty and journey progress.</summary>
    public sealed class JourneyPlan
    {
        private static readonly int[] Sizes = { 5, 5, 6, 7 };
        private static readonly int[] Seeds = { 1001, 8920, 24758, 32677 };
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
        public int Awards { get; private set; }
        public bool HintViaCrystals => _save.CurrentData.Settings.HintViaCrystals;
        public bool HintActive => Race.Elapsed < _hintUntil;

        public void RequestHint()
        {
            // The player may cross the arch before the renderer's next tick.
            Race.Assisted = true;
            if (Campaign && _save != null && !_save.CurrentData.Progression.AttemptHint)
            {
                _save.CurrentData.Progression.AttemptHint = true;
                SaveAttempt();
            }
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
        public CampaignPuzzle ChapterPuzzle { get; private set; }
        private FinaleLayout _workshop;
        private CampaignPuzzle _replay;
        public CampaignPuzzle ActivePuzzle => ChapterPuzzle ?? _replay;
        public bool Authored => ActivePuzzle != null || Duet != null;
        public bool StandalonePuzzle => Authored && ChapterPuzzle == null;
        public bool Campaign => !Daily && Challenge == null && !StandalonePuzzle && !Practicing;
        public bool Daily { get; private set; }
        public int Retries { get; private set; }
        public bool UsedAssistance => Race.Assisted || (Campaign && _save?.CurrentData.Progression.AttemptHint == true);

        public void Restart()
        {
            Retries++;
            if (Campaign && _save != null)
            {
                _save.CurrentData.Progression.AttemptRetries = Math.Min(1000, Retries);
                SaveAttempt();
            }
        }

        public Task<bool> AttemptWrite { get; private set; } = Task.FromResult(true);

        public void SaveAttempt()
        {
            if (Campaign && _save?.CurrentData.Progression.AttemptBoard != null)
                AttemptWrite = WriteAsync();
        }

        private async Task<bool> WriteAsync()
        {
            try { await _save.SaveAsync(); return true; }
            catch (System.IO.IOException) { return false; }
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
            ChapterPuzzle = null;
            _workshop = null;
            _replay = null;
            Daily = daily;
            Retries = 0;
            _date = utc.Date;
            StartError = null;
        }

        public void SelectWorkshop(FinaleLayout layout)
        {
            if (layout?.Puzzle.Code != "BW1") throw new ArgumentException(nameof(layout));
            Select(false, default);
            _workshop = layout;
            _replay = layout.Puzzle;
        }

        public void SelectDuet() => SelectPuzzle(CampaignPuzzle.Duet);

        public void SelectGarden(GardenBoard board, string title = "Workshop")
        {
            var puzzle = new GardenDuet(board ?? throw new ArgumentNullException(nameof(board)), title);
            Select(false, default);
            Duet = puzzle;
        }

        public void SelectPuzzle(CampaignPuzzle puzzle)
        {
            if (puzzle == null) throw new ArgumentNullException(nameof(puzzle));
            Select(false, default);
            _replay = puzzle;
            if (puzzle.Biome == (int)BiomeType.Garden)
                Duet = new GardenDuet(GardenBoard.FromPuzzle(puzzle), puzzle.Title);
        }

        // Replay a finished campaign puzzle as a standalone board. The journey has already advanced.
        public bool SelectReplay()
        {
            if (ChapterPuzzle != null) SelectPuzzle(ChapterPuzzle);
            else if (!StandalonePuzzle)
            {
                if (Race.Board == null) return false;
                SelectChallenge(Race.Board, Race.Rival);
            }
            return true;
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
            if (StandalonePuzzle) return _workshop?.Level(true) ?? Duet?.Level() ?? FinaleLayout.Level(_replay, true);
            if (Challenge != null) return LevelData.FromChallenge(Challenge);
            if (Daily)
                return new LevelData { IsDaily = true, Width = 7, Height = 7, Seed = _daily.GetDailySeed(_date),
                    Biome = BiomeType.Garden, CollectibleCount = 3, RouteTiming = true };

            index = Math.Max(0, index);
            var progress = _save?.CurrentData.Progression;
            bool current = progress != null && progress.CurrentLevel == index;
            var (board, puzzle) = CampaignBoard(index, settings, current ? progress.AttemptBoard : null);
            if (current)
            {
                progress.AttemptBoard = puzzle?.Code ?? board.Code;
                Retries = Math.Min(1000, Math.Max(0, progress.AttemptRetries));
            }
            ChapterPuzzle = puzzle;
            Duet = puzzle?.Biome == (int)BiomeType.Garden
                ? new GardenDuet(GardenBoard.FromPuzzle(puzzle), puzzle.Title) : null;
            if (puzzle != null) return Duet?.Level(puzzle) ?? FinaleLayout.Level(puzzle, false);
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
            if (index < Sizes.Length - 1) return;
            string saved = progress.AttemptBoard;
#if UNITY_WEBGL && !UNITY_EDITOR
            var board = await Task.FromResult(CampaignBoard(index, settings, saved));
#else
            var board = await Task.Run(() => CampaignBoard(index, settings, saved));
#endif
            if (progress.CurrentLevel == index && progress.AttemptBoard == saved)
                progress.AttemptBoard = board.puzzle?.Code ?? board.generated.Code;
        }

        private static (MazeChallenge generated, CampaignPuzzle puzzle) CampaignBoard(
            int index, DifficultySettings settings, string code)
        {
#if ENABLE_PROFILER && UNITY_5_3_OR_NEWER
            using var scope = new Unity.Profiling.ProfilerMarker("Beatitude.CampaignBoard").Auto();
#endif
            bool guided = index < Sizes.Length;
            int chapterLimit = Math.Min(8 + index / 5, 12);
            int size = guided ? Sizes[index] : CampaignSelector.Size(index, settings.MazeWidth);
            var level = new LevelData
            {
                LevelIndex = index, Width = size, Height = size,
                Seed = guided ? Seeds[index] : unchecked(1001 + index * 7919),
                Biome = (BiomeType)((index / 5) % 5),
                CollectibleCount = guided ? (index < 3 ? 2 : 3) : Math.Max(2, Math.Min(MazeChallenge.MaxCrystals, settings.CollectibleCount)),
                RouteTiming = true
            };

            if (MazeChallenge.TryParse(code, out var saved) &&
                (!guided || (saved.Seed == level.Seed && saved.Size == size && saved.Crystals == level.CollectibleCount)) &&
                saved.Biome == (int)level.Biome && saved.Size <= chapterLimit)
                return (saved, null);

            // Preserve a valid B1 attempt chosen by a previous game version, even in a new story slot.
            var puzzle = CampaignPuzzle.At(index);
            if (puzzle != null) return (null, puzzle);
            if (!guided) level.Seed = CampaignSelector.SelectSeed(level, settings.TargetDifficultyScore);
            return (new MazeChallenge(level.Seed, (int)level.Biome, level.Width, level.CollectibleCount), null);
        }

        public void AwardClear(LevelCompletedEvent result)
        {
            Awards = 0;
            if (result.Practice || Practicing || StandalonePuzzle) return;
            bool all = result.CollectiblesTotal > 0 && result.CollectiblesFound == result.CollectiblesTotal;
            bool par = !Race.Assisted && result.MovesUsed <= result.OptimalLength;
            if (ChapterPuzzle != null)
                Awards = Mastery.Award(ChapterPuzzle, all, par);
            else if (Race.Board != null)
                Awards = Mastery.Award(Race.Board, Campaign ? result.LevelIndex : -1, all, par, Daily,
                    Race.Improved && Race.Previous != null && Race.Finished.Seconds < Race.Previous.Seconds);
            if (ChapterPuzzle != null || Race.Board != null)
                Awards |= Mastery.AwardObjectives(ChapterPuzzle?.Biome ?? Race.Board.Biome,
                    !UsedAssistance && result.CompletionTimeSeconds > 0 &&
                    result.CompletionTimeSeconds <= result.OptimalLength, all);
        }

        public void Complete(int seed, float difficulty)
        {
            Retries = 0;
            if (Challenge != null || StandalonePuzzle || Practicing) return;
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
