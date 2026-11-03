using System.Threading.Tasks;
using Beatitude.Core.Utilities;
using Beatitude.Systems.Save;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Beatitude.Infrastructure.Stubs
{
    /// <summary>
    /// Stub implementation of <see cref="ISaveService"/> for development and testing.
    /// All operations are in-memory no-ops that log warnings.
    /// </summary>
    public sealed class StubSaveService : ISaveService
    {
        /// <inheritdoc />
        public SaveData CurrentData { get; private set; } = new SaveData();

        /// <inheritdoc />
        public Task<bool> HasSaveDataAsync()
        {
            Debug.LogWarning("[StubSaveService] HasSaveDataAsync called on stub.");
            return Task.FromResult(false);
        }

        /// <inheritdoc />
        public Task LoadAsync()
        {
            Debug.LogWarning("[StubSaveService] LoadAsync called on stub.");
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task SaveAsync()
        {
            Debug.LogWarning("[StubSaveService] SaveAsync called on stub.");
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public UniTask<Result<SaveData, SaveError>> LoadResultAsync()
        {
            return UniTask.FromResult(Result<SaveData, SaveError>.Ok(CurrentData));
        }

        /// <inheritdoc />
        public UniTask<Result<SaveError>> SaveResultAsync(SaveData data)
        {
            CurrentData = data ?? new SaveData();
            return UniTask.FromResult(Result<SaveError>.Ok());
        }

        /// <inheritdoc />
        public Task DeleteSaveAsync()
        {
            Debug.LogWarning("[StubSaveService] DeleteSaveAsync called on stub.");
            CurrentData = new SaveData();
            return Task.CompletedTask;
        }
    }
}
