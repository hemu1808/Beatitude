using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState
{
    /// <summary>
    /// Represents a state in the game state machine.
    /// </summary>
    public interface IGameState
    {
        /// <summary>
        /// Gets the name of the game state.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Called when the state is entered.
        /// </summary>
        /// <param name="ct">Cancellation token for async operations.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task OnEnterAsync(CancellationToken ct = default);

        /// <summary>
        /// Called every frame while the state is active.
        /// </summary>
        /// <param name="deltaTime">The time in seconds since the last update.</param>
        void OnUpdate(float deltaTime);

        /// <summary>
        /// Called when the state is exited.
        /// </summary>
        /// <param name="ct">Cancellation token for async operations.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task OnExitAsync(CancellationToken ct = default);
    }
}
