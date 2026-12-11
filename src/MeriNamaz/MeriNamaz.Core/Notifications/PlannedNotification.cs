namespace MeriNamaz.Core.Notifications;

/// <summary>
/// One notification a planner wants posted (NTF-3, NTF-4): what the scheduler books an alarm for.
/// Like a queued message with a send time and a time-to-live.
/// </summary>
/// <param name="Kind">Which kind, and so which channel.</param>
/// <param name="Key">Stable key: the same key on the same prayer day is the same notification (and one notification id).</param>
/// <param name="PrayerDay">The prayer day it belongs to.</param>
/// <param name="FireAt">When to post it.</param>
/// <param name="ExpiresAt">When it stops being true and removes itself (<c>SetTimeoutAfter</c>).</param>
public sealed record PlannedNotification(
    NotificationKind Kind,
    string Key,
    DateOnly PrayerDay,
    DateTimeOffset FireAt,
    DateTimeOffset ExpiresAt)
{
    /// <summary>For "ending soon": the prayer whose window is ending.</summary>
    public Prayer? Prayer { get; init; }

    /// <summary>
    /// For "ending soon": the instant the title counts down to: the window's end, or for Asr the start
    /// of its makrooh last 15 minutes (decision 8).
    /// </summary>
    public DateTimeOffset? CountdownTo { get; init; }

    /// <summary>For a gentle reminder: the rule that chose it and what its text is built from.</summary>
    public Reminders.ReminderDetail? Reminder { get; init; }

    /// <summary>For bedtime: the night's numbers, and a folded-in gentle reminder if any (M11).</summary>
    public BedtimeNight? Bedtime { get; init; }
}
