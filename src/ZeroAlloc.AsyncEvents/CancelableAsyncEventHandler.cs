using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroAlloc.AsyncEvents;

public struct CancelableAsyncEventHandler<TArgs> where TArgs : ICancelable
{
    private sealed class State
    {
        internal AsyncEvent<TArgs>[] Callbacks = Array.Empty<AsyncEvent<TArgs>>();
    }

    private State? _state;
    private readonly InvokeMode _mode;

    public CancelableAsyncEventHandler(InvokeMode mode = InvokeMode.Parallel)
    {
        _mode = mode;
        _state = new State();
    }

    private State GetOrCreateState()
    {
        if (_state is not null) return _state;
        var s = new State();
        return Interlocked.CompareExchange(ref _state, s, null) ?? s;
    }

    public readonly int Count => _state?.Callbacks.Length ?? 0;

    public void Register(AsyncEvent<TArgs> callback)
    {
        var state = GetOrCreateState();
        AsyncEvent<TArgs>[] current, updated;
        do
        {
            current = state.Callbacks;
            foreach (var cb in current)
                if (ReferenceEquals(cb, callback)) return;
            updated = new AsyncEvent<TArgs>[current.Length + 1];
            Array.Copy(current, updated, current.Length);
            updated[current.Length] = callback;
        }
        while (Interlocked.CompareExchange(ref state.Callbacks, updated, current) != current);
    }

    public readonly void Unregister(AsyncEvent<TArgs> callback)
    {
        var state = _state;
        if (state is null) return;
        AsyncEvent<TArgs>[] current, updated;
        do
        {
            current = state.Callbacks;
            int idx = Array.IndexOf(current, callback);
            if (idx < 0) return;
            updated = new AsyncEvent<TArgs>[current.Length - 1];
            Array.Copy(current, 0, updated, 0, idx);
            Array.Copy(current, idx + 1, updated, idx, current.Length - idx - 1);
        }
        while (Interlocked.CompareExchange(ref state.Callbacks, updated, current) != current);
    }

    public readonly ValueTask InvokeAsync(TArgs args, CancellationToken ct = default)
    {
        var callbacks = _state?.Callbacks;
        if (callbacks is null || callbacks.Length == 0) return default;

        if (_mode == InvokeMode.Sequential)
            return InvokeSequentialAsync(callbacks, args, ct);

        return ParallelDispatch.InvokeAsync(callbacks, args, ct);
    }

    public readonly ValueTask InvokeAsync(TArgs args, InvokeMode modeOverride, CancellationToken ct = default)
    {
        var callbacks = _state?.Callbacks;
        if (callbacks is null || callbacks.Length == 0) return default;

        if (modeOverride == InvokeMode.Sequential)
            return InvokeSequentialAsync(callbacks, args, ct);

        return ParallelDispatch.InvokeAsync(callbacks, args, ct);
    }

    /// <summary>
    /// Runs the callbacks one after the other. Not an <c>async</c> method: while callbacks complete
    /// synchronously the loop runs in place, the last callback's <see cref="ValueTask"/> is
    /// returned as it is, and only a callback that has not completed, with another one behind it,
    /// makes the call continue in <see cref="ContinueSequentialAsync"/>. A synchronous throw still
    /// comes back inside the returned task, a cancellation keeping the original exception.
    /// </summary>
    private static ValueTask InvokeSequentialAsync(AsyncEvent<TArgs>[] callbacks, TArgs args, CancellationToken ct)
    {
        var executionContext = ExecutionContext.Capture();
        var synchronizationContext = SynchronizationContext.Current;
        try
        {
            var last = callbacks.Length - 1;
            for (var i = 0; i <= last; i++)
            {
                ct.ThrowIfCancellationRequested();
                if (args.Cancel) return default;
                var result = callbacks[i](args, ct);
                if (i == last)
                    return ParallelDispatch.Direct(result);

                if (result.IsCompletedSuccessfully)
                {
                    result.GetAwaiter().GetResult();
                    continue;
                }

                return ContinueSequentialAsync(callbacks, args, ct, i + 1, result);
            }

            return default;
        }
        catch (OperationCanceledException e)
        {
            return ParallelDispatch.CanceledAsync(e);
        }
        catch (Exception e)
        {
            return ValueTask.FromException(e);
        }
        finally
        {
            ParallelDispatch.RestoreCallerContext(executionContext, synchronizationContext);
        }
    }

    [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
    private static async ValueTask ContinueSequentialAsync(
        AsyncEvent<TArgs>[] callbacks, TArgs args, CancellationToken ct, int next, ValueTask pending)
    {
        await pending.ConfigureAwait(false);
        for (var i = next; i < callbacks.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (args.Cancel) return;
            await callbacks[i](args, ct).ConfigureAwait(false);
        }
    }

    public static CancelableAsyncEventHandler<TArgs> operator +(CancelableAsyncEventHandler<TArgs> handler, AsyncEvent<TArgs> callback)
    {
        handler.Register(callback);
        return handler;
    }

    public static CancelableAsyncEventHandler<TArgs> operator -(CancelableAsyncEventHandler<TArgs> handler, AsyncEvent<TArgs> callback)
    {
        handler.Unregister(callback);
        return handler;
    }
}
