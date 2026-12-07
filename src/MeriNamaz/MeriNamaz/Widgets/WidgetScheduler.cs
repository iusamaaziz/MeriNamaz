using Android.Appwidget;
using Android.Content;
using Android.Util;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// Keeps every placed widget current (TASKS.md WID-1). It books one non-wakeup exact alarm for the
/// next redraw, which is the next whole minute or the next boundary, whichever comes first (see
/// <see cref="WidgetRefresh"/>). When it fires, every placed widget is redrawn and the next alarm
/// is booked. With no widgets on the home screen, no alarm is booked.
/// <para>
/// In .NET terms, <c>AlarmManager</c> is the OS's timer service, like a scheduled job outside our
/// process: it starts the process if needed and delivers a <c>PendingIntent</c> (a
/// pre-authorised message) to <see cref="WidgetTickReceiver"/>. "Rtc" means wall-clock time and
/// non-wakeup: an asleep phone isn't woken for it, and the overdue alarm fires as soon as the
/// screen turns on, so the widget catches up within a second (SPK-2, docs/spikes/alarms.md).
/// </para>
/// </summary>
public static class WidgetScheduler
{
    public const string Tag = "MeriNamaz.Widgets";

    /// <summary>
    /// Redraws every placed widget, then books the next refresh. With no widgets placed it
    /// cancels the alarm instead. Safe to call from any trigger, as often as needed.
    /// </summary>
    public static void RefreshAll(Context context, string reason)
    {
        var placed = PlacedWidgets(context);
        if (placed.Count == 0)
        {
            Cancel(context, $"{reason}: no widgets placed");
            return;
        }

        // Each provider redraws itself: send it the same "update" message the launcher sends.
        foreach (var (provider, ids) in placed)
        {
            var update = new Intent(AppWidgetManager.ActionAppwidgetUpdate)
                .SetComponent(provider)
                .PutExtra(AppWidgetManager.ExtraAppwidgetIds, ids);
            context.SendBroadcast(update);
        }
        ScheduleNext(context, $"{reason}: {placed.Sum(p => p.Ids.Length)} widget(s)");
    }

    /// <summary>Books the alarm for the next refresh if any widget is placed, replacing any earlier booking.</summary>
    public static void ScheduleNext(Context context, string reason)
    {
        if (PlacedWidgets(context).Count == 0)
        {
            Cancel(context, $"{reason}: no widgets placed");
            return;
        }

        var view = MainApplication.DayService.GetToday();
        var delay = WidgetRefresh.DelayAfter(view);
        // The service's clock can be shifted (debug scenarios), so book "real now + delay".
        var at = Java.Lang.JavaSystem.CurrentTimeMillis() + (long)Math.Ceiling(delay.TotalMilliseconds);

        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        var pending = TickIntent(context);
        // USE_EXACT_ALARM makes this always true on Android 13+, and SCHEDULE_EXACT_ALARM is granted
        // by default on 12; the inexact fallback only guards against a user revoking it.
        var exact = !OperatingSystem.IsAndroidVersionAtLeast(31) || alarms.CanScheduleExactAlarms();
        if (exact) alarms.SetExact(AlarmType.Rtc, at, pending);
        else alarms.Set(AlarmType.Rtc, at, pending);

        var serviceTime = PakistanTime.ToLocal(view.AsOf + delay);
        Log.Info(Tag, $"{reason}; next {(exact ? "exact" : "INEXACT")} refresh in {delay.TotalSeconds:0.0} s (service time {serviceTime:HH:mm:ss})");
    }

    /// <summary>Cancels the booked refresh, for when the last widget is removed.</summary>
    public static void Cancel(Context context, string reason)
    {
        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        alarms.Cancel(TickIntent(context));
        Log.Info(Tag, $"{reason}; no refresh booked");
    }

    /// <summary>
    /// Every widget of this app on the home screen, by provider. Asking the system for our
    /// providers means a new widget class (WID-2 to WID-8) is picked up with no list to maintain.
    /// </summary>
    public static IReadOnlyList<(ComponentName Provider, int[] Ids)> PlacedWidgets(Context context)
    {
        var manager = AppWidgetManager.GetInstance(context)!;
        var providers = manager.GetInstalledProvidersForPackage(context.PackageName!, null) ?? [];
        return providers
            .Select(info => info.Provider!)
            .Select(provider => (provider, manager.GetAppWidgetIds(provider) ?? []))
            .Where(p => p.Item2.Length > 0)
            .ToList();
    }

    // One PendingIntent (same request code, FLAG_UPDATE_CURRENT), so a new booking replaces the old.
    private static PendingIntent TickIntent(Context context) =>
        PendingIntent.GetBroadcast(context, 0, new Intent(context, typeof(WidgetTickReceiver)),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
}

/// <summary>Receives the refresh alarm booked by <see cref="WidgetScheduler"/>.</summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.WidgetTickReceiver", Exported = false)]
public sealed class WidgetTickReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is not null) WidgetScheduler.RefreshAll(context, "tick");
    }
}

/// <summary>
/// Rebooks the refresh, and the notification alarm, after events that drop or invalidate them: a
/// restart (alarms don't survive one), the user changing the time or time zone, and an app update
/// (which cancels the app's alarms).
/// These are system broadcasts, so the receiver needn't be exported.
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.WidgetSystemReceiver", Exported = false)]
[IntentFilter([Intent.ActionBootCompleted])]
[IntentFilter([Intent.ActionTimeChanged])]
[IntentFilter([Intent.ActionTimezoneChanged])]
[IntentFilter([Intent.ActionMyPackageReplaced])]
public sealed class WidgetSystemReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null) return;
        WidgetScheduler.RefreshAll(context, intent?.Action ?? "system");
        // The notification alarm is dropped by the same events (NTF-8).
        Notifications.NotificationScheduler.Sync(context, intent?.Action ?? "system");
    }
}

/// <summary>
/// Base class for every home-screen widget. A provider is a <c>BroadcastReceiver</c> the launcher
/// talks to; it never draws itself, it sends a <c>RemoteViews</c> description. This base keeps the
/// refresh alarm booked while any widget is placed.
/// </summary>
public abstract class AppWidget : AppWidgetProvider
{
    /// <summary>Draws the given widgets of this provider.</summary>
    protected abstract void Update(Context context, AppWidgetManager manager, int[] ids);

    public sealed override void OnUpdate(Context? context, AppWidgetManager? manager, int[]? ids)
    {
        if (context is null || manager is null || ids is null) return;
        Update(context, manager, ids);
    }

    /// <summary>The first widget of this kind was added: make sure the refresh is booked.</summary>
    public override void OnEnabled(Context? context)
    {
        base.OnEnabled(context);
        if (context is not null) WidgetScheduler.ScheduleNext(context, $"{GetType().Name} added");
    }

    /// <summary>The last widget of this kind was removed: stop refreshing if no other kind is placed.</summary>
    public override void OnDisabled(Context? context)
    {
        base.OnDisabled(context);
        if (context is not null) WidgetScheduler.ScheduleNext(context, $"last {GetType().Name} removed");
    }
}
