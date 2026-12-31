namespace TTS.ServerManager.Tests;

/// <summary>A delay ends at once, and the clock then shows that it passed.</summary>
internal sealed class InstantTime : TimeProvider
{
    private long _ticks;

    /// <summary>Called for each delay, so that a test can change something between two checks.</summary>
    public Action<int> OnDelay { get; set; } = _ => { };

    private int _delays;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _ticks;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _ticks += dueTime.Ticks;
        _delays++;
        OnDelay(_delays);
        return System.CreateTimer(callback, state, TimeSpan.Zero, period);
    }
}
