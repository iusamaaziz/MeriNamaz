using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Notifications;

/// <summary>
/// Plans the "prayer ending soon" notifications of one prayer day (NTF-3): 20 minutes before each
/// unrecorded prayer's window ends. Pure: the clock, records and settings come in as arguments.
/// <para>
/// Asr counts down to the start of its makrooh last 15 minutes instead (decision 8), so it fires at
/// sunset − 35 minutes. Isha's window ends at Islamic midnight, so its notification (about 22:55 in
/// December) still belongs to the prayer day that began at Fajr.
/// </para>
/// </summary>
public static class EndingSoonPlanner
{
    /// <summary>
    /// A notification whose fire time has passed (the phone was off, or the app was just installed) is
    /// still posted at once while at least this long is left; with less, it is skipped.
    /// </summary>
    public static readonly TimeSpan LateFireMinimum = TimeSpan.FromMinutes(5);

    /// <summary>The key of a prayer's "ending soon" notification, e.g. <c>ending:asr</c>.</summary>
    public static string KeyFor(Prayer prayer) => "ending:" + prayer.ToString().ToLowerInvariant();

    /// <summary>
    /// The notifications still to post for the prayer day of <paramref name="windows"/>, earliest first.
    /// Nothing before onboarding, with the switch off, on a woman's excused day, for a recorded prayer,
    /// or for one already in <paramref name="sent"/>.
    /// </summary>
    /// <param name="windows">The windows of the current prayer day (<see cref="DayWindows.At"/> of now).</param>
    /// <param name="records">That prayer day's records.</param>
    /// <param name="isExcused">Whether the day is marked excused (only counts for a woman's profile).</param>
    /// <param name="profile">The profile, or null before onboarding.</param>
    /// <param name="settings">The person's switches.</param>
    /// <param name="now">The current instant.</param>
    /// <param name="sent">The sent log covering this prayer day, so a notification is never posted twice.</param>
    public static IReadOnlyList<PlannedNotification> Plan(
        DayWindows windows,
        IReadOnlyCollection<PrayerRecord> records,
        bool isExcused,
        Profile? profile,
        NotificationSettings settings,
        DateTimeOffset now,
        IReadOnlyCollection<SentNotification>? sent = null)
    {
        if (profile is null || !settings.EndingSoon || CountsAsExcused(isExcused, profile))
            return [];

        var date = windows.Day.Date;
        var plan = new List<PlannedNotification>(5);
        foreach (var prayer in Enum.GetValues<Prayer>())
        {
            if (records.Any(r => r.Prayer == prayer))
                continue;
            var key = KeyFor(prayer);
            if (sent?.Any(s => s.Kind == NotificationKind.EndingSoon && s.PrayerDay == date && s.Key == key) == true)
                continue;

            var window = windows[prayer];
            var countdownTo = CountdownTo(windows, prayer);
            var fireAt = countdownTo - NotificationSettings.EndingSoonLead;
            if (fireAt < window.Start)
                fireAt = window.Start;

            if (now >= fireAt)
            {
                if (countdownTo - now < LateFireMinimum)
                    continue;
                fireAt = now;
            }

            plan.Add(new PlannedNotification(NotificationKind.EndingSoon, key, date, fireAt, window.End)
            {
                Prayer = prayer,
                CountdownTo = countdownTo,
            });
        }

        plan.Sort((a, b) => a.FireAt.CompareTo(b.FireAt));
        return plan;
    }

    /// <summary>
    /// The last check, when the alarm fires: a record may have come in since it was booked, the day
    /// may have been marked excused, or the alarm may have fired too late to be useful.
    /// </summary>
    public static bool ShouldPost(
        PlannedNotification planned,
        IReadOnlyCollection<PrayerRecord> records,
        bool isExcused,
        Profile? profile,
        NotificationSettings settings,
        DateTimeOffset now)
    {
        if (planned.Kind != NotificationKind.EndingSoon || planned.Prayer is not { } prayer || planned.CountdownTo is not { } countdownTo)
            return false;
        if (profile is null || !settings.EndingSoon || CountsAsExcused(isExcused, profile))
            return false;
        if (records.Any(r => r.PrayerDay == planned.PrayerDay && r.Prayer == prayer))
            return false;
        return countdownTo - now >= LateFireMinimum;
    }

    /// <summary>What the title counts down to: the window's end, or for Asr the start of its makrooh tail.</summary>
    public static DateTimeOffset CountdownTo(DayWindows windows, Prayer prayer) =>
        prayer == Prayer.Asr ? windows.EndOfAsrMakrooh.Start : windows[prayer].End;

    /// <summary>Excused days are a woman's only (PRD); a man's profile ignores an excused date.</summary>
    private static bool CountsAsExcused(bool isExcused, Profile profile) => isExcused && profile.Gender == Gender.Female;
}
