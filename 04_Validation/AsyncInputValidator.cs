// Portfolio adaptation: SignUpPopup.cs + InputFormValidation.cs.
// Generic availability-check flow, not the original account API.
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;

namespace Portfolio.Validation
{
    public enum ValidationState { Idle, Invalid, Debouncing, Checking, Valid, Unavailable, Failed }

    /// <summary>
    /// Synchronous validation -> debounce -> cancelable availability check.
    /// The view binds State and interprets it as localized feedback.
    /// Call SetValue and Dispose on the Unity main thread.
    /// </summary>
    public sealed class AsyncInputValidator : IDisposable
    {
        private readonly Func<string, bool> isValid;
        private readonly Func<string, CancellationToken, UniTask<bool>> checkAvailable;
        private readonly TimeSpan debounce;
        private readonly ReactiveProperty<ValidationState> state = new(ValidationState.Idle);
        private CancellationTokenSource active;
        private string value;
        private int revision;
        private bool disposed;

        public AsyncInputValidator(Func<string, bool> isValid,
            Func<string, CancellationToken, UniTask<bool>> checkAvailable,
            TimeSpan? debounce = null)
        {
            this.isValid = isValid ?? throw new ArgumentNullException(nameof(isValid));
            this.checkAvailable = checkAvailable ?? throw new ArgumentNullException(nameof(checkAvailable));
            this.debounce = debounce ?? TimeSpan.FromSeconds(1);
        }

        public ReadOnlyReactiveProperty<ValidationState> State => state;
        public bool IsDirty { get; private set; }
        public bool CanSubmit => state.Value == ValidationState.Valid;

        public void SetValue(string next, bool force = false)
        {
            if (disposed) throw new ObjectDisposedException(nameof(AsyncInputValidator));
            next ??= string.Empty;
            if (!force && IsDirty && value == next) return;
            IsDirty = true;
            value = next;
            int version = ++revision;
            CancelActive();

            if (!isValid(next))
            {
                state.Value = ValidationState.Invalid;
                return;
            }

            var request = new CancellationTokenSource();
            active = request;
            RunAsync(next, version, request).Forget();
        }

        private async UniTask RunAsync(string input, int version, CancellationTokenSource request)
        {
            var ct = request.Token;
            try
            {
                // Debouncing is distinct from an actual network request.
                Publish(version, ValidationState.Debouncing);
                await UniTask.Delay(debounce, ignoreTimeScale: true, cancellationToken: ct);
                ct.ThrowIfCancellationRequested();
                Publish(version, ValidationState.Checking);
                ct.ThrowIfCancellationRequested();
                var available = await checkAvailable(input, ct);

                await UniTask.SwitchToMainThread();
                ct.ThrowIfCancellationRequested();
                Publish(version, available ? ValidationState.Valid : ValidationState.Unavailable);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
            catch (Exception)
            {
                await UniTask.SwitchToMainThread();
                Publish(version, ValidationState.Failed);
            }
            finally
            {
                await UniTask.SwitchToMainThread();
                if (ReferenceEquals(active, request))
                    active = null;
                request.Dispose();
            }
        }

        private void Publish(int version, ValidationState result)
        {
            // Even when a service ignores cancellation, old responses cannot overwrite new input.
            if (!disposed && revision == version)
                state.Value = result;
        }

        private void CancelActive()
        {
            var previous = active;
            active = null;
            previous?.Cancel(); // RunAsync owns disposal after it exits.
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            ++revision;
            CancelActive();
            state.Dispose();
        }
    }
}
