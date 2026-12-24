// Portfolio adaptation: EventDispatcher.cs (typed R3 event dispatch and lifecycle).
using System;
using System.Collections.Generic;
using System.Threading;
using R3;

namespace Portfolio.Architecture
{
    /// <summary>Instance-scoped event stream. All operations run on the Unity main thread.</summary>
    public sealed class EventDispatcher : IDisposable
    {
        private readonly Dictionary<Type, object> subjects = new();
        private readonly CancellationTokenSource lifetime = new();
        private readonly CancellationToken token;
        private bool disposed;

        public EventDispatcher() => token = lifetime.Token;
        public CancellationToken Lifetime => token;

        public Observable<T> Observe<T>()
        {
            ThrowIfDisposed();
            if (!subjects.TryGetValue(typeof(T), out var stream))
            {
                stream = new Subject<T>();
                subjects.Add(typeof(T), stream);
            }
            return ((Subject<T>)stream).AsObservable();
        }

        public void Dispatch<T>(T message)
        {
            ThrowIfDisposed();
            if (subjects.TryGetValue(typeof(T), out var stream))
                ((Subject<T>)stream).OnNext(message);
        }

        public T Track<T>(T subscription) where T : IDisposable
        {
            if (disposed)
                subscription.Dispose();
            else
                subscription.AddTo(token);
            return subscription;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try
            {
                lifetime.Cancel();
            }
            finally
            {
                foreach (var subject in subjects.Values)
                    ((IDisposable)subject).Dispose();
                subjects.Clear();
                lifetime.Dispose();
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(EventDispatcher));
        }
    }
}
