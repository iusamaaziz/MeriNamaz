using Android.Content;
using Android.Util;
using MeriNamaz.Core;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Reminders;

namespace MeriNamaz.Notifications;

/// <summary>
/// Books and fires the app's notifications (NTF-8). Like <c>WidgetScheduler</c>, it keeps exactly
/// one alarm booked, for the next thing due; when the alarm fires it posts whatever is due and books
/// the next. Everything it decides comes from Core: <see cref="NotificationPlan"/> over
/// <see cref="EndingSoonPlanner"/>, <see cref="ReminderPlanner"/> and <see cref="BedtimePlanner"/> (M11),
/// over the same SQLite store and clock as the day service.
/// <para>
/// Unlike the widget's tick, this is a <b>wakeup</b> alarm (<c>SetExactAndAllowWhileIdle</c> with
/// <c>RtcWakeup</c>): a reminder that waits for the screen to turn on is useless. "AllowWhileIdle"
/// lets it fire in Doze (the phone's deep sleep); Android limits that to about one per 9 minutes per
/// app, which a handful of notifications a day never reaches. It has its own <c>PendingIntent</c>, so
/// it never replaces the widget's tick.
/// </para>
/// </summary>
public static class NotificationScheduler
{
    public const string Tag = "MeriNamaz.Notify";

    /// <summary>An alarm can fire a moment before the service clock reaches the planned instant.</summary>
    private static readonly TimeSpan DueTolerance = TimeSpan.FromSeconds(5);

    private static IClock Clock => MainApplication.Clock;

    /// <summary>What is planned now: today's "ending soon" notifications, the next gentle reminder and tonight's bedtime.</summary>
    public static NotificationPlan Plan(DateTimeOffset now) =>
        NotificationPlan.Load(MainApplication.Store, MainApplication.NotificationStore, now, MainApplication.Calculator);

    /// <summary>
    /// Books the alarm for the earliest notification due, or cancels it when nothing is due or
    /// nothing may be posted (permission denied, both switches off). Also removes a posted "ending
    /// soon" whose prayer has since been recorded. Safe to call from any trigger, as often as needed.
    /// </summary>
    public static void Sync(Context context, string reason)
    {
        WakeAlarm.Sync(context, reason); // its own alarm clock, on the same triggers (M11, SLP-6)
        try
        {
            var now = Clock.UtcNow;
            RemoveStale(context, now);

            if (!NotificationPermission.CanPost(context))
            {
                Cancel(context, $"{reason}: notifications not allowed");
                return;
            }

            var candidates = Plan(now).All.Where(p => NotificationPoster.ChannelOn(context, p.Kind)).ToList();
            if (candidates.Count == 0)
            {
                Cancel(context, $"{reason}: nothing due");
                return;
            }

            var next = candidates[0];
            var delay = next.FireAt > now ? next.FireAt - now : TimeSpan.Zero;
            // The service's clock can be shifted (debug `--es now`), so book "real now + delay", like the widget tick.
            var at = Java.Lang.JavaSystem.CurrentTimeMillis() + (long)Math.Ceiling(delay.TotalMilliseconds);
            var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
            var exact = !OperatingSystem.IsAndroidVersionAtLeast(31) || alarms.CanScheduleExactAlarms();
            if (exact) alarms.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, at, AlarmIntent(context));
            else alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, at, AlarmIntent(context));

            Log.Info(Tag, $"{reason}; next {next.Key} at {PakistanTime.ToLocal(next.FireAt):HH:mm:ss} (in {delay.TotalMinutes:0.0} min, {(exact ? "exact" : "INEXACT")} wakeup)");
        }
        catch (Exception e) when (e is InvalidOperationException or Java.Lang.Exception)
        {
            Log.Warn(Tag, $"{reason}: sync failed: {e.Message}");
        }
    }

    /// <summary>The alarm fired: posts what is due (after a last check), logs it, then books the next.</summary>
    public static void OnAlarm(Context context)
    {
        var now = Clock.UtcNow;
        if (NotificationPermission.CanPost(context))
        {
            var prayers = MainApplication.Store;
            var notes = MainApplication.NotificationStore;
            var ctx = ReminderContext.Load(prayers, notes, now, MainApplication.Calculator);
            var ending = EndingSoonPlanner.Plan(ctx.Today, ctx.TodayRecords, ctx.TodayExcused, ctx.Profile, ctx.Settings, now, ctx.Sent);

            foreach (var due in ending.Where(p => p.FireAt <= now + DueTolerance))
            {
                if (EndingSoonPlanner.ShouldPost(due, ctx.TodayRecords, ctx.TodayExcused, ctx.Profile, ctx.Settings, now)
                    && NotificationPoster.ChannelOn(context, due.Kind))
                    Post(context, due, ctx.Today, ctx.Profile!, now);
            }

            // Reload: an "ending soon" just posted keeps a gentle reminder 30 minutes away.
            ctx = ReminderContext.Load(prayers, notes, now, MainApplication.Calculator);
            var plan = NotificationPlan.Load(prayers, notes, now, MainApplication.Calculator);
            if (plan.Bedtime is { } bedtime && bedtime.FireAt <= now + DueTolerance
                && BedtimePlanner.ShouldPost(bedtime, ctx.TodayExcused, ctx.Profile, ctx.Settings, now, ctx.Sent)
                && NotificationPoster.ChannelOn(context, bedtime.Kind))
            {
                PostBedtime(context, bedtime, ctx, now);
                ctx = ReminderContext.Load(prayers, notes, now, MainApplication.Calculator);
            }

            if (plan.Gentle is { } gentle && gentle.FireAt <= now + DueTolerance
                && ReminderPlanner.ShouldPost(gentle, ctx) && NotificationPoster.ChannelOn(context, gentle.Kind))
                Post(context, gentle, ctx.Today, ctx.Profile!, now);

            notes.PruneSent(ctx.Date.AddDays(-(NotificationSettings.LogDays - 1)));
        }
        Sync(context, "alarm");
    }

    /// <summary>Posts one notification now and writes it to the sent log.</summary>
    public static void Post(Context context, PlannedNotification planned, DayWindows windows, Profile profile, DateTimeOffset now)
    {
        NotificationPoster.Post(context, planned, NotificationText.For(planned, windows, profile, now), now);
        MainApplication.NotificationStore.AppendSent(new SentNotification(planned.Kind, planned.Key, planned.PrayerDay, now));
        Log.Info(Tag, $"posted {planned.Key} for {planned.PrayerDay:yyyy-MM-dd}");
    }

    /// <summary>
    /// Posts tonight's bedtime (M11) with its text chosen now: whether Isha is recorded, and a folded-in
    /// gentle reminder if it still holds (it is then logged as that day's gentle reminder, decision 19).
    /// </summary>
    public static void PostBedtime(Context context, PlannedNotification bedtime, ReminderContext ctx, DateTimeOffset now)
    {
        var night = bedtime.Bedtime!;
        var folded = night.Folded is { } f && NotificationPoster.ChannelOn(context, NotificationKind.Gentle)
            ? ReminderPlanner.StillDue(f.Key, ctx)
            : null;
        var ishaRecorded = ctx.IsRecordedToday(Prayer.Isha);
        var content = NotificationText.Bedtime(night, ctx.Today, ishaRecorded, folded?.Detail);
        NotificationPoster.Post(context, bedtime, content, now, recordIsha: !ishaRecorded);
        var notes = MainApplication.NotificationStore;
        notes.AppendSent(new SentNotification(NotificationKind.Bedtime, bedtime.Key, bedtime.PrayerDay, now));
        if (folded is not null)
            notes.AppendSent(new SentNotification(NotificationKind.Gentle, folded.Key, bedtime.PrayerDay, now));
        Log.Info(Tag, $"posted {bedtime.Key} for {bedtime.PrayerDay:yyyy-MM-dd}{(night.IsShortNight ? " (short night)" : "")}{(folded is null ? "" : " with " + folded.Key)}");
    }

    /// <summary>Cancels the booked alarm.</summary>
    public static void Cancel(Context context, string reason)
    {
        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        alarms.Cancel(AlarmIntent(context));
        Log.Info(Tag, $"{reason}; no notification alarm booked");
    }

    /// <summary>
    /// Removes posted "ending soon" notifications that are no longer true: the prayer was recorded
    /// (in the app, a widget or the notification), the day was excused, or the switch went off.
    /// </summary>
    private static void RemoveStale(Context context, DateTimeOffset now)
    {
        var today = DayWindows.At(now, MainApplication.Calculator);
        var store = MainApplication.Store;
        var profile = store.GetProfile();
        var records = store.GetRecords(today.Day.Date);
        var excused = profile?.Gender == Gender.Female && store.IsExcused(today.Day.Date);
        var settings = MainApplication.NotificationStore.GetNotificationSettings();
        foreach (var prayer in Enum.GetValues<Prayer>())
        {
            if (profile is null || excused || !settings.EndingSoon || records.Any(r => r.Prayer == prayer))
                NotificationPoster.CancelEndingSoon(context, prayer);
        }
        if (profile is null || !settings.GentleReminders)
            NotificationPoster.CancelGentle(context);
        if (profile is null || excused || !settings.Bedtime)
            NotificationPoster.CancelBedtime(context);
        if (profile is null || excused || !settings.WakeAlarm || records.Any(r => r.Prayer == Prayer.Fajr))
            WakeAlarm.StopRinging(context);
        else if (records.Any(r => r.Prayer == Prayer.Isha))
            NotificationPoster.CancelBedtimeIfIshaUnrecorded(context);
    }

    // One PendingIntent, request code 1 (the widget tick uses its own receiver), UpdateCurrent: a new booking replaces the old.
    private static PendingIntent AlarmIntent(Context context) =>
        PendingIntent.GetBroadcast(context, 1, new Intent(context, typeof(NotificationAlarmReceiver)),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
}

/// <summary>Receives the notification alarm booked by <see cref="NotificationScheduler"/>.</summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.NotificationAlarmReceiver", Exported = false)]
public sealed class NotificationAlarmReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is not null) NotificationScheduler.OnAlarm(context);
    }
}
