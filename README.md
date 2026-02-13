# Multithreading Guide (for the `MultiThreading` project)

This document explains the code in `MultiThreading/Program.cs`, describes core multithreading concepts, and provides concise, runnable code snippets and recommended practices. It's intended for learning and as a reference while exploring the sample project.

Notes:
- Project target: .NET 8, C# 12
- Many examples use `Thread`, `ThreadPool`, synchronization primitives, and other low-level constructs. In modern .NET code prefer `Task`/`async`/`await` and higher-level concurrent collections when appropriate, but `Thread` and synchronization primitives are still useful to learn fundamentals.

---

## Table of contents

1. Thread basics
2. Thread properties (example: `ThreadExample0`)
3. Starting a thread and parameter passing
4. Join and IsAlive
5. ThreadPool example (example: `ThreadExample4`)
6. Race conditions and synchronization (example: `ThreadExample2`)
   - `Interlocked`
   - `lock`
   - `Monitor` (Enter/TryEnter/Exit)
7. Deadlocks and avoidance (example: `ThreadExample3`)
8. Thread-safety primitives overview
9. Cancellation and cooperative cancellation
10. When to use `Thread` vs `Task` and ThreadPool
11. Best practices and debugging tips

---

## 1) Thread basics

A `Thread` represents an OS (or runtime) thread of execution. You create it, give it a delegate to run, and start it. Example:

```csharp
var t = new Thread(() => Console.WriteLine("Hello from thread"));
t.Start();
```

Important: pass a delegate (e.g., a lambda or `ThreadStart`), do not call the method directly when constructing the `Thread`. Wrong: `new Thread(MethodX(1))` — this calls `MethodX` immediately and passes its result. Correct: `new Thread(() => MethodX(1))`.

---

## 2) Thread properties (`ThreadExample0`)

Common properties:
- `Name` — optional identifier; only set once.
- `IsAlive` — whether the thread has been started and not finished.
- `Priority` — scheduling hint (usually avoid changing unless necessary).
- `IsBackground` — background threads don't prevent process exit; foreground threads do.

Example (from `ThreadExample0`):

```csharp
Thread t0 = Thread.CurrentThread;
t0.Name = "Main t";
var isAlive = t0.IsAlive;
t0.Priority = ThreadPriority.Normal;
Console.WriteLine(t0.Name);
Console.WriteLine(Thread.CurrentThread.Name);
Console.WriteLine(isAlive);
```

---

## 3) Starting a thread and parameter passing (`ThreadExample1`)

Use lambdas to provide parameters:

```csharp
void MethodX(int threadNumber) { /* work */ }

Thread t1 = new Thread(() => MethodX(1)) { Name = "t1" };

// start
t1.Start();
```

If you need to pass a single object parameter you can use `ParameterizedThreadStart`, but lambdas are more flexible.

---

## 4) Join and IsAlive

- `t.Join()` blocks the calling thread until `t` finishes.
- `t.Join(milliseconds)` waits with a timeout.
- `t.IsAlive` returns `true` while the thread is running.

Use `Join` when the main thread must wait for completion, but avoid blocking in UI threads.

---

## 5) ThreadPool example (`ThreadExample4`)

Thread pool threads are shared workers managed by the runtime. Use them for many short-lived background tasks.

```csharp
void MethodX(int threadNumber) { /* work */ }
ThreadPool.QueueUserWorkItem(_ => MethodX(1));
ThreadPool.QueueUserWorkItem(_ => MethodX(2));
```

ThreadPool threads are background threads (won't keep process alive). Prefer `Task.Run` for modern code: `Task.Run(() => MethodX(1));`.

---

## 6) Race conditions and synchronization (`ThreadExample2`)

When multiple threads access a shared variable without synchronization, results are unpredictable. Example problem: incrementing a counter.

Three common solutions shown in the sample:

1) Interlocked (fast, atomic operations for simple shared primitives):

```csharp
int sumX = 0;
Interlocked.Increment(ref sumX);
```

2) lock (Monitor.Enter/Exit wrapper) — general-purpose mutual exclusion:

```csharp
object _lock = new object();
lock (_lock) {
    sumX++;
}
```

3) Monitor (manual control, supports TryEnter with timeout):

```csharp
Monitor.Enter(_lock);
try { sumX++; }
finally { Monitor.Exit(_lock); }

// or try-enter with timeout
if (Monitor.TryEnter(_lock, TimeSpan.FromSeconds(1))) {
    try { /* protected */ }
    finally { Monitor.Exit(_lock); }
}
```

Benchmarking note: Interlocked is typically faster for single-field atomic updates, while `lock` is more flexible for protecting complex operations involving multiple resources.

---

## 7) Deadlocks and avoidance (`ThreadExample3`)

Deadlock can happen when two or more threads each wait for locks held by the other. Typical example:

- Thread A locks `lock1`, then tries to lock `lock2`.
- Thread B locks `lock2`, then tries to lock `lock1`.

Avoidance strategies:
- Always acquire locks in a consistent global order.
- Use `Monitor.TryEnter` with timeout and a fallback.
- Keep lock scopes small and avoid blocking operations while holding locks.

Example of ordering to avoid deadlock:

```csharp
// Both methods lock _lock1 then _lock2
lock (_lock1) {
  // ...
  lock (_lock2) { /* ... */ }
}
```

Or use `TryEnter` with timeout to detect failure and back off.

---

## 8) Thread-safety primitives overview

- `lock` (C# sugar for `Monitor.Enter/Exit`) — mutual exclusion for critical sections.
- `Monitor.TryEnter` — enter with timeout.
- `Interlocked` — atomic operations (Increment, Decrement, CompareExchange, Exchange).
- `Mutex` — cross-process lock (slower), used when synchronization across processes is required.
- `Semaphore` / `SemaphoreSlim` — limit the number of concurrent callers.
- `AutoResetEvent` / `ManualResetEvent` / `EventWaitHandle` — signaling between threads.
- `CountdownEvent` — wait for N operations to complete.
- `Barrier` — synchronize multiple participants at a barrier.
- `ConcurrentQueue<T>`, `ConcurrentDictionary<TKey,TValue>` — lock-free thread-safe collections.

Most applications benefit from higher-level constructs (TPL, concurrent collections) instead of raw `Thread`/`Monitor` usage.

---

## 9) Cancellation and cooperative cancellation

`Thread` itself has no built-in cancellation token. Cooperative cancellation patterns:

- Use a `volatile bool` or `CancellationTokenSource` with shared flag and check inside the loop.
- Prefer `Task`/`Task.Run` which supports `CancellationToken` more directly.

Example cooperative cancellation with `CancellationToken` and `Task`:

```csharp
var cts = new CancellationTokenSource();
var token = cts.Token;
var task = Task.Run(() => {
    while (!token.IsCancellationRequested) {
        // work
    }
}, token);

// request cancellation
cts.Cancel();
await task; // or task.Wait();
```

If you must use `Thread`, pass a reference to a cancellation token or flag and check it periodically.

---

## 10) When to use `Thread` vs `Task` and ThreadPool

- Use `Task`/`async`/`await` for IO-bound and high-level concurrency; it's easier and integrates with the runtime and `SynchronizationContext`.
- Use `Thread` for low-level learning, long-running threads with dedicated lifetime, or when you need explicit control over thread identity and priority.
- Use `ThreadPool` (or `Task.Run`) for short-lived background operations.

---

## 11) Best practices and debugging tips

- Prefer `Task` & TPL and concurrent collections over raw threads for production code.
- Keep critical sections (locks) as short as possible.
- Avoid blocking operations (e.g., long sleeps, IO) while holding locks.
- Use consistent lock ordering to prevent deadlocks.
- Use `Interlocked` for simple atomic operations (counters, flags).
- For complex coordination, use higher-level primitives like `SemaphoreSlim`, `CountdownEvent`, `Channels`, or `BlockingCollection<T>` for producer/consumer patterns.
- Use tooling: Visual Studio debugger's Threads window, parallel stacks, and concurrency visualizers help diagnose deadlocks and thread issues.

---

## Quick corrected examples from `Program.cs`

Correct thread creation with parameter:

```csharp
Thread t1 = new Thread(() => MethodX(1)) { Name = "t1" };
```

Use `Task` instead of `ThreadPool.QueueUserWorkItem` in modern code:

```csharp
Task.Run(() => MethodX(1));
```

Atomic increment using `Interlocked`:

```csharp
int sumX = 0;
Interlocked.Increment(ref sumX);
```

Lock example:

```csharp
object _lock = new object();
lock (_lock) {
    // protected
}
```

Monitor.TryEnter usage:

```csharp
if (Monitor.TryEnter(_lock, TimeSpan.FromSeconds(2))) {
    try { /* protected */ }
    finally { Monitor.Exit(_lock); }
} else {
    // failed to acquire lock
}
```

---

## Further reading

- Microsoft docs: Threads, Tasks, ThreadPool, Synchronization primitives
- Stephen Toub's articles on threading and parallelism
- "Concurrency in C# Cookbook" and "CLR via C#" for deeper understanding

---

If you want, I can also:
- Extract each example into separate unit-testable methods or small console samples
- Add Task-based equivalents for each example
- Add diagrams for lock order and deadlock scenarios

