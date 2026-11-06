using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Beatitude.Infrastructure.AssetManagement
{
    /// <summary>
    /// Production Addressables asset loader with reference-counted handle tracking and
    /// an in-memory registry for EditMode / PlayMode testing before Addressable groups are built.
    /// </summary>
    public sealed class AddressableLoader : IAddressableLoader, IDisposable
    {
        private readonly Dictionary<string, Object> _registeredAssets =
            new Dictionary<string, Object>(StringComparer.Ordinal);

        private readonly Dictionary<Object, int> _refCounts =
            new Dictionary<Object, int>();

        private bool _disposed;

        /// <summary>Gets the number of currently tracked live asset references.</summary>
        public int ActiveAssetCount => _refCounts.Count;

        /// <summary>
        /// Pre-registers an asset for an address (useful for EditMode/PlayMode tests or fallback assets).
        /// </summary>
        public void RegisterAsset(string address, Object asset)
        {
            if (string.IsNullOrEmpty(address) || asset == null)
            {
                return;
            }

            _registeredAssets[address] = asset;
        }

        /// <inheritdoc />
        public async UniTask<T> LoadAsync<T>(string address) where T : Object
        {
            if (_disposed || string.IsNullOrEmpty(address))
            {
                return null;
            }

            if (_registeredAssets.TryGetValue(address, out Object registered) && registered is T typed)
            {
                IncrementRefCount(typed);
                return typed;
            }

#if ADDRESSABLES_LIVE
            var handle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<T>(address);
            T loaded = await handle.ToUniTask();
            if (loaded != null)
            {
                IncrementRefCount(loaded);
            }
            return loaded;
#else
            await UniTask.CompletedTask;
            return null;
#endif
        }

        /// <inheritdoc />
        public UniTask<IList<T>> LoadAllAsync<T>(string label) where T : Object
        {
            IList<T> results = new List<T>();
            if (_disposed || string.IsNullOrEmpty(label))
            {
                return UniTask.FromResult(results);
            }

            foreach (var kvp in _registeredAssets)
            {
                if (kvp.Key.StartsWith(label, StringComparison.OrdinalIgnoreCase) && kvp.Value is T typed)
                {
                    IncrementRefCount(typed);
                    results.Add(typed);
                }
            }

            return UniTask.FromResult(results);
        }

        /// <inheritdoc />
        public void Release<T>(T asset) where T : Object
        {
            if (asset == null || !_refCounts.TryGetValue(asset, out int count))
            {
                return;
            }

            if (count <= 1)
            {
                _refCounts.Remove(asset);
            }
            else
            {
                _refCounts[asset] = count - 1;
            }
        }

        /// <inheritdoc />
        public void ReleaseAll()
        {
            _refCounts.Clear();
        }

        private void IncrementRefCount(Object asset)
        {
            if (_refCounts.TryGetValue(asset, out int current))
            {
                _refCounts[asset] = current + 1;
            }
            else
            {
                _refCounts[asset] = 1;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ReleaseAll();
        }
    }
}
