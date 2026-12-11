using MeriNamaz.Core.Notifications;

namespace MeriNamaz.Core.Reminders;

/// <summary>
/// Picks the one gentle reminder to book next (NTF-4): runs every rule, then applies the policy.
/// <list type="bullet">
/// <item>Nothing with the switch off, before onboarding, or on an excused day.</item>
/// <item>At most one per prayer day.</item>
/// <item>Nothing in quiet hours (22:00–07:00) or from Islamic midnight to Fajr.</item>
/// <item>At least 30 minutes from any "ending soon" notification: a clash moves the reminder to 30 minutes after it.</item>
/// <item>The earliest wins; ties go R1 &gt; R2 &gt; R4 &gt; R3. Cooldowns live in the rules.</item>
/// </list>
/// The rules predict the state at their slot from what is recorded now; the scheduler asks again on
/// every change, and <see cref="ShouldPost"/> asks again when the alarm fires.
/// </summary>
public static class ReminderPlanner
{
    /// <summary>The gap kept between a gentle reminder and an "ending soon" notification.</summary>
    public static readonly TimeSpan EndingSoonGap = TimeSpan.FromMinutes(30);

    /// <summary>The four rules, R1 to R4.</summary>
    public static IReadOnlyList<IReminderRule> Rules { get; } =
        [new MissedTodayRule(), new OftenMissedRule(), new StreakRule(), new IdleRule()];

    /// <summary>The reminder to book next, or null when nothing is due today.</summary>
    public static PlannedNotification? Next(ReminderContext ctx)
    {
        if (ctx.Profile is null || !ctx.Settings.GentleReminders || ctx.TodayExcused)
            return null;
        if (ctx.Sent.Any(s => s.Kind == NotificationKind.Gentle && s.PrayerDay == ctx.Date))
            return null;

        (ReminderCandidate Candidate, DateTimeOffset At)? best = null;
        foreach (var candidate in Rules.SelectMany(r => r.Evaluate(ctx)))
        {
            if (DeliveryTime(ctx, candidate) is not { } at)
                continue;
            if (best is null || at < best.Value.At || (at == best.Value.At && candidate.Priority < best.Value.Candidate.Priority))
                best = (candidate, at);
        }

        if (best is not { } chosen)
            return null;
        return new PlannedNotification(NotificationKind.Gentle, chosen.Candidate.Key, ctx.Date, chosen.At, chosen.Candidate.ExpiresAt)
        {
            Reminder = chosen.Candidate.Detail,
        };
    }

    /// <summary>
    /// For a reminder folded into bedtime (M11, decision 19), at bedtime: the rule's fresh candidate
    /// with this key if it still holds (for R1, with the prayers still unrecorded), ignoring delivery
    /// time and quiet hours, which bedtime doesn't follow. Null once it no longer holds, once a gentle
    /// reminder went out today, or with the switch off.
    /// </summary>
    public static ReminderCandidate? StillDue(string key, ReminderContext ctx)
    {
        if (ctx.Profile is null || !ctx.Settings.GentleReminders || ctx.TodayExcused)
            return null;
        if (ctx.Sent.Any(s => s.Kind == NotificationKind.Gentle && s.PrayerDay == ctx.Date))
            return null;
        return Rules.SelectMany(r => r.Evaluate(ctx)).FirstOrDefault(c => c.Key == key && ctx.Now < c.ExpiresAt);
    }

    /// <summary>The last check when the alarm fires: the same reminder must still be the one due now.</summary>
    public static bool ShouldPost(PlannedNotification planned, ReminderContext ctx) =>
        Next(ctx) is { } now && now.Key == planned.Key && now.PrayerDay == planned.PrayerDay && now.FireAt <= ctx.Now.AddMinutes(1);

    /// <summary>When a candidate can actually go out, or null if the policy rules it out today.</summary>
    private static DateTimeOffset? DeliveryTime(ReminderContext ctx, ReminderCandidate candidate)
    {
        var at = candidate.DeliverAt > ctx.Now ? candidate.DeliverAt : ctx.Now;

        // Move past any "ending soon" closer than 30 minutes; a move can land near the next one, so repeat.
        for (var moved = true; moved;)
        {
            moved = false;
            foreach (var t in ctx.EndingSoonTimes)
            {
                if ((at - t).Duration() < EndingSoonGap)
                {
                    at = t + EndingSoonGap;
                    moved = true;
                }
            }
        }

        if (at > candidate.LatestAt)
            return null;
        if (NotificationSettings.IsQuietHour(TimeOnly.FromDateTime(PakistanTime.ToLocal(at).DateTime)))
            return null;
        if (at < ctx.Today.Day.Start || at >= ctx.Today.Day.IslamicMidnight)
            return null;
        return at;
    }
}
