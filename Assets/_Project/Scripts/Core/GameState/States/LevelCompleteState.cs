using System;
using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// State when a level is completed.
    /// Pure C# — invokes an optional async persistence callback configured by the DI composition root.
    /// </summary>
    public class LevelCompleteState : IGameState
    {
        public bool SaveFailed { get; private set; }

        private readonly Func<CancellationToken, Task> _onEnterCallback;

        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "LevelComplete";

        /// <summary>
        /// Initializes a new instance of <see cref="LevelCompleteState"/>.
        /// </summary>
        /// <param name="onEnterCallback">Optional async callback invoked on entry (e.g., saving progression).</param>
        public LevelCompleteState(Func<CancellationToken, Task> onEnterCallback = null)
        {
            _onEnterCallback = onEnterCallback;
        }

        /// <summary>
        /// Called when the state is entered.
        /// </summary>
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            if (_onEnterCallback != null)
            {
                try
                {
                    await _onEnterCallback(ct);
                    SaveFailed = false;
                }
                catch (System.IO.IOException)
                {
                    SaveFailed = true;
                }
            }
        }

        /// <summary>
        /// Called every frame while the state is active.
        /// </summary>
        public void OnUpdate(float deltaTime) { }

        /// <summary>
        /// Called when the state is exited.
        /// </summary>
        public Task OnExitAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }
}
