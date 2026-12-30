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

Each benchmark ran out of process in three launches. `Ratio` is each row's mean time relative to the class baseline in the same run;
`Launch range` is the lowest and highest ratio of the three launches. The benchmark project targets
the library's LTS framework, net10.0. The library also targets net11.0, which BenchmarkDotNet does not
support in a stable release yet.

Re-measured on a dedicated machine: 12th Gen Intel Core i9-12900HK laptop, Windows 11 10.0.26300,
.NET SDK 11.0.101 running .NET 10.0.16, BenchmarkDotNet 0.15.8, on AC power in the high performance
plan, three launches (`--launchCount 3`), not pinned to cores. The setups register ten distinct
handlers per scenario and fail when they do not. Each handler returns `ValueTask.CompletedTask` /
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
| NaiveAsync_TaskWhenAll_10Handlers | 9.47 | 8.92–10.37 | 280 B |
| ZeroAlloc_Parallel_10Handlers | 0.74 | 0.73–0.74 | 0 B |
| ZeroAlloc_Sequential_10Handlers | 0.71 | 0.71 | 0 B |

Both ZeroAlloc modes allocate nothing when handlers complete synchronously, and both are faster than
a sync multicast delegate. Parallel mode is about 13× faster than naive async in the same run, which
allocates 280 B per call (12.0 to 14.1 over the three launches).

## Cancelable events (10 handlers)

`CancelableAsyncEventHandler<T>` in sequential mode against a plain `AsyncEventHandler<T>` in
sequential mode. The args object is created once and reused, so the numbers cover dispatch only.

| Method | Ratio | Launch range | Allocated |
|---|---:|---:|---:|
| Sequential_Baseline_10Handlers | 1.00 | | 0 B |
| Sequential_NoCancel_10Handlers | 1.08 | 1.05–1.13 | 0 B |
| Sequential_CancelAtFirst_10Handlers | 0.58 | 0.55–0.65 | 0 B |

Checking `Cancel` before each handler costs about 8% over plain sequential dispatch. A first
handler that cancels is faster than the baseline, because the other nine handlers never run. The
cancelable handler allocates nothing whether or not a handler cancels.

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
await of one pending handler. The baseline is one pending handler, so the rows with five handlers
do five times the work; read the ratio as the cost of the call against a single direct await.
Same machine and label as above:

| Scenario | Ratio to one direct await | Launch range |
|---|---:|---:|
| Single subscriber | 1.61 | 1.12–1.92 |
| Sequential, five handlers | 11.6 | 9.4–13.0 |
| Parallel, one pending among five | 5.3 | 4.2–5.9 |
| Parallel, five pending | 19.9 | 16.2–22.3 |

The benchmark completes every handler after the call, so pooled boxes are reused and its allocation
column differs from the gates above: it shows 0 B for the first three rows and 472 B per call for
`Parallel, five pending`, against 392 B in the gate. The gates stay the figures of record, because
they measure the call itself with handlers that never complete.

## Allocation notes

- **Parallel mode:** Handlers that complete synchronously and successfully are consumed in place, so when all of them do, nothing is rented and `Task.WhenAll` is never called: zero allocations. Otherwise the handlers that did not succeed on the spot go into a `Task[]` rented from `ArrayPool<Task>.Shared`, awaited with the `ReadOnlySpan<Task>` overload of `Task.WhenAll`, and the array is returned.
- **Sequential mode:** No array rented. While handlers complete synchronously the loop runs in place and allocates nothing; the last handler's `ValueTask` is returned as it is.
- **Empty handler list:** `InvokeAsync` returns `default(ValueTask)` with no state machine and no allocation.
- **NaiveAsync baseline:** `GetInvocationList()` allocates a new `object[]` per call; `new Task[n]` allocates per call — both are unavoidable with the multicast delegate approach.
