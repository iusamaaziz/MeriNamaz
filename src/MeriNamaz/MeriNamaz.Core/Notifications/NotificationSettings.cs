namespace MeriNamaz.Core.Notifications;

/// <summary>
/// The person's notification settings, stored with <see cref="INotificationStore"/>: M10's two switches
/// (decision 15) and M11's sleep settings (decisions 17 and 20, SLP-3). Everything else about
/// notifications is fixed by the plan, not a setting: the 20-minute lead and the quiet hours live here
/// as constants.
/// </summary>
/// <param name="EndingSoon">"نماز کا وقت ختم ہونے سے پہلے": 20 minutes before an unrecorded prayer's window ends. On by default.</param>
/// <param name="GentleReminders">"یاد دہانیاں": at most one gentle reminder a day, from the rules engine. On by default.</param>
/// <param name="Bedtime">"سونے کا وقت": the nightly bedtime notification (M11). On by default.</param>
/// <param name="SleepTargetMinutes">The sleep target in minutes, one of <see cref="SleepTargetChoices"/>; 7 hours by default.</param>
/// <param name="WakeOffsetMinutes">Wake time as minutes after Fajr starts, one of <see cref="WakeOffsetChoices"/>; 15 by default.</param>
/// <param name="WakeAlarm">"فجر کا الارم": the Fajr wake alarm (M11). Off by default (Usama, 11 Dec).</param>
public sealed record NotificationSettings(
    bool EndingSoon = true,
    bool GentleReminders = true,
    bool Bedtime = true,
    int SleepTargetMinutes = NotificationSettings.DefaultSleepTargetMinutes,
    int WakeOffsetMinutes = NotificationSettings.DefaultWakeOffsetMinutes,
    bool WakeAlarm = false)
{
    /// <summary>The defaults: what a new install starts with.</summary>
    public static NotificationSettings Default { get; } = new();

    /// <summary>7 hours (decision 17).</summary>
    public const int DefaultSleepTargetMinutes = 7 * 60;

    /// <summary>Fajr start + 15 minutes (decision 17).</summary>
    public const int DefaultWakeOffsetMinutes = 15;

    /// <summary>The sleep targets offered in Settings: 6, 6½, 7, 7½, 8 and 9 hours, in minutes.</summary>
    public static IReadOnlyList<int> SleepTargetChoices { get; } = [360, 390, 420, 450, 480, 540];

    /// <summary>The wake offsets after Fajr starts offered in Settings, in minutes.</summary>
    public static IReadOnlyList<int> WakeOffsetChoices { get; } = [0, 15, 30, 45];

    /// <summary>The sleep target as a span.</summary>
    public TimeSpan SleepTarget => TimeSpan.FromMinutes(SleepTargetMinutes);

    /// <summary>The wake offset after Fajr starts, as a span.</summary>
    public TimeSpan WakeOffset => TimeSpan.FromMinutes(WakeOffsetMinutes);

    /// <summary>
    /// The same settings with any value that isn't one of the offered choices replaced by its default,
    /// so a stored value from a damaged file or a later version can't produce a strange bedtime.
    /// </summary>
    public NotificationSettings Normalized() => this with
    {
        SleepTargetMinutes = SleepTargetChoices.Contains(SleepTargetMinutes) ? SleepTargetMinutes : DefaultSleepTargetMinutes,
        WakeOffsetMinutes = WakeOffsetChoices.Contains(WakeOffsetMinutes) ? WakeOffsetMinutes : DefaultWakeOffsetMinutes,
    };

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

    /// <summary>
    /// Whether no notification can be posted, so nothing needs booking on the shared notification alarm.
    /// The wake alarm has its own alarm clock and is not counted.
    /// </summary>
    public bool AllOff => !EndingSoon && !GentleReminders && !Bedtime;
}
