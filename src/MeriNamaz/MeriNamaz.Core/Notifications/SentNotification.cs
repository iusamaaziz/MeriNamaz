namespace MeriNamaz.Core.Notifications;

/// <summary>The kinds of notification (M10, M11). Stored as a number, so never renumber.</summary>
public enum NotificationKind
{
    /// <summary>"Prayer ending soon", channel <c>prayer_ending</c>.</summary>
    EndingSoon = 0,

    /// <summary>A gentle reminder from the rules engine, channel <c>gentle_reminders</c>.</summary>
    Gentle = 1,

    /// <summary>The nightly bedtime notification (M11), channel <c>bedtime</c>. Not counted in the gentle cap.</summary>
    Bedtime = 2,
}

/// <summary>
/// One posted notification, in the sent log that the reminder rules' caps and cooldowns read (NTF-4).
/// </summary>
/// <param name="Kind">Which kind was posted.</param>
/// <param name="Key">
/// A stable key for what was posted, chosen by its planner: for example <c>ending:asr</c>, or a rule
/// id like <c>r3:7</c>. The same key on the same prayer day means the same notification.
/// </param>
/// <param name="PrayerDay">The prayer day (by its Fajr's date) the notification belongs to.</param>
/// <param name="SentAt">When it was posted, as an instant.</param>
public sealed record SentNotification(NotificationKind Kind, string Key, DateOnly PrayerDay, DateTimeOffset SentAt);
