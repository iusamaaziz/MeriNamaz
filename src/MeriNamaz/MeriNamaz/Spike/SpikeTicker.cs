// SPK-2 spike (throwaway): a receiver that logs a tick and books the next one at the next minute,
// with a non-wakeup exact alarm, the way the widget's countdown will refresh (WID-1).
//   adb shell am start -n com.usamaaziz.merinamaz/.SpikeTickActivity --es tick start|stop
//   adb logcat -s MeriNamaz.Tick
// Remove when WID-1 lands (see docs/spikes/alarms.md).
//
// .NET view: AlarmManager is the OS's timer service, like a scheduled job outside your process.
// When it fires it sends our PendingIntent (a pre-authorised message) to the receiver, starting
// the process if it isn't running. "Rtc" means wall-clock time and non-wakeup: if the phone is
// asleep the alarm waits until something else wakes it, so the countdown costs no battery.

using Android.Content;
using Android.OS;
using Android.Util;

namespace MeriNamaz.Spike;

[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.SpikeTickReceiver", Exported = false)]
public sealed class SpikeTickReceiver : BroadcastReceiver
{
    public const string Tag = "MeriNamaz.Tick";
    private const string Prefs = "spike_tick";

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null) return;
        var now = Java.Lang.JavaSystem.CurrentTimeMillis();
        var due = intent.GetLongExtra("due", now);
        var prefs = context.GetSharedPreferences(Prefs, FileCreationMode.Private)!;
        var count = prefs.GetInt("count", 0) + 1;
        prefs.Edit()!.PutInt("count", count)!.Apply();

        var power = (PowerManager)context.GetSystemService(Context.PowerService)!;
        Log.Info(Tag, $"tick {count}: due {Time(due)}, fired {Time(now)}, late {(now - due) / 1000.0:0.0} s, screen {(power.IsInteractive ? "on" : "off")}");
        Schedule(context);
    }

    /// <summary>Books one alarm at the start of the next minute, replacing any earlier one.</summary>
    public static void Schedule(Context context)
    {
        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        var now = Java.Lang.JavaSystem.CurrentTimeMillis();
        var next = (now / 60_000 + 1) * 60_000;
        var pending = Pending(context, next);

        // Android 12+ can revoke exact alarms; with USE_EXACT_ALARM on 13+ it shouldn't happen.
        var exact = !OperatingSystem.IsAndroidVersionAtLeast(31) || alarms.CanScheduleExactAlarms();
        if (exact) alarms.SetExact(AlarmType.Rtc, next, pending);
        else alarms.Set(AlarmType.Rtc, next, pending);
        Log.Info(Tag, $"next {(exact ? "exact" : "INEXACT")} alarm at {Time(next)}");
    }

    public static void Cancel(Context context)
    {
        var alarms = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        alarms.Cancel(Pending(context, 0));
        context.GetSharedPreferences(Prefs, FileCreationMode.Private)!.Edit()!.Clear()!.Apply();
        Log.Info(Tag, "stopped");
    }

    // FLAG_UPDATE_CURRENT keeps a single PendingIntent (same request code), so a new booking replaces the old one.
    private static PendingIntent Pending(Context context, long due) =>
        PendingIntent.GetBroadcast(context, 0,
            new Intent(context, typeof(SpikeTickReceiver)).PutExtra("due", due),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

    private static string Time(long ms) =>
        DateTimeOffset.FromUnixTimeMilliseconds(ms).ToOffset(TimeSpan.FromHours(5)).ToString("HH:mm:ss.fff");
}

/// <summary>Starts or stops the spike ticker from adb.</summary>
[Activity(Name = "com.usamaaziz.merinamaz.SpikeTickActivity", Exported = true, NoHistory = true)]
public sealed class SpikeTickActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (Intent?.GetStringExtra("tick") == "stop") SpikeTickReceiver.Cancel(this);
        else SpikeTickReceiver.Schedule(this);
        Finish();
    }
}
