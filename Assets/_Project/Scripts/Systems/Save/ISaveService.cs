using System.Threading.Tasks;

namespace Beatitude.Systems.Save
{
    /// <summary>
    /// Provides game saving and loading functionality.
    /// </summary>
    public interface ISaveService
    {
        /// <summary>
        /// Checks if there is existing save data.
        /// </summary>
        /// <returns>True if save data exists.</returns>
        Task<bool> HasSaveDataAsync();

        /// <summary>
        /// Loads the save data asynchronously.
        /// </summary>
        /// <returns>Task representing the operation.</returns>
        Task LoadAsync();

        /// <summary>
        /// Saves the game data asynchronously.
        /// </summary>
        /// <returns>Task representing the operation.</returns>
        Task SaveAsync();

        /// <summary>
        /// Deletes the current save data.
        /// </summary>
        /// <returns>Task representing the operation.</returns>
        Task DeleteSaveAsync();
    }
}
