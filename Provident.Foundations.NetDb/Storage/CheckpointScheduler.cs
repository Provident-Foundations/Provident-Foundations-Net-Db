namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Runs an action, such as a checkpoint, at a fixed interval on a thread-pool thread.
/// </summary>
/// <param name="tick">The action; it must handle its own failures.</param>
internal sealed class CheckpointScheduler(Action tick) : IDisposable
{
    private readonly Timer _timer = new(_ => tick());

    private TimeSpan _interval;

    /// <summary>
    /// The time between runs; zero or less for never. Changing it restarts the wait.
    /// </summary>
    public TimeSpan Interval
    {
        get => _interval;
        set
        {
            _interval = value;
            TimeSpan period = value > TimeSpan.Zero ? value : Timeout.InfiniteTimeSpan;
            _timer.Change(period, period);
        }
    }

    /// <summary>
    /// Stops the runs, waiting for one under way to finish.
    /// </summary>
    public void Dispose()
    {
        using ManualResetEvent stopped = new ManualResetEvent(false);
        if (_timer.Dispose(stopped))
        {
            stopped.WaitOne();
        }
    }
}
