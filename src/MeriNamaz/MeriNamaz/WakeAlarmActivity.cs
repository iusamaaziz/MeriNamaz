using Android.Content;
using Android.OS;
using Android.Views;
using Android.Widget;
using MeriNamaz.Core;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Notifications;

namespace MeriNamaz;

/// <summary>
/// The Fajr wake alarm's full-screen page (M11, SLP-6), shown over the lock screen by the ringing
/// notification's full-screen intent, like the phone's clock app (Usama's yes to
/// <c>USE_FULL_SCREEN_INTENT</c>, 12 Dec). The notification does the ringing; this page only shows the
/// time and the same two buttons, and closes when the ringing stops for any reason (a button here or on
/// the notification, Fajr recorded, or 10 minutes).
/// </summary>
[Activity(Label = "@string/channel_wake_name", Exported = false, ExcludeFromRecents = true, LaunchMode = Android.Content.PM.LaunchMode.SingleInstance, TaskAffinity = "")]
public sealed class WakeAlarmActivity : AppActivity
{
    private const string ExtraDay = "prayer_day";

    /// <summary>The page for the Fajr of <paramref name="day"/>.</summary>
    public static Intent For(Context context, DateOnly day) => new Intent(context, typeof(WakeAlarmActivity))
        .AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop | ActivityFlags.SingleTop)
        .PutExtra(ExtraDay, day.DayNumber);

    private DateOnly _day;
    private readonly Handler _handler = new(Looper.MainLooper!);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // Over the lock screen, and turn the screen on (window flags below Android 8.1).
        if (OperatingSystem.IsAndroidVersionAtLeast(27))
        {
            SetShowWhenLocked(true);
            SetTurnScreenOn(true);
        }
        else
        {
#pragma warning disable CA1422 // the only way on Android 8.0
            Window!.AddFlags(WindowManagerFlags.ShowWhenLocked | WindowManagerFlags.TurnScreenOn);
#pragma warning restore CA1422
        }
        Window!.AddFlags(WindowManagerFlags.KeepScreenOn);

        // Teal behind the system bars too, with light bar icons (AppActivity sets dark ones).
        Window.SetBackgroundDrawableResource(Resource.Color.hero);
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
            Window.InsetsController?.SetSystemBarsAppearance(0,
                (int)(WindowInsetsControllerAppearance.LightStatusBars | WindowInsetsControllerAppearance.LightNavigationBars));
        else
            Window.DecorView.SystemUiFlags &= ~(SystemUiFlags.LightStatusBar | SystemUiFlags.LightNavigationBar);

        SetContentView(Resource.Layout.activity_wake_alarm);
        FindViewById(Resource.Id.wake_dismiss)!.Click += (_, _) => WakeAlarm.OnDismiss(this);
        FindViewById(Resource.Id.wake_snooze)!.Click += (_, _) => WakeAlarm.OnSnooze(this, _day);
        WakeAlarm.RingingStopped += Close;
        Bind(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Bind(intent); // the snoozed ring reuses this page
    }

    private void Bind(Intent? intent)
    {
        _day = DateOnly.FromDayNumber(intent?.GetIntExtra(ExtraDay, 0) ?? 0);
        var fajr = DayWindows.For(_day, MainApplication.Calculator).Fajr;
        var content = NotificationText.WakeAlarm(fajr);
        var now = MainApplication.Clock.UtcNow;
        FindViewById<TextView>(Resource.Id.wake_clock)!.Text = UrduFormat.Time(now);
        FindViewById<TextView>(Resource.Id.wake_title)!.Text = content.Title;
        FindViewById<TextView>(Resource.Id.wake_body)!.Text = content.Body;
        FindViewById(Resource.Id.wake_snooze)!.Visibility =
            WakeAlarmPlanner.SnoozeUntil(fajr, now) is null ? ViewStates.Gone : ViewStates.Visible;

        // Android removes the notification after 10 minutes without telling the app; close with it.
        _handler.RemoveCallbacksAndMessages(null);
        _handler.PostDelayed(Finish, (long)WakeAlarmPlanner.RingFor.TotalMilliseconds);
    }

    private void Close() => RunOnUiThread(Finish);

    protected override void OnDestroy()
    {
        WakeAlarm.RingingStopped -= Close;
        _handler.RemoveCallbacksAndMessages(null);
        base.OnDestroy();
    }
}
