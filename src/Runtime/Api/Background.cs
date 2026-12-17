using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Mgs.ModApi;

public sealed partial class Context
{
    public bool Background<T>(Func<CancellationToken, Task<T>> work, Action<T> apply,
        int timeoutMs = 10000)
    {
        if (!Ready) throw new InvalidOperationException("Queue tasks during play");
        if (work == null || apply == null) throw new ArgumentNullException();
        if (timeoutMs < 10 || timeoutMs > 120000) throw new ArgumentOutOfRangeException();
        return runtime.Enqueue(this, work, apply, timeoutMs);
    }
}

public sealed partial class Runtime
{
    readonly ConcurrentQueue<Action> completed = new();
    CancellationTokenSource session = new();
    int pending;
    public int Pending => Volatile.Read(ref pending);

    internal bool Enqueue<T>(Context owner, Func<CancellationToken, Task<T>> work,
        Action<T> apply, int timeout, Action<Exception> failed = null)
    {
        if (Interlocked.Increment(ref pending) > 8)
        {
            Interlocked.Decrement(ref pending);
            return false;
        }
        var generation = session.Token;
        var source = CancellationTokenSource.CreateLinkedTokenSource(generation);
        source.CancelAfter(timeout);
        Task.Run(async () =>
        {
            Action result;
            try
            {
                source.Token.ThrowIfCancellationRequested();
                var task = work(source.Token);
                if (!task.IsCompleted)
                {
                    var stop = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    using var registration = source.Token.Register(() => stop.TrySetResult(true));
                    if (await Task.WhenAny(task, stop.Task).ConfigureAwait(false) != task)
                    {
                        _ = task.ContinueWith(t => { _ = t.Exception; },
                            CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
                        source.Token.ThrowIfCancellationRequested();
                    }
                }
                var value = await task.ConfigureAwait(false);
                source.Token.ThrowIfCancellationRequested();
                result = () => apply(value);
            }
            catch (Exception ex)
            {
                result = () =>
                {
                    if (failed != null) failed(ex);
                    else log($"TASK_FAILED mod={owner.Id} error={ex.GetType().Name}");
                };
            }
            finally { source.Dispose(); }
            completed.Enqueue(() =>
            {
                Interlocked.Decrement(ref pending);
                if (!generation.IsCancellationRequested) Try(result);
            });
        });
        return true;
    }

    public void Pump()
    {
        for (int i = 0; i < 4 && completed.TryDequeue(out var callback); i++) callback();
    }

    void ResetTasks()
    {
        var old = session;
        session = new CancellationTokenSource();
        Try(old.Cancel);
        old.Dispose();
    }
}
