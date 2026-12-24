// Portfolio adaptation: AddressableManager.cs (size check, union download, progress).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Portfolio.Resources
{
    public static class AddressableDownload
    {
        // Addressables must already be initialized. Call on the Unity main thread.
        public static async UniTask<long> PrepareAsync(
            IEnumerable<string> labelsOrKeys,
            Action<float> progress = null,
            CancellationToken ct = default)
        {
            if (labelsOrKeys == null) throw new ArgumentNullException(nameof(labelsOrKeys));
            var keys = labelsOrKeys.Where(k => !string.IsNullOrWhiteSpace(k))
                                   .Distinct(StringComparer.Ordinal).ToArray();
            ct.ThrowIfCancellationRequested();
            progress?.Invoke(0f);
            if (keys.Length == 0)
            {
                progress?.Invoke(1f);
                return 0;
            }

            // Query all keys together so shared bundle dependencies are not
            // counted repeatedly by summing separate per-key size queries.
            var sizeHandle = Addressables.GetDownloadSizeAsync((IEnumerable)keys);
            long missingBytes;
            try
            {
                missingBytes = await sizeHandle.ToUniTask(cancellationToken: ct);
                if (sizeHandle.Status != AsyncOperationStatus.Succeeded)
                    throw new InvalidOperationException("Size query failed.", sizeHandle.OperationException);
            }
            finally
            {
                if (sizeHandle.IsValid()) Addressables.Release(sizeHandle);
            }

            ct.ThrowIfCancellationRequested();
            if (missingBytes == 0)
            {
                progress?.Invoke(1f);
                return 0;
            }

            // Union downloads each shared dependency once.
            var download = Addressables.DownloadDependenciesAsync(
                (IEnumerable)keys, Addressables.MergeMode.Union, false);
            try
            {
                while (!download.IsDone)
                {
                    ct.ThrowIfCancellationRequested();
                    // Byte-based progress rather than count-based operation progress.
                    progress?.Invoke(download.GetDownloadStatus().Percent);
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
                ct.ThrowIfCancellationRequested();
                if (download.Status != AsyncOperationStatus.Succeeded)
                    throw new InvalidOperationException("Dependency download failed.", download.OperationException);
                progress?.Invoke(1f);
                return missingBytes;
            }
            finally
            {
                // Cancels this caller's wait; the provider may finish the download.
                if (download.IsValid()) Addressables.Release(download);
            }
        }
    }
}
