using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Reminders;

/// <summary>
/// R1 · Missed today, still recordable: at the evening slot (Isha start + 30 min), if any of Fajr to
/// Maghrib will be Missed by then, since they can still be prayed as qaza and recorded until Fajr.
/// Not on two days in a row, and not on the day of onboarding.
/// </summary>
public sealed class MissedTodayRule : IReminderRule
{
    public const string Key = "r1";

    public IEnumerable<ReminderCandidate> Evaluate(ReminderContext ctx)
    {
        if (ctx.Profile is null || ctx.Profile.FirstDay >= ctx.Date)
            yield break;
        if (ctx.SentGentle(Key, ctx.Date.AddDays(-1)).Any(s => s.Key == Key))
            yield break;

        var at = ctx.EveningSlot;
        var missed = new[] { Prayer.Fajr, Prayer.Zuhr, Prayer.Asr, Prayer.Maghrib }
            .Where(p => !ctx.IsRecordedToday(p) && ctx.Today[p].End <= at)
            .ToList();
        if (missed.Count == 0)
            yield break;

        yield return new ReminderCandidate(Key, at, ctx.Today.Day.IslamicMidnight, ctx.Today.Day.NextFajr,
            new ReminderDetail(ReminderRule.MissedToday, missed));
    }
}

/// <summary>
/// R2 · Often missed: a prayer not on time on 3 or more of the last 7 counted days. Fajr is mentioned
/// the evening before (evening slot) with tomorrow's Fajr time; the others 5 minutes after their
/// window starts, unless already recorded. Each prayer at most once every 3 days. With the bedtime
/// notification on (M11, decision 19), the Fajr nudge is skipped: bedtime covers that evening.
/// </summary>
public sealed class OftenMissedRule : IReminderRule
{
    public const int LookBackDays = 7;
    public const int Threshold = 3;
    public const int CooldownDays = 3;

    public static string KeyFor(Prayer prayer) => "r2:" + prayer.ToString().ToLowerInvariant();

    public IEnumerable<ReminderCandidate> Evaluate(ReminderContext ctx)
    {
        if (ctx.Profile is null)
            yield break;

        var counted = ctx.CountedDays.Take(LookBackDays).ToList();
        foreach (var prayer in Enum.GetValues<Prayer>())
        {
            if (counted.Count(d => d.Statuses[(int)prayer] != PrayerStatus.OnTime) < Threshold)
                continue;
            if (prayer == Prayer.Fajr && ctx.Settings.Bedtime)
                continue;
            var key = KeyFor(prayer);
            if (ctx.SentGentle(key, ctx.Date.AddDays(-(CooldownDays - 1))).Any(s => s.Key == key))
                continue;

            if (prayer == Prayer.Fajr)
            {
                var tomorrow = new DayWindows(PrayerDay.For(ctx.Date.AddDays(1), ctx.Calculator)).Fajr;
                yield return new ReminderCandidate(key, ctx.EveningSlot, ctx.Today.Day.IslamicMidnight, tomorrow.End,
                    new ReminderDetail(ReminderRule.OftenMissed, [prayer], tomorrow));
            }
            else
            {
                if (ctx.IsRecordedToday(prayer))
                    continue;
                var window = ctx.Today[prayer];
                yield return new ReminderCandidate(key, window.Start.AddMinutes(5), window.End.AddMinutes(-30), window.End,
                    new ReminderDetail(ReminderRule.OftenMissed, [prayer], window));
            }
        }
    }
}

/// <summary>
/// R3 · Consistency: all five on time on N counted days in a row up to yesterday, N a milestone
/// (2, 3, 7, 10, 14, 30, then every 30), at the morning slot. Once per milestone of each streak.
/// Excused days are skipped: they don't break a streak.
/// </summary>
public sealed class StreakRule : IReminderRule
{
    private static readonly int[] FirstMilestones = [2, 3, 7, 10, 14, 30];

    public static bool IsMilestone(int days) => FirstMilestones.Contains(days) || (days > 30 && days % 30 == 0);

    public IEnumerable<ReminderCandidate> Evaluate(ReminderContext ctx)
    {
        if (ctx.Profile is null || ctx.History.Count == 0 || ctx.History[0].IsExcused)
            yield break;

        var streak = ctx.CountedDays.TakeWhile(d => d.AllOnTime).ToList();
        if (!IsMilestone(streak.Count))
            yield break;

        var key = $"r3:{streak.Count}:{streak[^1].Date:yyyyMMdd}";
        if (ctx.Sent.Any(s => s.Key == key))
            yield break;

        var evening = PakistanTime.At(ctx.Date, Notifications.NotificationSettings.QuietFrom);
        yield return new ReminderCandidate(key, ctx.MorningSlot, evening, ctx.Today.Day.NextFajr,
            new ReminderDetail(ReminderRule.Streak, [], StreakDays: streak.Count));
    }
}

/// <summary>
/// R4 · Nothing recorded lately: no record on the last 2 counted days (nor today yet), with a profile
/// at least 3 days old, at the morning slot. At most once every 7 days, and silent after 2 that went
/// unanswered, until the person records again.
/// </summary>
public sealed class IdleRule : IReminderRule
{
    public const string Key = "r4";
    public const int CooldownDays = 7;
    public const int MaxUnanswered = 2;

    public IEnumerable<ReminderCandidate> Evaluate(ReminderContext ctx)
    {
        if (ctx.Profile is null || ctx.Profile.FirstDay > ctx.Date.AddDays(-3) || ctx.TodayRecords.Count > 0)
            yield break;

        var lastTwo = ctx.CountedDays.Take(2).ToList();
        if (lastTwo.Count < 2 || lastTwo.Any(d => d.HasAnyRecord))
            yield break;
        if (ctx.SentGentle(Key, ctx.Date.AddDays(-(CooldownDays - 1))).Any(s => s.Key == Key))
            yield break;
        var unanswered = ctx.Sent.Count(s => s.Key == Key && (ctx.LastRecordedAt is not { } last || s.SentAt > last));
        if (unanswered >= MaxUnanswered)
            yield break;

        var evening = PakistanTime.At(ctx.Date, Notifications.NotificationSettings.QuietFrom);
        yield return new ReminderCandidate(Key, ctx.MorningSlot, evening, ctx.Today.Day.NextFajr,
            new ReminderDetail(ReminderRule.Idle, []));
    }
}
