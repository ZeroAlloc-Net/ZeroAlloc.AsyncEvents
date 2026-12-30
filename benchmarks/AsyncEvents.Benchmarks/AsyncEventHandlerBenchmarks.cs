using BenchmarkDotNet.Attributes;
using ZeroAlloc.AsyncEvents;

namespace AsyncEvents.Benchmarks;

[MemoryDiagnoser]
public class AsyncEventHandlerBenchmarks
{
    private AsyncEventHandler<string> _parallelHandler;
    private AsyncEventHandler<string> _sequentialHandler;

    [GlobalSetup]
    public void Setup()
    {
        _parallelHandler = new AsyncEventHandler<string>(InvokeMode.Parallel);
        _sequentialHandler = new AsyncEventHandler<string>(InvokeMode.Sequential);

        for (var i = 0; i < 10; i++)
        {
            // Distinct instances: Register ignores a delegate it already holds.
            var slot = i;
            _parallelHandler.Register((s, ct) => { _ = slot; return ValueTask.CompletedTask; });
            _sequentialHandler.Register((s, ct) => { _ = slot; return ValueTask.CompletedTask; });
        }

        if (_parallelHandler.Count != 10 || _sequentialHandler.Count != 10)
            throw new InvalidOperationException("Every handler must be registered: ten per event.");
    }

    [Benchmark]
    public ValueTask Parallel_10Handlers() => _parallelHandler.InvokeAsync("test");

    [Benchmark]
    public ValueTask Sequential_10Handlers() => _sequentialHandler.InvokeAsync("test");
}
