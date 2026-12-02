using System;
using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// Initial state for bootstrapping the game, loading save data, settings, and progression.
    /// Pure C# — receives asynchronous initialization callback from the DI composition root.
    /// </summary>
    public class BootState : IGameState
    {
        private readonly Func<CancellationToken, Task> _onEnterCallback;

        public string LoadError { get; private set; }

        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "Boot";

        /// <summary>
        /// Initializes a new instance of <see cref="BootState"/>.
        /// </summary>
        /// <param name="onEnterCallback">Optional async bootstrap callback invoked when entering the state.</param>
        public BootState(Func<CancellationToken, Task> onEnterCallback = null)
        {
            _onEnterCallback = onEnterCallback;
        }

        /// <summary>
        /// Loads systems on entry.
        /// </summary>
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            if (_onEnterCallback != null)
            {
                try
                {
                    await _onEnterCallback(ct);
                    LoadError = null;
                }
                catch (System.IO.IOException error)
                {
                    LoadError = error.Message;
                }
            }
        }

        /// <summary>
        /// Update loop.
        /// </summary>
        public void OnUpdate(float deltaTime) { }

        /// <summary>
        /// Cleanup on exit.
        /// </summary>
        public Task OnExitAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }
}
