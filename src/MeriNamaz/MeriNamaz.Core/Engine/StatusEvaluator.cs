namespace MeriNamaz.Core.Engine;

/// <summary>
/// The status of one prayer on one prayer day (PRD, "Prayer statuses and colours"): status depends
/// on when the person prayed, not when they tapped, and Missed applies on its own once the window ends.
/// </summary>
public static class StatusEvaluator
{
    /// <summary>
    /// <list type="number">
    /// <item>An excused day: <see cref="PrayerStatus.Excused"/> for all five, whatever was recorded.</item>
    /// <item>A record: its status (<see cref="PrayerStatus.OnTime"/> or <see cref="PrayerStatus.Qaza"/>).</item>
    /// <item>Before the window: <see cref="PrayerStatus.Upcoming"/>.</item>
    /// <item>Inside it: <see cref="PrayerStatus.Current"/>.</item>
    /// <item>After it: <see cref="PrayerStatus.Missed"/>.</item>
    /// </list>
    /// </summary>
    /// <param name="recorded">The stored record, if any: only OnTime or Qaza.</param>
    /// <exception cref="ArgumentException"><paramref name="recorded"/> is not OnTime or Qaza.</exception>
    public static PrayerStatus Evaluate(Prayer prayer, PrayerStatus? recorded, bool isExcused, DayWindows windows, DateTimeOffset now)
    {
        if (recorded is not (null or PrayerStatus.OnTime or PrayerStatus.Qaza))
            throw new ArgumentException($"A record is OnTime or Qaza, not {recorded}.", nameof(recorded));

        if (isExcused)
            return PrayerStatus.Excused;
        if (recorded is { } status)
            return status;

        var window = windows[prayer];
        if (now < window.Start)
            return PrayerStatus.Upcoming;
        return window.Contains(now) ? PrayerStatus.Current : PrayerStatus.Missed;
    }
}
