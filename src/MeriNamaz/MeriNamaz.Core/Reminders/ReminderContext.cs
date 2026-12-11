using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Reminders;

/// <summary>A finished prayer day in the person's history, as the rules see it.</summary>
/// <param name="Date">The prayer day.</param>
/// <param name="Statuses">One status per prayer (index = <see cref="Prayer"/>): OnTime, Qaza or Missed; all Excused on an excused day.</param>
/// <param name="HasAnyRecord">Whether anything was recorded that day.</param>
public sealed record PastDay(DateOnly Date, IReadOnlyList<PrayerStatus> Statuses, bool HasAnyRecord)
{
    /// <summary>An excused day (a woman's only) is skipped by every rule: never missed, never breaks a streak.</summary>
    public bool IsExcused => Statuses[0] == PrayerStatus.Excused;

    /// <summary>All five on time.</summary>
    public bool AllOnTime => Statuses.All(s => s == PrayerStatus.OnTime);
}

/// <summary>
/// Everything the reminder rules read (NTF-4), gathered once: like a request DTO handed to a
/// validation pipeline. Built from the stores with <see cref="Load"/>, or directly in tests.
/// </summary>
public sealed class ReminderContext
{
    /// <summary>How far back history is read: far enough for streak milestones past 30 days.</summary>
    public const int HistoryDays = 366;

    public required DateTimeOffset Now { get; init; }

    /// <summary>The current prayer day's windows.</summary>
    public required DayWindows Today { get; init; }

    /// <summary>The calculator, for tomorrow's Fajr (R2).</summary>
    public PrayerTimeCalculator Calculator { get; init; } = PrayerTimeCalculator.Default;

    /// <summary>Today's records.</summary>
    public required IReadOnlyList<PrayerRecord> TodayRecords { get; init; }

    /// <summary>Whether today counts as excused (marked excused and a woman's profile).</summary>
    public required bool TodayExcused { get; init; }

    /// <summary>Finished prayer days from the profile's first day up to yesterday, newest first.</summary>
    public required IReadOnlyList<PastDay> History { get; init; }

    /// <summary>When the person last recorded anything, if ever (in the history read).</summary>
    public DateTimeOffset? LastRecordedAt { get; init; }

    public required Profile? Profile { get; init; }

    public required NotificationSettings Settings { get; init; }

    /// <summary>The sent log of the last <see cref="NotificationSettings.LogDays"/> days.</summary>
    public required IReadOnlyList<SentNotification> Sent { get; init; }

    /// <summary>When today's "ending soon" notifications fire or fired: gentle reminders keep 30 minutes away.</summary>
    public required IReadOnlyList<DateTimeOffset> EndingSoonTimes { get; init; }

    public DateOnly Date => Today.Day.Date;

    /// <summary>The evening slot: Isha start + 30 minutes.</summary>
    public DateTimeOffset EveningSlot => Today.Isha.Start.AddMinutes(30);

    /// <summary>The morning slot: 08:00 on today's date.</summary>
    public DateTimeOffset MorningSlot => PakistanTime.At(Date, new TimeOnly(8, 0));

    /// <summary>Counted days (not excused), newest first.</summary>
    public IEnumerable<PastDay> CountedDays => History.Where(d => !d.IsExcused);

    /// <summary>Whether today's prayer is recorded by now.</summary>
    public bool IsRecordedToday(Prayer prayer) => TodayRecords.Any(r => r.Prayer == prayer);

    /// <summary>Gentle reminders sent with this key on or after <paramref name="since"/> (a prayer day).</summary>
    public IEnumerable<SentNotification> SentGentle(string keyPrefix, DateOnly since) =>
        Sent.Where(s => s.Kind == NotificationKind.Gentle && s.PrayerDay >= since && s.Key.StartsWith(keyPrefix, StringComparison.Ordinal));

    /// <summary>Reads the context for <paramref name="now"/> from the stores.</summary>
    public static ReminderContext Load(IPrayerStore prayers, INotificationStore notifications, DateTimeOffset now, PrayerTimeCalculator? calculator = null)
    {
        calculator ??= PrayerTimeCalculator.Default;
        var today = DayWindows.At(now, calculator);
        var date = today.Day.Date;
        var profile = prayers.GetProfile();
        var settings = notifications.GetNotificationSettings();
        var sent = notifications.GetSent(date.AddDays(-(NotificationSettings.LogDays - 1)), date);
        var todayRecords = prayers.GetRecords(date);
        var isWoman = profile?.Gender == Gender.Female;
        var todayExcused = isWoman && prayers.IsExcused(date);

        var history = new List<PastDay>();
        DateTimeOffset? lastRecordedAt = todayRecords.Count > 0 ? todayRecords.Max(r => r.RecordedAt) : null;
        if (profile is not null)
        {
            var from = profile.FirstDay > date.AddDays(-HistoryDays) ? profile.FirstDay : date.AddDays(-HistoryDays);
            var records = prayers.GetRecords(from, date.AddDays(-1)).ToLookup(r => r.PrayerDay);
            for (var day = date.AddDays(-1); day >= from; day = day.AddDays(-1))
            {
                var dayRecords = records[day].ToList();
                var excused = isWoman && prayers.IsExcused(day);
                history.Add(PastDayOf(day, dayRecords, excused));
                if (dayRecords.Count > 0 && lastRecordedAt is null)
                    lastRecordedAt = dayRecords.Max(r => r.RecordedAt);
            }
        }

        var endingSoon = EndingSoonPlanner.Plan(today, todayRecords, todayExcused, profile, settings, now, sent)
            .Select(p => p.FireAt)
            .Concat(sent.Where(s => s.Kind == NotificationKind.EndingSoon && s.PrayerDay == date).Select(s => s.SentAt))
            .ToList();

        return new ReminderContext
        {
            Now = now,
            Today = today,
            Calculator = calculator,
            TodayRecords = todayRecords,
            TodayExcused = todayExcused,
            History = history,
            LastRecordedAt = lastRecordedAt,
            Profile = profile,
            Settings = settings,
            Sent = sent,
            EndingSoonTimes = endingSoon,
        };
    }

    /// <summary>A finished day's statuses: a record's status, Missed without one, all Excused on an excused day.</summary>
    public static PastDay PastDayOf(DateOnly day, IReadOnlyCollection<PrayerRecord> records, bool excused)
    {
        var statuses = Enum.GetValues<Prayer>()
            .Select(p => excused ? PrayerStatus.Excused : records.FirstOrDefault(r => r.Prayer == p)?.Status ?? PrayerStatus.Missed)
            .ToList();
        return new PastDay(day, statuses, records.Count > 0);
    }
}
