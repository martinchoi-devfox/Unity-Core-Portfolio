// Portfolio adaptation: TimelineReplayBaseVM.cs (reactive replay time and playback control).
using System;
using R3;

namespace Portfolio.Replay
{
    /// <summary>
    /// Time state is separate from rendering. The host calls Tick with unscaled delta time.
    /// Use on one thread; subscribe to Position for UI progress and apply scene snapshots on seek.
    /// </summary>
    public sealed class ReplayClock : IDisposable
    {
        private readonly ReactiveProperty<double> position = new(0);
        private readonly ReactiveProperty<bool> playing = new(false);
        private readonly ReactiveProperty<double> speed = new(1);
        private readonly ReactiveProperty<double> progress = new(0);
        private double duration;
        public event Action<double> SeekRequested;
        public event Action Completed;

        public ReadOnlyReactiveProperty<double> Position => position;
        public ReadOnlyReactiveProperty<bool> IsPlaying => playing;
        public ReadOnlyReactiveProperty<double> Speed => speed;
        public ReadOnlyReactiveProperty<double> Progress => progress;
        public double Duration => duration;
        public double NormalizedProgress => duration <= 0 ? 0 : position.Value / duration;

        public void Load(double durationSeconds)
        {
            if (!IsFinite(durationSeconds) || durationSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            playing.Value = false;
            duration = durationSeconds;
            Seek(0);
        }

        public void Play()
        {
            if (duration <= 0) return;
            if (position.Value >= duration) Seek(0);
            playing.Value = true;
        }

        public void Pause() => playing.Value = false;

        public void SetSpeed(double multiplier)
        {
            if (!IsFinite(multiplier) || multiplier <= 0)
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            speed.Value = multiplier;
        }

        public void Seek(double seconds)
        {
            if (!IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            var next = Math.Max(0, Math.Min(seconds, duration));
            if (next >= duration) Pause();
            Publish(next);
            SeekRequested?.Invoke(next);
        }

        public void Tick(double unscaledDeltaSeconds)
        {
            if (!playing.Value || !IsFinite(unscaledDeltaSeconds) || unscaledDeltaSeconds <= 0)
                return;
            // Integrate by frame: changing speed never recalculates past time.
            var next = Math.Min(duration, position.Value + unscaledDeltaSeconds * speed.Value);
            if (next >= duration)
            {
                playing.Value = false;
                Publish(duration);
                Completed?.Invoke();
            }
            else Publish(next);
        }

        private void Publish(double seconds)
        {
            position.Value = seconds;
            progress.Value = NormalizedProgress;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        public void Dispose()
        {
            playing.Dispose();
            position.Dispose();
            speed.Dispose();
            progress.Dispose();
            SeekRequested = null;
            Completed = null;
        }
    }
}
