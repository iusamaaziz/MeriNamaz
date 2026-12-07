namespace MeriNamaz.Core;

/// <summary>
/// When the widgets must next be redrawn (TASKS.md WID-1): at the next whole minute, when the
/// countdown changes, or at <see cref="DayView.NextRefreshAt"/> (a window or makrooh period
/// starts or ends, Islamic midnight, Fajr), whichever comes first.
/// <para>
/// The answer is a delay from <see cref="DayView.AsOf"/>, not an instant, because the service's
/// clock may be shifted (the debug scenarios run it hours away from real time) while the alarm
/// is booked on the phone's real clock. The app books the alarm at "real now + delay".
/// </para>
/// </summary>
public static class WidgetRefresh
{
    /// <summary>The delay from <paramref name="view"/>'s <see cref="DayView.AsOf"/> until the next redraw; always more than zero and at most one minute.</summary>
    public static TimeSpan DelayAfter(DayView view)
    {
        var now = view.AsOf;
        var nextMinute = NextWholeMinute(now);
        var next = view.NextRefreshAt is { } at && at > now && at < nextMinute ? at : nextMinute;
        return next - now;
    }

    /// <summary>
    /// The first whole minute strictly after <paramref name="now"/>. Prayer times are whole minutes,
    /// so this is when every countdown ("… منٹ") changes. Pakistan's offset is whole hours, so
    /// minutes line up in UTC and in Okara time alike.
    /// </summary>
    public static DateTimeOffset NextWholeMinute(DateTimeOffset now)
    {
        var minute = TimeSpan.TicksPerMinute;
        var ticks = (now.UtcTicks / minute + 1) * minute;
        return new DateTimeOffset(ticks, TimeSpan.Zero).ToOffset(now.Offset);
    }
}
