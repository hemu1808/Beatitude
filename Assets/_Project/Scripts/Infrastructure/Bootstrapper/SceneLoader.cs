using System;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace Beatitude.Infrastructure.Bootstrapper
{
    /// <summary>
    /// Wrapper for asynchronous scene loading.
    /// </summary>
    public class SceneLoader
    {
        /// <summary>
        /// Asynchronously loads a scene by name.
        /// </summary>
        /// <param name="sceneName">The name of the scene to load.</param>
        /// <param name="mode">The load scene mode.</param>
        /// <param name="progress">Optional progress reporter.</param>
        /// <returns>A UniTask representing the asynchronous operation.</returns>
        public async UniTask LoadSceneAsync(string sceneName, LoadSceneMode mode, IProgress<float> progress = null)
        {
            var operation = SceneManager.LoadSceneAsync(sceneName, mode);
            
            while (!operation.isDone)
            {
                progress?.Report(operation.progress);
                await UniTask.Yield();
            }
            
            progress?.Report(1f);
        }

        /// <summary>
        /// Asynchronously unloads a scene by name.
        /// </summary>
        /// <param name="sceneName">The name of the scene to unload.</param>
        /// <returns>A UniTask representing the asynchronous operation.</returns>
        public async UniTask UnloadSceneAsync(string sceneName)
        {
            var operation = SceneManager.UnloadSceneAsync(sceneName);
            
            if (operation == null)
            {
                return; // Scene might not be loaded
            }

            while (!operation.isDone)
            {
                await UniTask.Yield();
            }
        }
    }
}
