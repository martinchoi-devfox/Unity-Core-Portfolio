// Portfolio adaptation: AddressableManager.Resources.cs + AddressableLoadCaching.cs.
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Portfolio.Resources
{
    /// <summary>One owned handle per key and asset type; use on Unity main thread.</summary>
    public sealed class AddressableAssetCache<T> : IDisposable
    {
        private readonly Dictionary<string, AsyncOperationHandle<T>> handles = new();
        private bool disposed;

        public async UniTask<T> LoadAsync(string key, CancellationToken ct = default)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Missing key.", nameof(key));
            ct.ThrowIfCancellationRequested();

            if (handles.TryGetValue(key, out var existing) && existing.IsDone &&
                existing.Status != AsyncOperationStatus.Succeeded)
            {
                Addressables.Release(existing);
                handles.Remove(key);
            }

            if (!handles.TryGetValue(key, out var handle))
            {
                handle = Addressables.LoadAssetAsync<T>(key);
                handles.Add(key, handle);
            }

            // Every caller awaits the same operation handle, not a reused UniTask.
            // A canceled waiter does not release an operation shared by others.
            var asset = await handle.ToUniTask(cancellationToken: ct);
            ThrowIfDisposed();
            return asset;
        }

        public async UniTask PreloadAsync(IReadOnlyList<string> keys, int batchSize = 10,
            Action<float> progress = null, CancellationToken ct = default)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            if (batchSize <= 0) throw new ArgumentOutOfRangeException(nameof(batchSize));
            ThrowIfDisposed();
            progress?.Invoke(0f);
            for (int start = 0; start < keys.Count; start += batchSize)
            {
                ct.ThrowIfCancellationRequested();
                int count = Math.Min(batchSize, keys.Count - start);
                var batch = new UniTask<T>[count];
                for (int i = 0; i < count; i++)
                    batch[i] = LoadAsync(keys[start + i], ct);
                await UniTask.WhenAll(batch);
                progress?.Invoke((start + count) / (float)keys.Count);
            }
            if (keys.Count == 0) progress?.Invoke(1f);
        }

        // Owner must stop consumers and destroy instances using these assets first.
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var handle in handles.Values)
                if (handle.IsValid()) Addressables.Release(handle);
            handles.Clear();
        }

        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(AddressableAssetCache<T>));
        }
    }
}
