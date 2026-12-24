// Portfolio adaptation: ChipAnimationQueue.cs.
// Generic UI movement: sequential batches, concurrent moves inside a batch.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace Portfolio.Animation
{
    public enum PlaybackResult { Completed, Skipped, TimedOut, Interrupted }

    public sealed class AnimationBatchQueue : IDisposable
    {
        public readonly struct Move
        {
            public readonly RectTransform Target;
            public readonly Vector2 Destination;
            public readonly float Seconds;

            public Move(RectTransform target, Vector2 destination, float seconds)
            {
                Target = target;
                Destination = destination;
                Seconds = Mathf.Max(0f, seconds);
            }
        }

        private sealed class Batch
        {
            public Move[] Moves;
            public CancellationToken Token;
            public readonly UniTaskCompletionSource<PlaybackResult> Completion = new();
        }

        private readonly Queue<Batch> pending = new();
        private Sequence current;
        private bool running, disposed;
        private float speed = 1f;

        public bool IsProcessing => running;

        // All public operations run on the Unity main thread.
        public UniTask<PlaybackResult> Enqueue(IEnumerable<Move> moves, CancellationToken skip = default)
        {
            if (disposed) throw new ObjectDisposedException(nameof(AnimationBatchQueue));
            if (moves == null) throw new ArgumentNullException(nameof(moves));
            var batch = new Batch { Moves = moves.ToArray(), Token = skip };
            pending.Enqueue(batch);
            if (!running) DrainAsync().Forget();
            return batch.Completion.Task;
        }

        public void SetSpeed(float value)
        {
            speed = Mathf.Clamp(value, 0.1f, 4f);
            if (current != null && current.IsActive()) current.timeScale = speed;
        }

        private async UniTask DrainAsync()
        {
            running = true;
            try
            {
                while (!disposed && pending.Count > 0)
                {
                    var batch = pending.Dequeue();
                    try
                    {
                        batch.Completion.TrySetResult(await PlayAsync(batch));
                    }
                    catch (Exception ex)
                    {
                        batch.Completion.TrySetException(ex);
                    }
                }
            }
            finally { running = false; }
        }

        private async UniTask<PlaybackResult> PlayAsync(Batch batch)
        {
            if (batch.Token.IsCancellationRequested)
            {
                Snap(batch);
                return PlaybackResult.Skipped;
            }

            var moves = batch.Moves.Where(m => m.Target != null).ToArray();
            if (moves.Length == 0) return PlaybackResult.Completed;
            var sequence = DOTween.Sequence().SetUpdate(true).SetAutoKill(false).Pause();
            current = sequence;
            try
            {
                foreach (var move in moves)
                    sequence.Join(move.Target.DOAnchorPos(move.Destination, move.Seconds)
                        .SetEase(Ease.OutQuad));
                sequence.timeScale = speed;
                sequence.Play();
                float elapsed = 0f;

                while (!disposed && sequence.IsActive() && !sequence.IsComplete())
                {
                    if (batch.Token.IsCancellationRequested)
                    {
                        sequence.Kill(false);
                        Snap(batch);
                        return PlaybackResult.Skipped;
                    }
                    if (elapsed >= 30f)
                    {
                        sequence.Kill(false);
                        Snap(batch);
                        return PlaybackResult.TimedOut;
                    }
                    await UniTask.Yield(PlayerLoopTiming.Update);
                    elapsed += Time.unscaledDeltaTime;
                }

                if (disposed || !sequence.IsActive()) return PlaybackResult.Interrupted;
                Snap(batch);
                return PlaybackResult.Completed;
            }
            finally
            {
                if (sequence.IsActive()) sequence.Kill(false);
                current = null;
            }
        }

        private static void Snap(Batch batch)
        {
            foreach (var move in batch.Moves)
                if (move.Target != null) move.Target.anchoredPosition = move.Destination;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (current != null && current.IsActive()) current.Kill(false);
            while (pending.Count > 0)
                pending.Dequeue().Completion.TrySetResult(PlaybackResult.Interrupted);
        }
    }
}
