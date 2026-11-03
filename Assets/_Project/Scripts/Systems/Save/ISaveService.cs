using System.Threading.Tasks;
using Beatitude.Core.Utilities;
using Cysharp.Threading.Tasks;

namespace Beatitude.Systems.Save
{
    /// <summary>
    /// Provides versioned, atomic game saving and loading functionality.
    /// </summary>
    public interface ISaveService
    {
        /// <summary>
        /// Gets the currently loaded in-memory save data snapshot.
        /// </summary>
        SaveData CurrentData { get; }

        /// <summary>
        /// Checks if there is existing save data on disk.
        /// </summary>
        Task<bool> HasSaveDataAsync();

        /// <summary>
        /// Loads the save data asynchronously into <see cref="CurrentData"/>.
        /// </summary>
        Task LoadAsync();

        /// <summary>
        /// Saves <see cref="CurrentData"/> asynchronously to disk.
        /// </summary>
        Task SaveAsync();

        /// <summary>
        /// Loads and migrates save data, returning a railway <see cref="Result{TValue, TError}"/>.
        /// </summary>
        UniTask<Result<SaveData, SaveError>> LoadResultAsync();

        /// <summary>
        /// Atomically saves the provided <paramref name="data"/> with backup rotation.
        /// </summary>
        UniTask<Result<SaveError>> SaveResultAsync(SaveData data);

        /// <summary>
        /// Deletes the current save data and backups.
        /// </summary>
        Task DeleteSaveAsync();
    }
}
