namespace MeriNamaz.Core.Notifications;

/// <summary>
/// The person's two notification switches (M10, decision 15), stored with <see cref="INotificationStore"/>.
/// Both are on by default. Everything else about notifications is fixed by the plan, not a setting:
/// the 20-minute lead and the quiet hours live here as constants.
/// </summary>
/// <param name="EndingSoon">"نماز کا وقت ختم ہونے سے پہلے": 20 minutes before an unrecorded prayer's window ends.</param>
/// <param name="GentleReminders">"یاد دہانیاں": at most one gentle reminder a day, from the rules engine.</param>
public sealed record NotificationSettings(bool EndingSoon = true, bool GentleReminders = true)
{
    /// <summary>Both switches on: what a new install starts with.</summary>
    public static NotificationSettings Default { get; } = new();

    /// <summary>How long before a window ends the "ending soon" notification fires (for Asr: before its makrooh tail).</summary>
    public static readonly TimeSpan EndingSoonLead = TimeSpan.FromMinutes(20);

    /// <summary>Start of the gentle reminders' quiet hours, Pakistan time (decision 11). "Ending soon" ignores them.</summary>
    public static readonly TimeOnly QuietFrom = new(22, 0);

    /// <summary>End of the gentle reminders' quiet hours, Pakistan time.</summary>
    public static readonly TimeOnly QuietUntil = new(7, 0);

    /// <summary>How long the sent log is kept; older entries are pruned.</summary>
    public const int LogDays = 60;

    /// <summary>Whether a Pakistan wall-clock time falls in the quiet hours (22:00 inclusive to 07:00 exclusive).</summary>
    public static bool IsQuietHour(TimeOnly time) => time >= QuietFrom || time < QuietUntil;

    /// <summary>Whether neither kind can be posted, so nothing needs booking.</summary>
    public bool AllOff => !EndingSoon && !GentleReminders;
}
