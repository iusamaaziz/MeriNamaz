namespace MeriNamaz.Core;

/// <summary>
/// The only source of "now" in Core. Everything that depends on the time takes an
/// <see cref="IClock"/> (or an instant) as input, so the engine stays pure and testable,
/// and the debug build can move a fake clock to show any prayer state.
/// </summary>
public interface IClock
{
    /// <summary>The current instant, with a zero offset. Use <see cref="PakistanTime.LocalNow"/> for Okara time.</summary>
    DateTimeOffset UtcNow { get; }
}

/// <summary>The real clock, for the app.</summary>
public sealed class SystemClock : IClock
{
    public static readonly SystemClock Instance = new();

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

/// <summary>
/// A clock that only moves when told to, for tests and for the debug scenarios
/// (UI-2's fake service and UI-3's <c>--es advance 10m</c>).
/// </summary>
public sealed class FakeClock(DateTimeOffset start) : IClock
{
    private DateTimeOffset _now = start.ToUniversalTime();

    public DateTimeOffset UtcNow => _now;

    /// <summary>Moves the clock forward (or back, with a negative span).</summary>
    public void Advance(TimeSpan by) => _now = _now.Add(by);

    /// <summary>Jumps the clock to an instant.</summary>
    public void Set(DateTimeOffset instant) => _now = instant.ToUniversalTime();
}

/// <summary>
/// A clock that runs at real speed but can be moved: "now" is the source clock plus an offset.
/// The debug scenarios use it so a countdown set to 15:51 keeps ticking on the device
/// (UI-2, UI-3's <c>--es advance 10m</c>, and WIRE-3's <c>--es now</c>). Over a
/// <see cref="FakeClock"/> in tests it is fully deterministic.
/// </summary>
public sealed class ShiftedClock(IClock source) : IClock
{
    private long _offsetTicks;

    public DateTimeOffset UtcNow => source.UtcNow.AddTicks(Interlocked.Read(ref _offsetTicks));

    /// <summary>How far this clock is from the source clock.</summary>
    public TimeSpan Offset => TimeSpan.FromTicks(Interlocked.Read(ref _offsetTicks));

    /// <summary>Makes "now" this instant; the clock keeps running from there.</summary>
    public void Set(DateTimeOffset instant) =>
        Interlocked.Exchange(ref _offsetTicks, (instant - source.UtcNow).Ticks);

    /// <summary>Moves "now" forward (or back, with a negative span).</summary>
    public void Advance(TimeSpan by) => Interlocked.Add(ref _offsetTicks, by.Ticks);

    /// <summary>Goes back to the source clock's time.</summary>
    public void Reset() => Interlocked.Exchange(ref _offsetTicks, 0);
}
