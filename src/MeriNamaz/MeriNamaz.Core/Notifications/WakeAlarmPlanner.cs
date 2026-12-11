using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Notifications;

/// <summary>
/// The optional Fajr wake alarm (M11, SLP-6, decision 20): at Fajr start + the wake offset, booked
/// with Android's alarm clock. Off by default; a 5-minute snooze that never rings after Fajr's window
/// ends; silent on an excused day, once Fajr is recorded, before onboarding or with the switch off
/// (Usama, 11 Dec). Pure, like the other planners: the clock and the stored state come in as arguments.
/// </summary>
public static class WakeAlarmPlanner
{
    /// <summary>The snooze length (Usama, 11 Dec).</summary>
    public static readonly TimeSpan Snooze = TimeSpan.FromMinutes(5);

    /// <summary>The alarm stops ringing by itself after this long (Usama, 11 Dec), like the phone's clock app.</summary>
    public static readonly TimeSpan RingFor = TimeSpan.FromMinutes(10);

    /// <summary>One wake alarm: when it rings and the Fajr window it wakes for.</summary>
    /// <param name="At">When it rings.</param>
    /// <param name="PrayerDay">The prayer day the Fajr starts (its date).</param>
    /// <param name="Fajr">That Fajr's window: snooze never rings after it ends.</param>
    public sealed record Ring(DateTimeOffset At, DateOnly PrayerDay, TimeWindow Fajr);

    /// <summary>
    /// The next Fajr whose wake time is after <paramref name="now"/>: today's if its wake time is still
    /// ahead (between Fajr's start and start + offset), otherwise the next one.
    /// </summary>
    public static Ring NextWake(DateTimeOffset now, NotificationSettings settings, PrayerTimeCalculator? calculator = null)
    {
        var today = DayWindows.At(now, calculator);
        if (today.Fajr.Start + settings.WakeOffset > now)
            return new Ring(today.Fajr.Start + settings.WakeOffset, today.Day.Date, today.Fajr);
        var next = DayWindows.For(today.Day.Date.AddDays(1), calculator);
        return new Ring(next.Fajr.Start + settings.WakeOffset, next.Day.Date, next.Fajr);
    }

    /// <summary>
    /// The alarm to book, or null when it is off: switch off or before onboarding. Whether that day is
    /// excused or its Fajr recorded is checked again when it rings (<see cref="ShouldRing"/>), since both
    /// can change after booking; <paramref name="isSilentDay"/> skips a day already known to be silent.
    /// </summary>
    public static Ring? Plan(DateTimeOffset now, Profile? profile, NotificationSettings settings, Func<DateOnly, bool> isSilentDay, PrayerTimeCalculator? calculator = null)
    {
        if (profile is null || !settings.WakeAlarm)
            return null;
        var ring = NextWake(now, settings, calculator);
        // A silent day (excused, or Fajr already recorded) books the following one instead.
        for (var tries = 0; tries < 60 && isSilentDay(ring.PrayerDay); tries++)
            ring = NextWake(ring.At, settings, calculator);
        return isSilentDay(ring.PrayerDay) ? null : ring;
    }

    /// <summary>Whether the alarm for <paramref name="prayerDay"/> should ring now.</summary>
    /// <param name="prayerDay">The prayer day of the Fajr it wakes for.</param>
    /// <param name="fajr">That Fajr's window.</param>
    /// <param name="profile">The profile, or null before onboarding.</param>
    /// <param name="settings">The person's settings.</param>
    /// <param name="isExcused">Whether that day is marked excused (only counts for a woman's profile).</param>
    /// <param name="fajrRecorded">Whether that day's Fajr is already recorded.</param>
    /// <param name="now">The current instant.</param>
    public static bool ShouldRing(DateOnly prayerDay, TimeWindow fajr, Profile? profile, NotificationSettings settings, bool isExcused, bool fajrRecorded, DateTimeOffset now)
    {
        if (profile is null || !settings.WakeAlarm || fajrRecorded)
            return false;
        if (isExcused && profile.Gender == Gender.Female)
            return false;
        return now >= fajr.Start - TimeSpan.FromMinutes(1) && now < fajr.End;
    }

    /// <summary>When a snooze pressed at <paramref name="now"/> rings again, or null when that would be after Fajr's window ends.</summary>
    public static DateTimeOffset? SnoozeUntil(TimeWindow fajr, DateTimeOffset now)
    {
        var at = now + Snooze;
        return at < fajr.End ? at : null;
    }
}
