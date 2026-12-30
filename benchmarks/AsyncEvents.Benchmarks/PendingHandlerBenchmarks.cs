using System.Threading.Tasks.Sources;
using BenchmarkDotNet.Attributes;
using ZeroAlloc.AsyncEvents;

namespace AsyncEvents.Benchmarks;

/// <summary>
/// Handlers that have not completed when <c>InvokeAsync</c> returns. Each pending handler returns a
/// reusable <see cref="IValueTaskSource"/> that the benchmark completes after the call, so the
/// body allocates nothing besides the library. The baseline is a hand-written direct await of one
/// pending handler.
/// </summary>
[MemoryDiagnoser]
[BenchmarkCategory("Pending")]
public class PendingHandlerBenchmarks
{
    private const int Handlers = 5;

    private Source[] _sources = [];
    private AsyncEventHandler<string> _single;
    private AsyncEventHandler<string> _sequentialFive;
    private AsyncEventHandler<string> _parallelOneOfFive;
    private AsyncEventHandler<string> _parallelFive;

    [GlobalSetup]
    public void Setup()
    {
        _sources = new Source[Handlers];
        for (var i = 0; i < Handlers; i++) _sources[i] = new Source();

        _single = new AsyncEventHandler<string>(InvokeMode.Parallel);
        _single.Register(Pending(0));

        _sequentialFive = new AsyncEventHandler<string>(InvokeMode.Sequential);
        _parallelFive = new AsyncEventHandler<string>(InvokeMode.Parallel);
        _parallelOneOfFive = new AsyncEventHandler<string>(InvokeMode.Parallel);
        for (var i = 0; i < Handlers; i++)
        {
            _sequentialFive.Register(Pending(i));
            _parallelFive.Register(Pending(i));
        }

        // One pending handler registered last, four that complete synchronously before it.
        for (var i = 0; i < Handlers - 1; i++)
        {
            var slot = i;
            _parallelOneOfFive.Register((_, _) => { _sources[slot].Calls++; return default; });
        }

        _parallelOneOfFive.Register(Pending(Handlers - 1));
    }

    private AsyncEvent<string> Pending(int index)
    {
        var source = _sources[index];
        return (_, _) => source.Start();
    }

    [Benchmark(Baseline = true)]
    public async ValueTask Direct_OnePending()
    {
        var pending = _sources[0].Start();
        _sources[0].Complete();
        await pending.ConfigureAwait(false);
    }

    [Benchmark]
    public async ValueTask SingleSubscriber_Pending()
    {
        var pending = _single.InvokeAsync("test");
        _sources[0].Complete();
        await pending.ConfigureAwait(false);
    }

    [Benchmark]
    public async ValueTask Sequential_5Handlers_Pending()
    {
        // Each handler starts only after the previous one completes, so completing the first one
        // makes the continuation start the next, which is completed in turn.
        var pending = _sequentialFive.InvokeAsync("test");
        for (var i = 0; i < Handlers; i++) _sources[i].Complete();
        await pending.ConfigureAwait(false);
    }

    [Benchmark]
    public async ValueTask Parallel_OnePendingOf5()
    {
        var pending = _parallelOneOfFive.InvokeAsync("test");
        _sources[Handlers - 1].Complete();
        await pending.ConfigureAwait(false);
    }

    [Benchmark]
    public async ValueTask Parallel_5Handlers_Pending()
    {
        var pending = _parallelFive.InvokeAsync("test");
        for (var i = 0; i < Handlers; i++) _sources[i].Complete();
        await pending.ConfigureAwait(false);
    }

    /// <summary>A reusable source: started pending, completed by the benchmark, then reset.</summary>
    private sealed class Source : IValueTaskSource
    {
        private ManualResetValueTaskSourceCore<bool> _core = new() { RunContinuationsAsynchronously = false };
        private bool _started;

        public int Calls;

        public ValueTask Start()
        {
            if (_started)
                _core.Reset();
            _started = true;
            return new ValueTask(this, _core.Version);
        }

        public void Complete()
        {
            if (_started && _core.GetStatus(_core.Version) == ValueTaskSourceStatus.Pending)
                _core.SetResult(true);
        }

        public void GetResult(short token) => _core.GetResult(token);

        public ValueTaskSourceStatus GetStatus(short token) => _core.GetStatus(token);

        public void OnCompleted(
            Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags) =>
            _core.OnCompleted(continuation, state, token, flags);
    }
}
