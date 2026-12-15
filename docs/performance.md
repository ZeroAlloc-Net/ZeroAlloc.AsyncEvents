# Performance

## Methodology

Measured 2026-10-17 with [BenchmarkDotNet](https://benchmarkdotnet.org/) v0.15.8, Release
configuration, `MemoryDiagnoser` enabled, on an otherwise idle machine:

```
BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9711)
12th Gen Intel Core i9-12900HK 2.50GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 10.0.402
  net10.0 : .NET 10.0.13 (10.0.13, 10.0.1326.50504), X64 RyuJIT x86-64-v3
```

> Allocations are exact. Speed is shown as same-run ratios; absolute timings are not published.

Each benchmark ran out of process in three launches, pinned to two performance cores
(`--affinity 20`). `Ratio` is each row's mean time relative to the class baseline in the same run;
`Launch range` is the lowest and highest ratio of the three launches. The benchmark project targets
the library's LTS framework, net10.0. The library also targets net11.0, which BenchmarkDotNet does not
support in a stable release yet.

10 handlers are meant to be registered per scenario. The rows below were measured before 2026-12-16 with benchmark setups that registered one lambda that captured nothing ten times, and `Register` ignores a delegate it already holds, so the ZeroAlloc rows ran with one handler while the multicast delegate rows ran with ten. The setups now register ten distinct handlers and fail when they do not; the ratios need a re-run and are stale until then. Each handler returns `ValueTask.CompletedTask` /
`Task.CompletedTask` to isolate dispatch overhead.

Run yourself:

```bash
dotnet run --project benchmarks/AsyncEvents.Benchmarks -c Release -- --filter "*" --launchCount 3
```

## Comparison with plain events (10 handlers)

The baseline is a synchronous multicast `EventHandler<T>`.

| Method | Ratio | Launch range | Allocated |
|---|---:|---:|---:|
| Sync_MulticastDelegate_10Handlers | 1.00 | | 0 B |
| NaiveAsync_TaskWhenAll_10Handlers | 11.93 | 10.08–13.03 | 280 B |
| ZeroAlloc_Parallel_10Handlers | 0.44 | 0.43–0.45 | 0 B |
| ZeroAlloc_Sequential_10Handlers | 0.61 | 0.52–0.89 | 0 B |

Both ZeroAlloc modes allocate nothing when handlers complete synchronously, and both are faster than
a sync multicast delegate. Parallel mode is 27× faster than naive async in the same run, which
allocates 280 B per call.

## Cancelable events (10 handlers)

`CancelableAsyncEventHandler<T>` in sequential mode against a plain `AsyncEventHandler<T>` in
sequential mode. The args object is created once and reused, so the numbers cover dispatch only.

| Method | Ratio | Launch range | Allocated |
|---|---:|---:|---:|
| Sequential_Baseline_10Handlers | 1.00 | | 0 B |
| Sequential_NoCancel_10Handlers | 1.05 | 0.97–1.09 | 0 B |
| Sequential_CancelAtFirst_10Handlers | 1.19 | 1.17–1.22 | 0 B |

Checking `Cancel` before each handler costs at most a few percent over plain sequential dispatch,
and the cancelable handler allocates nothing whether or not a handler cancels.

## Parallel and sequential dispatch

`AsyncEventHandlerBenchmarks` measures each mode on its own, with no baseline: **0 B** per call for
both modes.

## When handlers do not complete synchronously

The tables above use handlers that complete before `InvokeAsync` returns. A handler that has not
completed has to be waited for, and that allocates. These figures are per call on 64-bit, net10.0
Release, asserted exactly by `PendingDispatchAllocationTests`. The handlers return a task that stays
pending until the test completes it, so they measure the call itself. Allocations are exact; no
timings are published for these rows.

| Scenario | Before | After |
|---|---:|---:|
| Single subscriber, parallel | 288 B | 0 B |
| Single subscriber, sequential | 136 B | 0 B |
| Sequential, five handlers, the first pending | 136 B | 152 B |
| Parallel, one pending among five | 288 B | 168 B |
| Parallel, five pending | 360 B | 392 B |

`InvokeAsync` is not an `async` method. While handlers complete synchronously it finishes in place,
and a single subscriber, or the last handler of a sequential chain, has its own `ValueTask` returned
as it is. The first handler that has not completed, with others still to start, hands the call to a
private async continuation, which uses a pooled state machine box. A parallel call with exactly one
handler that has not completed awaits it directly: no `Task` and no `Task.WhenAll`. The three
rows that still allocate pay for that continuation. In the gates the handlers never complete, so a
pooled box is never returned to the pool and every call pays for a new one; with handlers that do
complete, boxes are reused. The two rows that grew, `Parallel, five pending` by 32 B and
`Sequential, five handlers` by 16 B, now pay for the continuation's box, which holds the pending
`ValueTask` as well as the loop state, where the old `async` method's box held the loop state only.

`PendingHandlerBenchmarks` runs the same shapes under BenchmarkDotNet against a hand-written direct
await of one pending handler.

## Allocation notes

- **Parallel mode:** Handlers that complete synchronously and successfully are consumed in place, so when all of them do, nothing is rented and `Task.WhenAll` is never called: zero allocations. Otherwise the handlers that did not succeed on the spot go into a `Task[]` rented from `ArrayPool<Task>.Shared`, awaited with the `ReadOnlySpan<Task>` overload of `Task.WhenAll`, and the array is returned.
- **Sequential mode:** No array rented. While handlers complete synchronously the loop runs in place and allocates nothing; the last handler's `ValueTask` is returned as it is.
- **Empty handler list:** `InvokeAsync` returns `default(ValueTask)` with no state machine and no allocation.
- **NaiveAsync baseline:** `GetInvocationList()` allocates a new `object[]` per call; `new Task[n]` allocates per call — both are unavoidable with the multicast delegate approach.
