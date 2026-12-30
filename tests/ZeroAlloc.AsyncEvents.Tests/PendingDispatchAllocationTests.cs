using ZeroAlloc.TestHelpers;

namespace ZeroAlloc.AsyncEvents.Tests;

/// <summary>
/// What <c>InvokeAsync</c> allocates when a handler has not completed. The handlers return a task
/// that stays pending until the test completes it, so the call cannot finish synchronously. The
/// returned tasks go into a pre-sized ring so the gate itself allocates nothing. Allocations are
/// counted on the current thread only.
/// </summary>
public class PendingDispatchAllocationTests
{
    private const int Iterations = 1_000;

    // The gate makes as many calls as it needs to see a stable figure, so the number of calls is
    // not known up front. An overwritten task shares its handler's gate and completes with the others.
    private const int Ring = 4_096;

    private static async Task Gate(
        InvokeMode mode,
        int syncHandlers,
        int pendingHandlers,
        int budget,
        string label)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new AsyncEventHandler<CancelEventArgs>(mode);
        // Every delegate must be a distinct instance: Register ignores one it already holds, and a
        // lambda that captures nothing from the loop is cached by the compiler as one instance.
        var calls = new int[syncHandlers + pendingHandlers];
        for (var i = 0; i < syncHandlers; i++)
        {
            var slot = i;
            handler.Register((_, _) => { calls[slot]++; return default; });
        }

        for (var i = 0; i < pendingHandlers; i++)
        {
            var slot = syncHandlers + i;
            handler.Register((_, _) => { calls[slot]++; return new ValueTask(tcs.Task); });
        }

        Assert.Equal(syncHandlers + pendingHandlers, handler.Count);

        var args = new CancelEventArgs();
        var tasks = new ValueTask[Ring];
        var next = 0;

        var bytes = AllocationGate.MeasureBytesPerCall(
            Iterations, () => tasks[next++ % Ring] = handler.InvokeAsync(args, CancellationToken.None));

        Assert.True(bytes == budget, $"{label}: expected {budget} B per call, measured {bytes} B");
        Assert.All(tasks.Take(Math.Min(next, Ring)), t => Assert.False(t.IsCompleted));
        tcs.SetResult();
        foreach (var t in tasks)
            await t.ConfigureAwait(false);
    }

    [Fact]
    public Task Sequential_OnePendingHandler() =>
        Gate(InvokeMode.Sequential, 0, 1, SequentialOne, "Sequential, one pending handler");

    [Fact]
    public Task Sequential_FivePendingHandlers() =>
        Gate(InvokeMode.Sequential, 0, 5, SequentialFive, "Sequential, five pending handlers");

    [Fact]
    public Task Parallel_OnePendingAmongFive() =>
        Gate(InvokeMode.Parallel, 4, 1, ParallelOneOfFive, "Parallel, one pending among five");

    [Fact]
    public Task Parallel_AllFivePending() =>
        Gate(InvokeMode.Parallel, 0, 5, ParallelFive, "Parallel, five pending handlers");

    [Fact]
    public Task SingleSubscriber_Parallel() =>
        Gate(InvokeMode.Parallel, 0, 1, SingleParallel, "Parallel, single pending subscriber");

    [Fact]
    public Task SingleSubscriber_Sequential() =>
        Gate(InvokeMode.Sequential, 0, 1, SingleSequential, "Sequential, single pending subscriber");

    // Figures per call on 64-bit, measured on net10.0 Release. Handlers never complete while a gate
    // measures, so a pooled state machine box is never returned and every call pays for a new one.
    // Before the dispatch methods were non-async these were 136 B for every sequential case, 288 B
    // for parallel with one pending handler or a single subscriber, and 360 B for five pending.

    // A single pending subscriber, or a last pending handler: the handler's own ValueTask is returned.
    private const int SequentialOne = 0;
    private const int SingleParallel = 0;
    private const int SingleSequential = 0;

    // Sequential, first of five pending: the continuation is an async method whose pooled box holds
    // the pending ValueTask and the loop state, 152 B. Was 136 B.
    private const int SequentialFive = 152;

    // Parallel, one pending among five: that handler is awaited as it is, so no Task and no WhenAll
    // promise. What is left is the continuation's box, 168 B. Was 288 B.
    private const int ParallelOneOfFive = 168;

    // Parallel, five pending: the continuation's box plus the WhenAll promise, 392 B. Was 360 B.
    private const int ParallelFive = 392;
}
