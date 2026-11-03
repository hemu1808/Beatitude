using Beatitude.Core.Scoring;
using Cysharp.Threading.Tasks;

namespace Beatitude.UI.Screens
{
    /// <summary>
    /// Screen presented when a maze sanctuary is completed.
    /// Displays the 1–3 star harmonic rating, score breakdown, and progression to the next level.
    /// </summary>
    public sealed class LevelCompleteScreen : IScreen
    {
        /// <inheritdoc />
        public string ScreenName => "LevelCompleteScreen";

        /// <inheritdoc />
        public bool IsVisible { get; private set; }

        /// <summary>Gets the score record displayed by this screen.</summary>
        public ScoreRecord DisplayedScore { get; private set; }

        /// <inheritdoc />
        public UniTask OnEnterAsync(object parameter = null)
        {
            IsVisible = true;
            if (parameter is ScoreRecord scoreRecord)
            {
                DisplayedScore = scoreRecord;
            }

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
    }
}
