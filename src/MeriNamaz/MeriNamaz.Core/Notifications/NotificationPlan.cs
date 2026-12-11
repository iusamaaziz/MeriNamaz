using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Reminders;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Notifications;

/// <summary>
/// Everything the notification scheduler may book, from the stores at one instant (NTF-8, M11):
/// today's "ending soon" notifications, the next gentle reminder and tonight's bedtime, with a gentle
/// reminder due just before bedtime folded into it (decision 19).
/// </summary>
/// <param name="EndingSoon">Today's "ending soon" notifications still to post, earliest first.</param>
/// <param name="Gentle">The next gentle reminder to post on its own, or null.</param>
/// <param name="Bedtime">Tonight's bedtime, or null; <see cref="BedtimeNight.Folded"/> names a folded reminder.</param>
public sealed record NotificationPlan(
    IReadOnlyList<PlannedNotification> EndingSoon,
    PlannedNotification? Gentle,
    PlannedNotification? Bedtime)
{
    /// <summary>All three kinds, earliest first.</summary>
    public IEnumerable<PlannedNotification> All =>
        EndingSoon.Concat(Gentle is null ? [] : [Gentle]).Concat(Bedtime is null ? [] : [Bedtime]).OrderBy(p => p.FireAt);

    /// <summary>Reads the plan for <paramref name="now"/>, with prayer times at <paramref name="calculator"/>'s city (Okara if null).</summary>
    public static NotificationPlan Load(IPrayerStore prayers, INotificationStore notes, DateTimeOffset now, PrayerTimeCalculator? calculator = null)
    {
        var ctx = ReminderContext.Load(prayers, notes, now, calculator);
        var ending = EndingSoonPlanner.Plan(ctx.Today, ctx.TodayRecords, ctx.TodayExcused, ctx.Profile, ctx.Settings, now, ctx.Sent);
        var gentle = ReminderPlanner.Next(ctx);
        var bedtime = BedtimePlanner.Plan(ctx.Today, ctx.TodayExcused, ctx.Profile, ctx.Settings, now, ctx.Sent);
        if (bedtime?.Bedtime is not { } night)
            return new NotificationPlan(ending, gentle, null);

        // The reminder to book next folds in when it falls 0–30 minutes before bedtime. Once the fold
        // window has begun, quiet hours (which bedtime ignores) may hide it from the current plan, so
        // then it is the one that was next when the window began.
        var probeAt = night.At - BedtimePlanner.FoldWindow;
        var probe = gentle ?? (now >= probeAt ? ReminderPlanner.Next(ReminderContext.Load(prayers, notes, probeAt, calculator)) : null);
        var (folded, alone) = BedtimePlanner.Fold(bedtime, probe);
        if (alone is null && folded?.Bedtime?.Folded is { } f && gentle?.Key == f.Key)
            gentle = null;
        return new NotificationPlan(ending, gentle, folded);
    }
}
