using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Notifications;

/// <summary>
/// The night's numbers behind a bedtime notification (M11, SLP-2).
/// </summary>
/// <param name="At">Bedtime: when the notification fires.</param>
/// <param name="WakeAt">Next Fajr start + the wake offset.</param>
/// <param name="IsShortNight">The sleep target doesn't fit after Isha + 30 min (decision 18).</param>
/// <param name="SleepPossible">
/// The sleep the night allows: the target, or on a short night wake − bedtime − 15 min (exact; the text
/// rounds it down to the half hour with <see cref="BedtimePlanner.RoundDownToHalfHour"/>).
/// </param>
public sealed record BedtimeNight(DateTimeOffset At, DateTimeOffset WakeAt, bool IsShortNight, TimeSpan SleepPossible)
{
    /// <summary>
    /// A gentle reminder that was due within 30 minutes before bedtime and goes out as one extra line of
    /// the bedtime text instead of on its own (decision 19). It is logged as that day's gentle reminder.
    /// </summary>
    public PlannedNotification? Folded { get; init; }
}

/// <summary>
/// Plans the nightly bedtime notification (M11, SLP-2, decisions 17–19): "if you sleep now, you'll get
/// your sleep before Fajr". Pure, like <see cref="EndingSoonPlanner"/>: the clock and the stored state
/// come in as arguments.
/// <para>
/// <b>Bedtime = max(Isha start + 30 min, next Fajr + wake offset − sleep target − 15 min)</b>; the
/// 15 minutes is time to fall asleep. When the second term is earlier, the night is short: it fires at
/// Isha + 30 and says how much sleep is possible. Bedtime ignores the quiet hours and doesn't count
/// toward the one-a-day gentle reminder cap (it is its own <see cref="NotificationKind"/>).
/// </para>
/// </summary>
public static class BedtimePlanner
{
    /// <summary>The key of the bedtime notification in the sent log: one per prayer day.</summary>
    public const string Key = "bedtime";

    /// <summary>Bedtime is never earlier than this after Isha starts.</summary>
    public static readonly TimeSpan AfterIsha = TimeSpan.FromMinutes(30);

    /// <summary>Time allowed to fall asleep.</summary>
    public static readonly TimeSpan FallingAsleep = TimeSpan.FromMinutes(15);

    /// <summary>A gentle reminder due this long or less before bedtime is folded into it (decision 19).</summary>
    public static readonly TimeSpan FoldWindow = TimeSpan.FromMinutes(30);

    /// <summary>
    /// A bedtime whose minute has passed (the phone was off, or the app was opened late) is still posted
    /// at once for this long; later, saying "sleep now" would no longer mean the night's numbers.
    /// </summary>
    public static readonly TimeSpan LateFireLimit = TimeSpan.FromMinutes(30);

    /// <summary>The night after the prayer day of <paramref name="windows"/>, for these settings.</summary>
    public static BedtimeNight Night(DayWindows windows, NotificationSettings settings)
    {
        var earliest = windows.Isha.Start + AfterIsha;
        var wake = windows.Day.NextFajr + settings.WakeOffset;
        var ideal = wake - settings.SleepTarget - FallingAsleep;
        return ideal >= earliest
            ? new BedtimeNight(ideal, wake, false, settings.SleepTarget)
            : new BedtimeNight(earliest, wake, true, wake - earliest - FallingAsleep);
    }

    /// <summary>
    /// Tonight's bedtime notification, or null: before onboarding, with the switch off, on a woman's
    /// excused day, once it was sent, or once its minute is more than <see cref="LateFireLimit"/> past.
    /// </summary>
    /// <param name="windows">The windows of the current prayer day (<see cref="DayWindows.At"/> of now).</param>
    /// <param name="isExcused">Whether the day is marked excused (only counts for a woman's profile).</param>
    /// <param name="profile">The profile, or null before onboarding.</param>
    /// <param name="settings">The person's settings.</param>
    /// <param name="now">The current instant.</param>
    /// <param name="sent">The sent log covering this prayer day.</param>
    public static PlannedNotification? Plan(
        DayWindows windows,
        bool isExcused,
        Profile? profile,
        NotificationSettings settings,
        DateTimeOffset now,
        IReadOnlyCollection<SentNotification>? sent = null)
    {
        if (!IsOn(isExcused, profile, settings) || WasSent(windows.Day.Date, sent))
            return null;

        var night = Night(windows, settings);
        var fireAt = night.At;
        if (now > fireAt)
        {
            if (now - fireAt > LateFireLimit)
                return null;
            fireAt = now;
        }

        return new PlannedNotification(NotificationKind.Bedtime, Key, windows.Day.Date, fireAt, windows.Day.NextFajr)
        {
            Bedtime = night,
        };
    }

    /// <summary>
    /// Folds a gentle reminder due within <see cref="FoldWindow"/> before bedtime (or at the same minute)
    /// into the bedtime notification (decision 19). Returns what to book: the bedtime, carrying the
    /// reminder in <see cref="BedtimeNight.Folded"/>, and no separate reminder; otherwise both unchanged.
    /// </summary>
    public static (PlannedNotification? Bedtime, PlannedNotification? Gentle) Fold(PlannedNotification? bedtime, PlannedNotification? gentle)
    {
        if (bedtime?.Bedtime is not { } night || gentle is not { Kind: NotificationKind.Gentle })
            return (bedtime, gentle);
        // Measured from when bedtime actually goes out: a late bedtime fires "now", and so does a reminder whose slot has passed.
        var at = bedtime.FireAt > night.At ? bedtime.FireAt : night.At;
        if (gentle.PrayerDay != bedtime.PrayerDay || gentle.FireAt > at || at - gentle.FireAt > FoldWindow)
            return (bedtime, gentle);
        return (bedtime with { Bedtime = night with { Folded = gentle } }, null);
    }

    /// <summary>
    /// The last check, when the alarm fires: the switch, the profile, an excused day marked since, a
    /// bedtime already sent, or an alarm that fired too late.
    /// </summary>
    public static bool ShouldPost(
        PlannedNotification planned,
        bool isExcused,
        Profile? profile,
        NotificationSettings settings,
        DateTimeOffset now,
        IReadOnlyCollection<SentNotification>? sent = null)
    {
        if (planned.Kind != NotificationKind.Bedtime || planned.Bedtime is not { } night)
            return false;
        if (!IsOn(isExcused, profile, settings) || WasSent(planned.PrayerDay, sent))
            return false;
        return now - night.At <= LateFireLimit && now < planned.ExpiresAt;
    }

    /// <summary>Sleep rounded down to the half hour, as the text says it ("6 گھنٹے", "ساڑھے 6 گھنٹے").</summary>
    public static TimeSpan RoundDownToHalfHour(TimeSpan sleep) =>
        sleep <= TimeSpan.Zero ? TimeSpan.Zero : TimeSpan.FromMinutes(Math.Floor(sleep.TotalMinutes / 30) * 30);

    private static bool IsOn(bool isExcused, Profile? profile, NotificationSettings settings) =>
        profile is not null && settings.Bedtime && !(isExcused && profile.Gender == Gender.Female);

    private static bool WasSent(DateOnly day, IReadOnlyCollection<SentNotification>? sent) =>
        sent?.Any(s => s.Kind == NotificationKind.Bedtime && s.PrayerDay == day) == true;
}
