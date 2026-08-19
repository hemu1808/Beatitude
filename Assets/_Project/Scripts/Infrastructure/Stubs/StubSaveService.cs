using System.Threading.Tasks;
using Beatitude.Systems.Save;
using UnityEngine;

namespace Beatitude.Infrastructure.Stubs
{
    /// <summary>
    /// Stub implementation of <see cref="ISaveService"/> for development and testing.
    /// All operations are no-ops that log warnings.
    /// </summary>
    public sealed class StubSaveService : ISaveService
    {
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
        public Task DeleteSaveAsync()
        {
            Debug.LogWarning("[StubSaveService] DeleteSaveAsync called on stub.");
            return Task.CompletedTask;
        }
    }
}
