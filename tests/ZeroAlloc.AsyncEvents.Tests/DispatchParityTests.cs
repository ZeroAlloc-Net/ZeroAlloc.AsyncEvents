using System.Threading.Tasks.Sources;

namespace ZeroAlloc.AsyncEvents.Tests;

/// <summary>
/// Pins what a caller observes from <c>InvokeAsync</c> when a handler throws before returning, is
/// cancelled, or stays pending, for both modes and both handler structs. The dispatch completes in
/// place while handlers complete synchronously and continues in an async method at the first
/// handler that has not; none of that may change which exception comes back, whether the result
/// is Canceled or Faulted, or in which order handlers run.
/// </summary>
public class DispatchParityTests
{
    public static TheoryData<string, InvokeMode> Cases => new()
    {
        { "plain", InvokeMode.Parallel },
        { "plain", InvokeMode.Sequential },
        { "cancelable", InvokeMode.Parallel },
        { "cancelable", InvokeMode.Sequential },
    };

    private static Func<CancellationToken, ValueTask> Build(
        string kind, InvokeMode mode, params AsyncEvent<CancelEventArgs>[] callbacks)
    {
        var args = new CancelEventArgs();
        if (string.Equals(kind, "plain", StringComparison.Ordinal))
        {
            var handler = new AsyncEventHandler<CancelEventArgs>(mode);
            foreach (var cb in callbacks) handler.Register(cb);
            return ct => handler.InvokeAsync(args, ct);
        }

        var cancelable = new CancelableAsyncEventHandler<CancelEventArgs>(mode);
        foreach (var cb in callbacks) cancelable.Register(cb);
        return ct => cancelable.InvokeAsync(args, ct);
    }

    private static AsyncEvent<CancelEventArgs> Ok(List<int> calls, int id) =>
        (_, _) => { calls.Add(id); return default; };

    private static AsyncEvent<CancelEventArgs> Throws(List<int> calls, int id, Exception ex) =>
        (_, _) => { calls.Add(id); throw ex; };

    private static AsyncEvent<CancelEventArgs> Pending(List<int> calls, int id, Task task) =>
        (_, _) => { calls.Add(id); return new ValueTask(task); };

    private static TaskCompletionSource NewGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    // --- a handler that throws before returning a ValueTask -----------------------------------

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SingleHandlerThrowingSynchronously_FaultsTheReturnedTask_WithTheSameInstance(
        string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var boom = new InvalidOperationException("boom");
        var invoke = Build(kind, mode, Throws(calls, 1, boom));

        var vt = invoke(default);

        Assert.True(vt.IsFaulted);
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => vt.AsTask());
        Assert.Same(boom, thrown);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SingleHandlerThrowingOperationCanceled_CancelsTheReturnedTask_WithTheSameInstance(
        string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var canceled = new OperationCanceledException("canceled");
        var invoke = Build(kind, mode, Throws(calls, 1, canceled));

        var vt = invoke(default);

        Assert.True(vt.IsCanceled);
        var thrown = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => vt.AsTask());
        Assert.Same(canceled, thrown);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SecondHandlerThrowingOperationCanceled_CancelsTheReturnedTask_WithTheSameInstance(
        string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var canceled = new OperationCanceledException("canceled");
        var invoke = Build(kind, mode, Ok(calls, 1), Throws(calls, 2, canceled), Ok(calls, 3));

        var vt = invoke(default);

        Assert.True(vt.IsCanceled);
        var thrown = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => vt.AsTask());
        Assert.Same(canceled, thrown);
        Assert.Equal(new[] { 1, 2 }, calls);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task HandlerThrowingAfterAnEarlierOnePended_FaultsWithTheSameInstance(string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var boom = new InvalidOperationException("boom");
        var gate = NewGate();
        var invoke = Build(kind, mode, Pending(calls, 1, gate.Task), Throws(calls, 2, boom));

        var task = invoke(default).AsTask();

        if (mode == InvokeMode.Sequential)
        {
            // Handler 2 starts only after handler 1 completes.
            Assert.False(task.IsCompleted);
            Assert.Equal(new[] { 1 }, calls);
            gate.SetResult();
        }

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => task);
        Assert.Same(boom, thrown);
        Assert.Equal(new[] { 1, 2 }, calls);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task TokenCanceledBeforeTheCall_CancelsWithoutCallingHandlers(string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var invoke = Build(kind, mode, Ok(calls, 1), Ok(calls, 2));

        var vt = invoke(cts.Token);

        Assert.True(vt.IsCanceled);
        var thrown = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => vt.AsTask());
        Assert.Equal(cts.Token, thrown.CancellationToken);
        Assert.Empty(calls);
    }

    // --- one handler that has not completed ---------------------------------------------------

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SinglePendingHandler_CompletesWhenItDoes(string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var gate = NewGate();
        var invoke = Build(kind, mode, Pending(calls, 1, gate.Task));

        var task = invoke(default).AsTask();

        Assert.False(task.IsCompleted);
        gate.SetResult();
        await task;
        Assert.Equal(TaskStatus.RanToCompletion, task.Status);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SinglePendingHandler_ThatFaults_ThrowsItsException(string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var boom = new InvalidOperationException("boom");
        var gate = NewGate();
        var invoke = Build(kind, mode, Ok(calls, 1), Pending(calls, 2, gate.Task));

        var task = invoke(default).AsTask();
        gate.SetException(boom);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => task);
        Assert.Same(boom, thrown);
        Assert.Equal(TaskStatus.Faulted, task.Status);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SinglePendingHandler_ThatIsCanceled_CancelsTheInvocation(string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        using var cts = new CancellationTokenSource();
        var gate = NewGate();
        var invoke = Build(kind, mode, Ok(calls, 1), Pending(calls, 2, gate.Task));

        var task = invoke(default).AsTask();
        await cts.CancelAsync();
        gate.SetCanceled(cts.Token);

        var thrown = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(cts.Token, thrown.CancellationToken);
        Assert.Equal(TaskStatus.Canceled, task.Status);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SinglePendingSourceBackedHandler_ThatFaults_ThrowsItsException(string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var boom = new InvalidOperationException("boom");
        var source = new PendingSource();
        var invoke = Build(kind, mode, Ok(calls, 1), (_, _) => new ValueTask(source, source.Token));

        var task = invoke(default).AsTask();
        Assert.False(task.IsCompleted);
        source.SetException(boom);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => task);
        Assert.Same(boom, thrown);
        Assert.Equal(1, source.GetResultCalls);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SinglePendingSourceBackedHandler_ThatIsCanceled_CancelsTheInvocation(string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var source = new PendingSource();
        var invoke = Build(kind, mode, Ok(calls, 1), (_, _) => new ValueTask(source, source.Token));

        var task = invoke(default).AsTask();
        source.SetException(new OperationCanceledException("canceled"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(TaskStatus.Canceled, task.Status);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SinglePendingSourceBackedHandler_ThatSucceeds_ReadsItsResultOnce(string kind, InvokeMode mode)
    {
        var calls = new List<int>();
        var source = new PendingSource();
        var invoke = Build(kind, mode, Ok(calls, 1), (_, _) => new ValueTask(source, source.Token));

        var task = invoke(default).AsTask();
        source.SetResult();
        await task;

        Assert.Equal(1, source.GetResultCalls);
    }

    // --- ordering -----------------------------------------------------------------------------

    [Theory]
    [InlineData("plain")]
    [InlineData("cancelable")]
    public async Task Sequential_StartsHandlerNPlusOneOnlyAfterHandlerNCompletes(string kind)
    {
        var calls = new List<int>();
        var first = NewGate();
        var second = NewGate();
        var invoke = Build(
            kind,
            InvokeMode.Sequential,
            Ok(calls, 1),
            Pending(calls, 2, first.Task),
            Ok(calls, 3),
            Pending(calls, 4, second.Task),
            Ok(calls, 5));

        var task = invoke(default).AsTask();

        Assert.Equal(new[] { 1, 2 }, calls);
        first.SetResult();
        await WaitUntil(() => calls.Count == 4);
        Assert.Equal(new[] { 1, 2, 3, 4 }, calls);
        Assert.False(task.IsCompleted);
        second.SetResult();
        await task;
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, calls);
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("cancelable")]
    public async Task Sequential_PendingLastHandler_CompletesWhenItDoes(string kind)
    {
        var calls = new List<int>();
        var gate = NewGate();
        var invoke = Build(kind, InvokeMode.Sequential, Ok(calls, 1), Ok(calls, 2), Pending(calls, 3, gate.Task));

        var task = invoke(default).AsTask();

        Assert.False(task.IsCompleted);
        Assert.Equal(new[] { 1, 2, 3 }, calls);
        gate.SetResult();
        await task;
    }

    [Fact]
    public async Task Sequential_FaultOfAPendingHandler_SkipsTheLaterOnes()
    {
        var calls = new List<int>();
        var boom = new InvalidOperationException("boom");
        var gate = NewGate();
        var invoke = Build("plain", InvokeMode.Sequential, Pending(calls, 1, gate.Task), Ok(calls, 2));

        var task = invoke(default).AsTask();
        gate.SetException(boom);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => task);
        Assert.Same(boom, thrown);
        Assert.Equal(new[] { 1 }, calls);
    }

    [Fact]
    public async Task Sequential_CancelableArgs_StopTheChainAfterAPendingHandler()
    {
        var calls = new List<int>();
        var gate = NewGate();
        var args = new CancelEventArgs();
        var handler = new CancelableAsyncEventHandler<CancelEventArgs>(InvokeMode.Sequential);
        handler.Register((a, _) => { calls.Add(1); a.Cancel = true; return new ValueTask(gate.Task); });
        handler.Register((_, _) => { calls.Add(2); return default; });

        var task = handler.InvokeAsync(args, default).AsTask();
        gate.SetResult();
        await task;

        Assert.Equal(new[] { 1 }, calls);
    }

    [Fact]
    public async Task Sequential_TokenCanceledWhileAHandlerPends_CancelsBeforeTheNextHandler()
    {
        var calls = new List<int>();
        using var cts = new CancellationTokenSource();
        var gate = NewGate();
        var invoke = Build("plain", InvokeMode.Sequential, Pending(calls, 1, gate.Task), Ok(calls, 2));

        var task = invoke(cts.Token).AsTask();
        await cts.CancelAsync();
        gate.SetResult();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(TaskStatus.Canceled, task.Status);
        Assert.Equal(new[] { 1 }, calls);
    }

    // --- a fault returned by a handler ---------------------------------------------------------

    public static TheoryData<string, InvokeMode, int> ReturnedFaultPositions => new()
    {
        { "plain", InvokeMode.Parallel, 0 },
        { "plain", InvokeMode.Parallel, 1 },
        { "plain", InvokeMode.Sequential, 0 },
        { "plain", InvokeMode.Sequential, 1 },
        { "cancelable", InvokeMode.Parallel, 0 },
        { "cancelable", InvokeMode.Parallel, 1 },
        { "cancelable", InvokeMode.Sequential, 0 },
        { "cancelable", InvokeMode.Sequential, 1 },
    };

    private static AsyncEvent<CancelEventArgs>[] WithFaultAt(List<int> calls, int position, Exception ex)
    {
        // Position 0 is a lone handler. Position 1 is the last of two, behind one that succeeds.
        AsyncEvent<CancelEventArgs> faulted = (_, _) => { calls.Add(position + 1); return new ValueTask(Task.FromException(ex)); };
        return position == 0 ? new[] { faulted } : new[] { Ok(calls, 1), faulted };
    }

    [Theory]
    [MemberData(nameof(ReturnedFaultPositions))]
    public async Task HandlerReturningATaskFaultedWithOperationCanceled_CancelsTheInvocation(
        string kind, InvokeMode mode, int position)
    {
        var calls = new List<int>();
        var canceled = new OperationCanceledException("returned");
        var invoke = Build(kind, mode, WithFaultAt(calls, position, canceled));

        var task = invoke(default).AsTask();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(TaskStatus.Canceled, task.Status);
        var thrown = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Same(canceled, thrown);
    }

    [Theory]
    [MemberData(nameof(ReturnedFaultPositions))]
    public async Task HandlerReturningAFaultedTask_FaultsTheInvocation_WithTheSameInstance(
        string kind, InvokeMode mode, int position)
    {
        var calls = new List<int>();
        var boom = new InvalidOperationException("returned");
        var invoke = Build(kind, mode, WithFaultAt(calls, position, boom));

        var task = invoke(default).AsTask();

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => task);
        Assert.Same(boom, thrown);
        Assert.Equal(TaskStatus.Faulted, task.Status);
    }

    // --- the caller's ambient state -------------------------------------------------------------

    private static readonly AsyncLocal<int> Ambient = new();

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SubscriberSettingAnAsyncLocalSynchronously_DoesNotLeakItToTheCaller(string kind, InvokeMode mode)
    {
        Ambient.Value = 1;
        try
        {
            var invoke = Build(kind, mode, (_, _) => { Ambient.Value = 2; return default; });

            var vt = invoke(default);

            Assert.Equal(1, Ambient.Value);
            await vt;
        }
        finally
        {
            Ambient.Value = 0;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SubscribersSettingAnAsyncLocal_BeforeAPendingOne_DoNotLeakItToTheCaller(string kind, InvokeMode mode)
    {
        Ambient.Value = 1;
        try
        {
            var gate = NewGate();
            var calls = new List<int>();
            var invoke = Build(
                kind,
                mode,
                (_, _) => { Ambient.Value = 2; return default; },
                Pending(calls, 2, gate.Task),
                Ok(calls, 3));

            var task = invoke(default).AsTask();

            Assert.Equal(1, Ambient.Value);
            gate.SetResult();
            await task;
            Assert.Equal(1, Ambient.Value);
        }
        finally
        {
            Ambient.Value = 0;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void SubscriberSettingAnAsyncLocal_ThenThrowing_DoesNotLeakItToTheCaller(string kind, InvokeMode mode)
    {
        Ambient.Value = 1;
        try
        {
            var invoke = Build(kind, mode, (_, _) => { Ambient.Value = 2; throw new InvalidOperationException(); });

            var vt = invoke(default);

            Assert.True(vt.IsFaulted);
            Assert.Equal(1, Ambient.Value);
        }
        finally
        {
            Ambient.Value = 0;
        }
    }

    // --- a first result nobody awaits ----------------------------------------------------------

    [Theory]
    [InlineData("plain")]
    [InlineData("cancelable")]
    public async Task Parallel_FirstPendingSourceBacked_IsConsumedWhenALaterHandlerThrows(string kind)
    {
        var boom = new InvalidOperationException("boom");
        var source = new PendingSource();
        var invoke = Build(
            kind,
            InvokeMode.Parallel,
            (_, _) => new ValueTask(source, source.Token),
            (_, _) => throw boom);

        var task = invoke(default).AsTask();

        // The later failure comes back without waiting for the first handler.
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => task);
        Assert.Same(boom, thrown);
        Assert.Equal(0, source.GetResultCalls);

        source.SetResult();
        await WaitUntil(() => source.GetResultCalls == 1);
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("cancelable")]
    public async Task Parallel_FirstPendingSourceBacked_IsConsumedWhenTheTokenFiresBeforeTheNextHandler(string kind)
    {
        using var cts = new CancellationTokenSource();
        var source = new PendingSource();
        var invoke = Build(
            kind,
            InvokeMode.Parallel,
            (_, _) => new ValueTask(source, source.Token),
            (_, _) => { cts.Cancel(); return default; },
            (_, _) => default);

        var task = invoke(cts.Token).AsTask();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(0, source.GetResultCalls);

        source.SetResult();
        await WaitUntil(() => source.GetResultCalls == 1);
    }

    [Fact]
    public async Task Parallel_FirstPendingSourceBacked_ThatFaultsAfterALaterThrow_IsObserved()
    {
        var source = new PendingSource();
        var invoke = Build(
            "plain",
            InvokeMode.Parallel,
            (_, _) => new ValueTask(source, source.Token),
            (_, _) => throw new InvalidOperationException("later"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => invoke(default).AsTask());

        source.SetException(new InvalidOperationException("first"));
        await WaitUntil(() => source.GetResultCalls == 1);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "condition not met in time");
            await Task.Delay(1).ConfigureAwait(false);
        }
    }

    /// <summary>A source that stays pending until the test completes it, and counts GetResult calls.</summary>
    private sealed class PendingSource : IValueTaskSource
    {
        private ManualResetValueTaskSourceCore<bool> _core = new() { RunContinuationsAsynchronously = true };

        public short Token => _core.Version;

        public int GetResultCalls { get; private set; }

        public void SetResult() => _core.SetResult(true);

        public void SetException(Exception ex) => _core.SetException(ex);

        public void GetResult(short token)
        {
            GetResultCalls++;
            _core.GetResult(token);
        }

        public ValueTaskSourceStatus GetStatus(short token) => _core.GetStatus(token);

        public void OnCompleted(
            Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags) =>
            _core.OnCompleted(continuation, state, token, flags);
    }
}
