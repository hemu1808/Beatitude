using System.Collections.Generic;
using Beatitude.Core.Scoring;
using Cysharp.Threading.Tasks;

namespace Beatitude.UI.Screens
{
    /// <summary>
    /// Displays per-level top completion scores and fastest times from <see cref="LeaderboardRepository"/>.
    /// </summary>
    public sealed class LeaderboardScreen : IScreen
    {
        private readonly LeaderboardRepository _repository;

        /// <inheritdoc />
        public string ScreenName => "LeaderboardScreen";

        /// <inheritdoc />
        public bool IsVisible { get; private set; }

        /// <summary>Gets the currently displayed level index.</summary>
        public int ActiveLevelIndex { get; private set; }

        /// <summary>Gets the entries currently loaded for <see cref="ActiveLevelIndex"/>.</summary>
        public IReadOnlyList<LeaderboardEntry> DisplayedEntries { get; private set; } = new List<LeaderboardEntry>();

        public LeaderboardScreen(LeaderboardRepository repository)
        {
            _repository = repository ?? new LeaderboardRepository();
        }

        /// <inheritdoc />
        public UniTask OnEnterAsync(object parameter = null)
        {
            IsVisible = true;
            int levelIdx = parameter is int idx ? idx : 0;
            SelectLevel(levelIdx);
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public UniTask OnExitAsync()
        {
            IsVisible = false;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public void OnPause() => IsVisible = false;

        /// <inheritdoc />
        public void OnResume() => IsVisible = true;

        public void SelectLevel(int levelIndex)
        {
            ActiveLevelIndex = levelIndex;
            DisplayedEntries = _repository.GetTopEntries(levelIndex);
        }
    }
}
