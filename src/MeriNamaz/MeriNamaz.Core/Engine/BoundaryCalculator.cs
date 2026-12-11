namespace MeriNamaz.Core.Engine;

/// <summary>
/// The next instant the screens' and widgets' state changes, other than the countdown ticking
/// down: a window or makrooh period starts or ends, the gap starts, Islamic midnight, or the next
/// Fajr. It feeds <see cref="DayView.NextRefreshAt"/>; WIRE-2 books the widget alarm on it.
/// </summary>
public sealed class BoundaryCalculator(PrayerTimeCalculator? calculator = null)
{
    private readonly PrayerTimeCalculator _calculator = calculator ?? PrayerTimeCalculator.Default;

    /// <summary>The first boundary strictly after <paramref name="now"/>.</summary>
    public DateTimeOffset Next(DateTimeOffset now) => Next(DayWindows.At(now, _calculator), now);

    /// <summary>The first boundary of <paramref name="windows"/>' prayer day strictly after <paramref name="now"/>; its end (the next Fajr) at the latest.</summary>
    public static DateTimeOffset Next(DayWindows windows, DateTimeOffset now) =>
        Boundaries(windows).Where(b => b > now).DefaultIfEmpty(windows.Day.End).Min();

    /// <summary>Every instant the state can change within a prayer day, in order.</summary>
    public static IEnumerable<DateTimeOffset> Boundaries(DayWindows windows) =>
        windows.Segments.Select(s => s.Window.Start)
            .Append(windows.EndOfAsrMakrooh.Start)
            .Append(windows.Day.End)
            .Order();
}
