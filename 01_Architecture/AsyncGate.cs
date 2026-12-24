// Portfolio adaptation: AsyncGate.cs (platform-specific asynchronous mutual exclusion).
using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Portfolio.Architecture
{
    public interface IAsyncGate : IDisposable
    {
        UniTask WaitAsync(CancellationToken ct = default);
        void Release();
    }

    public static class AsyncGate
    {
        public static IAsyncGate Create()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new PlayerLoopGate();
#else
            return new SemaphoreGate();
#endif
        }

        // Callers must release only after successful acquisition, in a finally block.
        // Dispose only after all users finish.
        private sealed class SemaphoreGate : IAsyncGate
        {
            private readonly SemaphoreSlim semaphore = new(1, 1);
            public UniTask WaitAsync(CancellationToken ct = default)
                => semaphore.WaitAsync(ct).AsUniTask();
            public void Release() => semaphore.Release();
            public void Dispose() => semaphore.Dispose();
        }

        // No blocking wait on the WebGL player loop.
        // Main-thread only; not a FIFO/fairness guarantee.
        private sealed class PlayerLoopGate : IAsyncGate
        {
            private bool taken;
            private bool disposed;

            public async UniTask WaitAsync(CancellationToken ct = default)
            {
                while (true)
                {
                    if (disposed) throw new ObjectDisposedException(nameof(PlayerLoopGate));
                    ct.ThrowIfCancellationRequested();
                    if (!taken)
                    {
                        taken = true;
                        return;
                    }
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
            }

            public void Release()
            {
                if (!taken) throw new InvalidOperationException("Gate not held.");
                taken = false;
            }

            public void Dispose() => disposed = true;
        }
    }
}
