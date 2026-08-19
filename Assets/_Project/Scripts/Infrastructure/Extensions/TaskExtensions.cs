using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Beatitude.Infrastructure.Extensions
{
    /// <summary>
    /// Extension methods for UniTask operations.
    /// </summary>
    public static class TaskExtensions
    {
        /// <summary>
        /// Fires and forgets a UniTask, logging any exceptions that occur.
        /// </summary>
        /// <param name="task">The task to run.</param>
        public static void Forget(this UniTask task)
        {
            task.Forget(e => Debug.LogError($"[UniTask] Exception caught in Forget: {e}"));
        }

        /// <summary>
        /// Adds a timeout to a UniTask.
        /// </summary>
        /// <param name="task">The task to wrap.</param>
        /// <param name="seconds">The timeout duration in seconds.</param>
        /// <returns>A new UniTask that completes when the original task completes or the timeout expires.</returns>
        public static async UniTask WithTimeout(this UniTask task, float seconds)
        {
            using var cts = new CancellationTokenSource();
            cts.CancelAfterSlim(TimeSpan.FromSeconds(seconds));
            
            try
            {
                await task.AttachExternalCancellation(cts.Token);
            }
            catch (OperationCanceledException)
            {
                Debug.LogWarning($"[UniTask] Task timed out after {seconds} seconds.");
                throw new TimeoutException($"Task timed out after {seconds} seconds.");
            }
        }

        /// <summary>
        /// Attaches a cancellation token to a UniTask.
        /// </summary>
        /// <param name="task">The task to wrap.</param>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>A new UniTask attached to the cancellation token.</returns>
        public static UniTask WithCancellation(this UniTask task, CancellationToken ct)
        {
            return task.AttachExternalCancellation(ct);
        }
    }
}
