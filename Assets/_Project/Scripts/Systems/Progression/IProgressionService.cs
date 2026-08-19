using System.Threading.Tasks;

namespace Beatitude.Systems.Progression
{
    /// <summary>
    /// Manages the player's level progression and unlocks.
    /// </summary>
    public interface IProgressionService
    {
        /// <summary>
        /// Gets the current level the player is on.
        /// </summary>
        int CurrentLevel { get; }

        /// <summary>
        /// Gets the highest level index unlocked.
        /// </summary>
        int HighestUnlockedLevel { get; }

        /// <summary>
        /// Checks if a specific level is unlocked.
        /// </summary>
        bool IsLevelUnlocked(int levelIndex);

        /// <summary>
        /// Unlocks a specific level.
        /// </summary>
        void UnlockLevel(int levelIndex);

        /// <summary>
        /// Records completion statistics for a level.
        /// </summary>
        void RecordLevelCompletion(int levelIndex, float score, float timeSeconds);

        /// <summary>
        /// Loads the progression data asynchronously.
        /// </summary>
        Task LoadAsync();

        /// <summary>
        /// Saves the progression data asynchronously.
        /// </summary>
        Task SaveAsync();
    }
}
