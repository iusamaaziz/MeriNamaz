namespace MeriNamaz.Core;

/// <summary>
/// Pakistan Standard Time, a fixed UTC+05:00. Pakistan has no daylight saving, so a constant
/// offset is exact, and it deliberately ignores the phone's time zone setting: a phone set to
/// the wrong zone (or a test machine anywhere) still sees Okara's prayer times in Okara time.
/// Never use <see cref="TimeZoneInfo.Local"/> or <see cref="DateTime.Now"/> in Core.
/// </summary>
public static class PakistanTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(5);

    /// <summary>The same instant, expressed in Pakistan local time (+05:00).</summary>
    public static DateTimeOffset ToLocal(DateTimeOffset instant) => instant.ToOffset(Offset);

    /// <summary>A Pakistan wall-clock date and time as an instant.</summary>
    public static DateTimeOffset At(DateOnly date, TimeOnly time) =>
        new(date.ToDateTime(time, DateTimeKind.Unspecified), Offset);

    /// <summary>The current time in Pakistan, from the given clock.</summary>
    public static DateTimeOffset LocalNow(this IClock clock) => ToLocal(clock.UtcNow);
}
