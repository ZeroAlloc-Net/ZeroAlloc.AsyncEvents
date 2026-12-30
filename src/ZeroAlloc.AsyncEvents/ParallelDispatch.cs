using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroAlloc.AsyncEvents;

/// <summary>
/// The dispatch shared by <see cref="AsyncEventHandler{TArgs}"/> and
/// <see cref="CancelableAsyncEventHandler{TArgs}"/>: the <see cref="InvokeMode.Parallel"/> fan-out,
/// and the helper both sequential loops use to fail a call the way an async method would.
/// </summary>
internal static class ParallelDispatch
{
    /// <summary>
    /// Starts every callback, then waits for the ones that did not already succeed.
    /// </summary>
    /// <remarks>
    /// This entry point is not an <c>async</c> method, so a call whose callbacks all complete
    /// synchronously and successfully finishes in place and allocates nothing, and a single
    /// subscriber has its own <see cref="ValueTask"/> returned as it is. At the first callback that
    /// did not succeed on the spot, the call continues in <see cref="ContinueAsync{TArgs}"/>.
    /// <para>
    /// What a caller observes is what the old <c>async</c> method gave. A synchronous throw from a
    /// callback, or from the token check, comes back inside the returned task: a failure fails it,
    /// and an <see cref="OperationCanceledException"/> cancels it and keeps the original instance.
    /// </para>
    /// </remarks>
    internal static ValueTask InvokeAsync<TArgs>(AsyncEvent<TArgs>[] callbacks, TArgs args, CancellationToken ct)
    {
        var executionContext = ExecutionContext.Capture();
        var synchronizationContext = SynchronizationContext.Current;
        try
        {
            var count = callbacks.Length;
            for (var i = 0; i < count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var result = callbacks[i](args, ct);
                if (i == 0 && count == 1)
                    return Direct(result);

                if (result.IsCompletedSuccessfully)
                {
                    // Read the result, as AsTask would have, so a pooled IValueTaskSource behind the
                    // ValueTask is released.
                    result.GetAwaiter().GetResult();
                    continue;
                }

                return ContinueAsync(callbacks, args, ct, i + 1, result);
            }

            return default;
        }
        catch (OperationCanceledException e)
        {
            return CanceledAsync(e);
        }
        catch (Exception e)
        {
            return ValueTask.FromException(e);
        }
        finally
        {
            RestoreCallerContext(executionContext, synchronizationContext);
        }
    }

    /// <summary>
    /// Undoes what a subscriber changed in the caller's ambient state while it ran in place, the
    /// way <c>AsyncMethodBuilderCore.Start</c> did for the old async entry points: the thread's
    /// <see cref="ExecutionContext"/>, which holds every <see cref="AsyncLocal{T}"/> value, and its
    /// <see cref="SynchronizationContext"/>. Nothing is written when neither changed, and nothing is
    /// allocated: <see cref="ExecutionContext.Capture"/> returns the immutable context itself. A
    /// null capture means flow is suppressed on the thread; there is nothing to restore then.
    /// </summary>
    internal static void RestoreCallerContext(ExecutionContext? executionContext, SynchronizationContext? synchronizationContext)
    {
        if (!ReferenceEquals(SynchronizationContext.Current, synchronizationContext))
            SynchronizationContext.SetSynchronizationContext(synchronizationContext);

        if (executionContext is not null && !ReferenceEquals(ExecutionContext.Capture(), executionContext))
            ExecutionContext.Restore(executionContext);
    }

    /// <summary>
    /// Returns a callback's <see cref="ValueTask"/> to the caller as it is, except one that has
    /// already faulted: that goes through <see cref="FaultedAsync"/>, so a returned fault carrying an
    /// <see cref="OperationCanceledException"/> ends Canceled, as it did when the old async method
    /// awaited it. A task that is still pending is returned untouched: whether it will fault with a
    /// cancellation is unknowable, and observing it would need a continuation per call.
    /// </summary>
    internal static ValueTask Direct(ValueTask result) => result.IsFaulted ? FaultedAsync(result) : result;

    /// <summary>
    /// Awaits an already faulted <see cref="ValueTask"/> in an async method, so the builder turns it
    /// into the status the old async entry point produced: Canceled for an
    /// <see cref="OperationCanceledException"/>, Faulted for anything else, the first exception
    /// rethrown as the same instance. Failure path only.
    /// </summary>
    private static async ValueTask FaultedAsync(ValueTask faulted) => await faulted.ConfigureAwait(false);

    /// <summary>
    /// Fails the returned task with a cancellation, keeping the original exception. A plain method
    /// cannot end a task Canceled by throwing, so this does what the async builder did for the old
    /// async entry point: it rethrows the very exception from an async method. Failure path only.
    /// </summary>
    internal static async ValueTask CanceledAsync(OperationCanceledException exception)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        ExceptionDispatchInfo.Capture(exception).Throw();
    }

    /// <summary>
    /// Starts the callbacks after the first one that did not succeed on the spot, then waits for the
    /// ones that did not already succeed.
    /// </summary>
    /// <remarks>
    /// A callback whose <see cref="ValueTask"/> has already completed successfully is consumed on
    /// the spot and never becomes a <see cref="Task"/>. When the first callback is the only one that
    /// did not, it is awaited as it is: no <see cref="Task"/> and no <c>WhenAll</c>. Awaiting one
    /// task surfaces what <c>WhenAll</c> over that task would: its fault, or its cancellation.
    /// <para>
    /// When a second callback has not succeeded either, both go to the <c>ReadOnlySpan&lt;Task&gt;</c>
    /// overload of <c>WhenAll</c>, which reads the slice of a pool array without copying it, in
    /// registration order exactly as before. A successful task contributes no exception and no
    /// cancellation to <c>WhenAll</c>, so leaving those out does not change which exception the
    /// caller observes, whether the result is cancelled, or when it completes.
    /// </para>
    /// </remarks>
    [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
    private static async ValueTask ContinueAsync<TArgs>(
        AsyncEvent<TArgs>[] callbacks, TArgs args, CancellationToken ct, int next, ValueTask first)
    {
        var count = callbacks.Length;
        Task[]? tasks = null;
        var pending = 0;
        try
        {
            try
            {
                for (var i = next; i < count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var result = callbacks[i](args, ct);
                    if (result.IsCompletedSuccessfully)
                    {
                        result.GetAwaiter().GetResult();
                        continue;
                    }

                    if (tasks is null)
                    {
                        tasks = ArrayPool<Task>.Shared.Rent(count - next + 1);
                        tasks[pending++] = first.AsTask();
                    }

                    tasks[pending++] = result.AsTask();
                }
            }
            catch when (tasks is null)
            {
                // A later callback threw or the token fired while the first result was not yet
                // consumed. The failure propagates now; the first result is consumed whenever it
                // completes. With a task array rented, the first one was already converted.
                Abandon(first);
                throw;
            }

            if (tasks is null)
            {
                await first.ConfigureAwait(false);
                return;
            }

            await Task.WhenAll(new ReadOnlySpan<Task>(tasks, 0, pending)).ConfigureAwait(false);
        }
        finally
        {
            if (tasks is not null)
                ArrayPool<Task>.Shared.Return(tasks, clearArray: true);
        }
    }

    /// <summary>
    /// Arranges for a pending <see cref="ValueTask"/> nobody awaits to be consumed once it completes,
    /// without waiting for it: <see cref="ValueTask.AsTask"/> reads the result, which releases a
    /// pooled <see cref="System.Threading.Tasks.Sources.IValueTaskSource"/>, and a continuation
    /// observes a fault so it does not surface as an unobserved task exception. Failure path only.
    /// </summary>
    private static void Abandon(ValueTask abandoned)
    {
        _ = abandoned.AsTask().ContinueWith(
            static t => _ = t.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}
