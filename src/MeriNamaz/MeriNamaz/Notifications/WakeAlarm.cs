using Android.Content;
using Android.Util;
using MeriNamaz.Core;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Widgets;

namespace MeriNamaz.Notifications;

/// <summary>
/// The Fajr wake alarm (M11, SLP-6). It is booked with <c>AlarmManager.SetAlarmClock</c>, the API the
/// phone's own clock app uses: the status bar shows the alarm icon, and Doze never delays it. When it
/// fires, a high-importance notification rings with the alarm sound, repeating (<c>FLAG_INSISTENT</c>)
/// until "5 منٹ بعد", "بند کریں", a tap, or 10 minutes pass. All the rules (when, snooze, silent days)
/// come from <see cref="WakeAlarmPlanner"/> in Core.
/// <para>
/// A pending snooze is kept in a small private preferences file, so a replan (any record, a reboot)
/// books the snooze rather than tomorrow's alarm. With <c>USE_FULL_SCREEN_INTENT</c> (Usama's yes,
/// 12 Dec), a locked phone opens <see cref="WakeAlarmActivity"/> over the lock screen; an unlocked one
/// shows the pop-up. If the person turned the permission off in system Settings, only the pop-up shows.
/// </para>
/// </summary>
public static class WakeAlarm
{
    public const int NotificationId = 400;

    private const string ActionRing = "com.usamaaziz.merinamaz.action.WAKE_RING";
    private const string ActionSnooze = "com.usamaaziz.merinamaz.action.WAKE_SNOOZE";
    private const string ActionDismiss = "com.usamaaziz.merinamaz.action.WAKE_DISMISS";
    private const string ExtraDay = "prayer_day";
    private const string PrefsName = "wake_alarm";
    private const string SnoozeAtKey = "snooze_at_utc_ticks";
    private const string SnoozeDayKey = "snooze_day";

    private static IClock Clock => MainApplication.Clock;

    /// <summary>Raised when the ringing stops, so the full-screen page closes with the notification.</summary>
    public static event Action? RingingStopped;

    /// <summary>Books the next ring (a pending snooze first), or cancels it when it is off or can't ring.</summary>
    public static void Sync(Context context, string reason)
    {
        try
        {
            var now = Clock.UtcNow;
            var store = MainApplication.Store;
            var profile = store.GetProfile();
            var settings = MainApplication.NotificationStore.GetNotificationSettings();
            if (!settings.WakeAlarm || profile is null || !NotificationPermission.CanPost(context))
            {
                ClearSnooze(context);
                Cancel(context, $"{reason}: wake alarm off");
                return;
            }

            if (PendingSnooze(context, now) is { } snooze)
            {
                Book(context, snooze.At, snooze.Day, $"{reason}: snoozed");
                return;
            }

            var ring = WakeAlarmPlanner.Plan(now, profile, settings, day => IsSilentDay(day, profile), MainApplication.Calculator);
            if (ring is null)
                Cancel(context, $"{reason}: no wake alarm day ahead");
            else
                Book(context, ring.At, ring.PrayerDay, reason);
        }
        catch (Exception e) when (e is InvalidOperationException or Java.Lang.Exception)
        {
            Log.Warn(NotificationScheduler.Tag, $"{reason}: wake alarm sync failed: {e.Message}");
        }
    }

    /// <summary>Rings now for the Fajr of <paramref name="day"/>, if it should, then books the next.</summary>
    public static void OnRing(Context context, DateOnly day)
    {
        var now = Clock.UtcNow;
        ClearSnooze(context);
        var store = MainApplication.Store;
        var profile = store.GetProfile();
        var settings = MainApplication.NotificationStore.GetNotificationSettings();
        var fajr = DayWindows.For(day, MainApplication.Calculator).Fajr;
        var fajrRecorded = store.GetRecords(day).Any(r => r.Prayer == Prayer.Fajr);
        if (WakeAlarmPlanner.ShouldRing(day, fajr, profile, settings, store.IsExcused(day), fajrRecorded, now)
            && NotificationPermission.CanPost(context))
        {
            PostRinging(context, day, fajr, now);
            Log.Info(NotificationScheduler.Tag, $"wake alarm ringing for {day:yyyy-MM-dd}");
        }
        else
            Log.Info(NotificationScheduler.Tag, $"wake alarm for {day:yyyy-MM-dd} stays silent");
        Sync(context, "wake alarm rang");
    }

    /// <summary>Posts the ringing notification (also used by the Debug <c>--es notify ring</c>).</summary>
    public static void PostRinging(Context context, DateOnly day, TimeWindow fajr, DateTimeOffset now)
    {
        var content = NotificationText.WakeAlarm(fajr);
        var open = new Intent(context, typeof(MainActivity))
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop | ActivityFlags.SingleTop)
            .PutExtra(WidgetLaunch.ExtraPrayer, (int)Prayer.Fajr);
        var builder = new Notification.Builder(context, NotificationChannels.WakeAlarm)
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetColor(context.GetColor(Resource.Color.primary))
            .SetContentTitle(content.Title)
            .SetContentText(content.Body)
            .SetStyle(new Notification.BigTextStyle().BigText(content.Body))
            .SetCategory(Notification.CategoryAlarm)
            .SetAutoCancel(true)
            .SetShowWhen(true)
            .SetWhen(Java.Lang.JavaSystem.CurrentTimeMillis())
            .SetContentIntent(PendingIntent.GetActivity(context, 4000, open, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable))
            .SetDeleteIntent(Broadcast(context, ActionDismiss, day, 4003))
            .SetTimeoutAfter((long)WakeAlarmPlanner.RingFor.TotalMilliseconds)
            .SetFullScreenIntent(PendingIntent.GetActivity(context, 4005, WakeAlarmActivity.For(context, day),
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable), highPriority: true);

        // Snooze only while the next ring would still be inside Fajr's window (copy §4).
        if (WakeAlarmPlanner.SnoozeUntil(fajr, now) is not null)
            builder.AddAction(new Notification.Action.Builder((Android.Graphics.Drawables.Icon?)null,
                context.GetString(Resource.String.wake_snooze), Broadcast(context, ActionSnooze, day, 4001)).Build());
        builder.AddAction(new Notification.Action.Builder((Android.Graphics.Drawables.Icon?)null,
            context.GetString(Resource.String.wake_dismiss), Broadcast(context, ActionDismiss, day, 4002)).Build());

        var notification = builder.Build();
        notification.Flags |= NotificationFlags.Insistent; // the sound repeats until it is answered
        Manager(context).Notify(NotificationId, notification);
    }

    /// <summary>"5 منٹ بعد": stop ringing and ring again in 5 minutes, unless that is past Fajr's window.</summary>
    public static void OnSnooze(Context context, DateOnly day)
    {
        StopRinging(context);
        var now = Clock.UtcNow;
        if (WakeAlarmPlanner.SnoozeUntil(DayWindows.For(day, MainApplication.Calculator).Fajr, now) is { } until)
        {
            context.GetSharedPreferences(PrefsName, FileCreationMode.Private)!.Edit()!
                .PutLong(SnoozeAtKey, until.UtcTicks)!
                .PutInt(SnoozeDayKey, day.DayNumber)!
                .Apply();
            Book(context, until, day, "snoozed");
        }
        else
            Sync(context, "snooze past Fajr");
    }

    /// <summary>"بند کریں", or the notification swiped away: stop, forget any snooze, book tomorrow.</summary>
    public static void OnDismiss(Context context)
    {
        StopRinging(context);
        ClearSnooze(context);
        Sync(context, "wake alarm dismissed");
    }

    /// <summary>Removes the ringing notification, which stops its sound.</summary>
    public static void StopRinging(Context context)
    {
        Manager(context).Cancel(NotificationId);
        RingingStopped?.Invoke();
    }

    /// <summary>The next booked ring as Android reports it (debug).</summary>
    public static string Describe(Context context)
    {
        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        var next = alarms.NextAlarmClock;
        var snooze = PendingSnooze(context, Clock.UtcNow);
        return next is null ? "wake alarm: none booked"
            : $"wake alarm: next system alarm clock at {DateTimeOffset.FromUnixTimeMilliseconds(next.TriggerTime).ToOffset(TimeSpan.FromHours(5)):yyyy-MM-dd HH:mm} real time" +
              (snooze is { } s ? $" (snoozed for {s.Day:MM-dd})" : "");
    }

    private static bool IsSilentDay(DateOnly day, Profile profile)
    {
        var store = MainApplication.Store;
        return (profile.Gender == Gender.Female && store.IsExcused(day)) || store.GetRecords(day).Any(r => r.Prayer == Prayer.Fajr);
    }

    private static void Book(Context context, DateTimeOffset at, DateOnly day, string reason)
    {
        var delay = at - Clock.UtcNow;
        if (delay < TimeSpan.Zero) delay = TimeSpan.Zero;
        // The service's clock can be shifted (debug `--es now`), so book "real now + delay", like the other alarms.
        var trigger = Java.Lang.JavaSystem.CurrentTimeMillis() + (long)Math.Ceiling(delay.TotalMilliseconds);
        var show = PendingIntent.GetActivity(context, 4004,
            new Intent(context, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        alarms.SetAlarmClock(new AlarmManager.AlarmClockInfo(trigger, show), Broadcast(context, ActionRing, day, 4000));
        Log.Info(NotificationScheduler.Tag, $"{reason}; wake alarm for {day:yyyy-MM-dd} at {PakistanTime.ToLocal(at):HH:mm:ss} (in {delay.TotalMinutes:0.0} min, alarm clock)");
    }

    private static void Cancel(Context context, string reason)
    {
        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        alarms.Cancel(Broadcast(context, ActionRing, default, 4000));
        Log.Info(NotificationScheduler.Tag, $"{reason}; no wake alarm booked");
    }

    private static (DateTimeOffset At, DateOnly Day)? PendingSnooze(Context context, DateTimeOffset now)
    {
        var prefs = context.GetSharedPreferences(PrefsName, FileCreationMode.Private)!;
        var ticks = prefs.GetLong(SnoozeAtKey, 0);
        if (ticks == 0) return null;
        var at = new DateTimeOffset(ticks, TimeSpan.Zero);
        if (at <= now) return null;
        return (at, DateOnly.FromDayNumber(prefs.GetInt(SnoozeDayKey, 0)));
    }

    private static void ClearSnooze(Context context) =>
        context.GetSharedPreferences(PrefsName, FileCreationMode.Private)!.Edit()!.Clear()!.Apply();

    // One PendingIntent per action; the ring's request code stays the same so a new booking replaces the old.
    private static PendingIntent Broadcast(Context context, string action, DateOnly day, int code) =>
        PendingIntent.GetBroadcast(context, code,
            new Intent(context, typeof(WakeAlarmReceiver)).SetAction(action).PutExtra(ExtraDay, day.DayNumber),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

    private static NotificationManager Manager(Context context) =>
        (NotificationManager)context.GetSystemService(Context.NotificationService)!;

    /// <summary>Receives the alarm clock and the two buttons.</summary>
    [BroadcastReceiver(Name = "com.usamaaziz.merinamaz.WakeAlarmReceiver", Exported = false)]
    public sealed class WakeAlarmReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context is null || intent is null) return;
            var day = DateOnly.FromDayNumber(intent.GetIntExtra(ExtraDay, 0));
            switch (intent.Action)
            {
                case ActionRing: OnRing(context, day); break;
                case ActionSnooze: OnSnooze(context, day); break;
                case ActionDismiss: OnDismiss(context); break;
            }
        }
    }
}
