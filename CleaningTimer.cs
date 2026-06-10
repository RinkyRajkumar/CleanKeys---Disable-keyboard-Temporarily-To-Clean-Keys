namespace CleanKeys;

/// <summary>
/// Provides a non-blocking countdown driven by the WinForms message loop.
/// </summary>
internal sealed class CleaningTimer : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer;
    private DateTimeOffset? _endTime;
    private bool _isDisposed;

    public CleaningTimer()
    {
        _timer = new System.Windows.Forms.Timer
        {
            Interval = 100
        };
        _timer.Tick += HandleTimerTick;
    }

    /// <summary>
    /// Raised as the displayed remaining time should be refreshed.
    /// </summary>
    public event EventHandler? Tick;

    /// <summary>
    /// Raised once when the active countdown reaches zero.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Gets the time left in the active countdown, or zero when stopped.
    /// </summary>
    public TimeSpan RemainingTime
    {
        get
        {
            if (_endTime is not { } endTime)
            {
                return TimeSpan.Zero;
            }

            TimeSpan remaining = endTime - DateTimeOffset.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Starts or restarts the countdown with the supplied duration.
    /// </summary>
    /// <param name="duration">A positive cleaning-mode duration.</param>
    public void Start(TimeSpan duration)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");
        }

        _endTime = DateTimeOffset.UtcNow.Add(duration);
        _timer.Start();
        Tick?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Stops the countdown. Repeated calls are safe.
    /// </summary>
    public void Stop()
    {
        _timer.Stop();
        _endTime = null;
    }

    /// <summary>
    /// Stops and disposes the underlying WinForms timer.
    /// </summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        Stop();
        _timer.Tick -= HandleTimerTick;
        _timer.Dispose();
        _isDisposed = true;
    }

    private void HandleTimerTick(object? sender, EventArgs e)
    {
        if (_endTime is null)
        {
            return;
        }

        Tick?.Invoke(this, EventArgs.Empty);

        if (RemainingTime > TimeSpan.Zero)
        {
            return;
        }

        _timer.Stop();
        _endTime = null;
        Completed?.Invoke(this, EventArgs.Empty);
    }
}
