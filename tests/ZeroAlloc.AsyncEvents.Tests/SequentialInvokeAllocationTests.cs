using ZeroAlloc.TestHelpers;

namespace ZeroAlloc.AsyncEvents.Tests;

/// <summary>
/// Backs the README and docs/performance.md claim that <see cref="InvokeMode.Sequential"/> allocates
/// nothing when every handler completes synchronously. Each test measures the whole public
/// <c>InvokeAsync</c> call, for both handler structs and both overloads.
/// </summary>
public class SequentialInvokeAllocationTests
{
    public static TheoryData<string, bool> Cases => new()
    {
        { "plain", false },
        { "plain", true },
        { "cancelable", false },
        { "cancelable", true },
    };

    private static Func<ValueTask> Build(string kind, bool modeOverride)
    {
        var args = new CancelEventArgs();
        // Every delegate must be a distinct instance: Register ignores one it already holds, and
        // static lambdas are cached by the compiler as one instance, which registered a single handler.
        var calls = new int[4];
        var callbacks = new AsyncEvent<CancelEventArgs>[calls.Length];
        for (var i = 0; i < callbacks.Length; i++)
        {
            var slot = i;
            callbacks[i] = (_, _) => { calls[slot]++; return default; };
        }

        // With modeOverride the field is Parallel and the call asks for Sequential.
        var fieldMode = modeOverride ? InvokeMode.Parallel : InvokeMode.Sequential;

        if (string.Equals(kind, "plain", StringComparison.Ordinal))
        {
            var handler = new AsyncEventHandler<CancelEventArgs>(fieldMode);
            foreach (var cb in callbacks) handler.Register(cb);
            Assert.Equal(callbacks.Length, handler.Count);
            return modeOverride
                ? () => handler.InvokeAsync(args, InvokeMode.Sequential, CancellationToken.None)
                : () => handler.InvokeAsync(args, CancellationToken.None);
        }

        var cancelable = new CancelableAsyncEventHandler<CancelEventArgs>(fieldMode);
        foreach (var cb in callbacks) cancelable.Register(cb);
        Assert.Equal(callbacks.Length, cancelable.Count);
        return modeOverride
            ? () => cancelable.InvokeAsync(args, InvokeMode.Sequential, CancellationToken.None)
            : () => cancelable.InvokeAsync(args, CancellationToken.None);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void AllSucceedSynchronously_AllocatesNothing(string kind, bool modeOverride)
    {
        var invoke = Build(kind, modeOverride);

        AllocationGate.AssertBudget(
            0,
            1_000,
            () => invoke().GetAwaiter().GetResult(),
            $"Sequential InvokeAsync, {kind}, modeOverride={modeOverride}");
    }
}
