using Android.Content;
using Android.Content.PM;
using Android.Views;
using Android.Widget;
using MeriNamaz.Core;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Notifications;

namespace MeriNamaz;

/// <summary>
/// Settings (NTF-11, decision 15; LOC-5): the city ("شہر: …", which opens the city picker; a new
/// city applies from the current prayer day, decision 22) and the notification part of the phase-2
/// Settings screen, brought forward. Two switches, "ending soon" and gentle reminders, stored in SQLite (NTF-2); turning
/// one off cancels what was booked. When the app may not post, a row offers "اجازت دیں": Android's
/// dialog while it will still show, otherwise the app's page in system Settings (after two denials
/// Android stops asking). The switches are greyed out until then.
/// <para>
/// Sleep and Fajr (M11, SLP-5): the bedtime switch with tonight's time, the sleep target and wake
/// time as choice chips (like a radio group), and the Fajr wake alarm switch. The sleep target only
/// drives bedtime, so it greys out with it. Every change saves and replans. Settings is the only place
/// for these: Today shows no offer card.
/// </para>
/// </summary>
[Activity(Label = "@string/settings")]
public class SettingsActivity : AppActivity
{
    private const int AskCode = 11;
    private const int PickCityCode = 12;

    private Switch _ending = null!, _gentle = null!, _bedtime = null!, _alarm = null!;
    private TextView _bedtimeSub = null!, _targetValue = null!, _wakeValue = null!;
    private readonly List<(TextView Chip, int Minutes)> _targetChips = [], _wakeChips = [];
    private View _permissionRow = null!;
    private bool _binding;
    private bool _couldPost;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_settings);

        _ending = FindViewById<Switch>(Resource.Id.ending_switch)!;
        _gentle = FindViewById<Switch>(Resource.Id.gentle_switch)!;
        _permissionRow = FindViewById(Resource.Id.permission_row)!;

        FindViewById(Resource.Id.back_button)!.Click += (_, _) => Finish();
        FindViewById(Resource.Id.ending_row)!.Click += (_, _) => { if (_ending.Enabled) _ending.Toggle(); };
        FindViewById(Resource.Id.gentle_row)!.Click += (_, _) => { if (_gentle.Enabled) _gentle.Toggle(); };
        _ending.CheckedChange += (_, _) => Save();
        _gentle.CheckedChange += (_, _) => Save();

        _bedtime = FindViewById<Switch>(Resource.Id.bedtime_switch)!;
        _alarm = FindViewById<Switch>(Resource.Id.alarm_switch)!;
        _bedtimeSub = FindViewById<TextView>(Resource.Id.bedtime_sub)!;
        _targetValue = FindViewById<TextView>(Resource.Id.target_value)!;
        _wakeValue = FindViewById<TextView>(Resource.Id.wake_value)!;
        FindViewById(Resource.Id.bedtime_row)!.Click += (_, _) => { if (_bedtime.Enabled) _bedtime.Toggle(); };
        FindViewById(Resource.Id.alarm_row)!.Click += (_, _) => { if (_alarm.Enabled) _alarm.Toggle(); };
        _bedtime.CheckedChange += (_, _) => Save();
        _alarm.CheckedChange += (_, _) => Save();
        AddChips(FindViewById<LinearLayout>(Resource.Id.target_chips)!, _targetChips, NotificationSettings.SleepTargetChoices, TargetLabel,
            m => SaveSleep(s => s with { SleepTargetMinutes = m }));
        AddChips(FindViewById<LinearLayout>(Resource.Id.wake_chips)!, _wakeChips, NotificationSettings.WakeOffsetChoices, WakeLabel,
            m => SaveSleep(s => s with { WakeOffsetMinutes = m }));
        FindViewById(Resource.Id.allow_button)!.Click += (_, _) => Allow();
        FindViewById(Resource.Id.city_row)!.Click += (_, _) =>
            CityPickerActivity.Pick(this, PickCityCode, MainApplication.DayService.GetLocation().PlaceId);
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == PickCityCode && CityPickerActivity.Picked(resultCode, data) is { } place)
            MainApplication.DayService.SetLocation(place); // raises Changed: widgets and notifications follow
    }

    protected override void OnResume()
    {
        base.OnResume();
        var before = _couldPost;
        Bind(); // the permission may have changed in system Settings meanwhile
        if (_couldPost != before)
            NotificationScheduler.Sync(this, "notification permission changed");
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode != AskCode) return;
        Bind();
        NotificationScheduler.Sync(this, "permission answered");
    }

    private void Bind()
    {
        var city = MainApplication.DayService.GetLocation().UrduName;
        FindViewById<TextView>(Resource.Id.city_value)!.Text = GetString(Resource.String.settings_city, new Java.Lang.String(city));
        FindViewById<TextView>(Resource.Id.footer)!.Text = GetString(Resource.String.onboarding_footer, new Java.Lang.String(city));

        var settings = MainApplication.NotificationStore.GetNotificationSettings();
        var canPost = NotificationPermission.CanPost(this);
        _couldPost = canPost;
        _binding = true;
        _ending.Checked = settings.EndingSoon;
        _gentle.Checked = settings.GentleReminders;
        _bedtime.Checked = settings.Bedtime;
        _alarm.Checked = settings.WakeAlarm;
        _binding = false;
        _ending.Enabled = _gentle.Enabled = _bedtime.Enabled = _alarm.Enabled = canPost;
        FindViewById(Resource.Id.ending_row)!.Alpha = FindViewById(Resource.Id.gentle_row)!.Alpha =
            FindViewById(Resource.Id.bedtime_row)!.Alpha = FindViewById(Resource.Id.alarm_row)!.Alpha = canPost ? 1f : 0.5f;
        _permissionRow.Visibility = canPost ? ViewStates.Gone : ViewStates.Visible;
        BindSleep(settings, canPost);
    }

    /// <summary>Tonight's bedtime, the chosen chips and the wake time, from the saved settings.</summary>
    private void BindSleep(NotificationSettings settings, bool canPost)
    {
        var windows = DayWindows.At(MainApplication.Clock.UtcNow, MainApplication.Calculator); // the chosen city (M12)
        var night = BedtimePlanner.Night(windows, settings);
        var sub = GetString(Resource.String.settings_bedtime_sub);
        _bedtimeSub.Text = settings.Bedtime
            ? sub + " " + GetString(Resource.String.settings_bedtime_tonight, new Java.Lang.String(UrduFormat.Isolate(UrduFormat.Time(night.At))))
            : sub;

        foreach (var (chip, minutes) in _targetChips)
            chip.Selected = minutes == settings.SleepTargetMinutes;
        _targetValue.Text = UrduFormat.SleepHours(settings.SleepTarget);
        var targetOn = canPost && settings.Bedtime;
        FindViewById(Resource.Id.target_block)!.Alpha = targetOn ? 1f : 0.5f;
        foreach (var (chip, _) in _targetChips)
            chip.Enabled = targetOn;

        foreach (var (chip, minutes) in _wakeChips)
            chip.Selected = minutes == settings.WakeOffsetMinutes;
        var wake = new Java.Lang.String(UrduFormat.Isolate(UrduFormat.Time(night.WakeAt)));
        _wakeValue.Text = settings.WakeOffsetMinutes == 0
            ? GetString(Resource.String.settings_wake_at_start, wake)
            : GetString(Resource.String.settings_wake_after, Java.Lang.Integer.ValueOf(settings.WakeOffsetMinutes), wake);
    }

    private static string TargetLabel(Context context, int minutes) => // "6½": isolated, or RTL shows "½6"
        UrduFormat.Isolate((minutes / 60).ToString(System.Globalization.CultureInfo.InvariantCulture) + (minutes % 60 == 30 ? "½" : ""));

    private static string WakeLabel(Context context, int minutes) =>
        minutes == 0 ? context.GetString(Resource.String.settings_wake_now) : context.GetString(Resource.String.settings_minutes, Java.Lang.Integer.ValueOf(minutes));

    /// <summary>One chip per choice, in order (right to left in RTL); a tap picks it.</summary>
    private void AddChips(LinearLayout row, List<(TextView, int)> chips, IReadOnlyList<int> choices, Func<Context, int, string> label, Action<int> pick)
    {
        var res = Resources!;
        foreach (var minutes in choices)
        {
            var chip = new TextView(this)
            {
                Text = label(this, minutes),
                Gravity = GravityFlags.Center,
                Clickable = true,
                Focusable = true,
            };
            chip.SetBackgroundResource(Resource.Drawable.bg_chip);
            chip.SetTextColor(res.GetColorStateList(Resource.Color.chip_text, Theme));
            chip.SetTextSize(Android.Util.ComplexUnitType.Px, res.GetDimension(Resource.Dimension.text_body_small));
            chip.SetMinWidth(res.GetDimensionPixelSize(Resource.Dimension.chip_choice_min_width));
            var pad = res.GetDimensionPixelSize(Resource.Dimension.chip_padding_horizontal);
            chip.SetPadding(pad, 0, pad, 0);
            chip.SetIncludeFontPadding(false);
            var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, res.GetDimensionPixelSize(Resource.Dimension.chip_choice_height));
            lp.MarginEnd = res.GetDimensionPixelSize(Resource.Dimension.chip_choice_gap);
            chip.LayoutParameters = lp;
            chip.Click += (_, _) => pick(minutes);
            row.AddView(chip);
            chips.Add((chip, minutes));
        }
    }

    /// <summary>Saves one sleep choice, redraws, and replans the notifications.</summary>
    private void SaveSleep(Func<NotificationSettings, NotificationSettings> change)
    {
        var store = MainApplication.NotificationStore;
        store.SaveNotificationSettings(change(store.GetNotificationSettings()));
        NotificationScheduler.Sync(this, "sleep settings changed");
        Bind();
    }

    private void Save()
    {
        if (_binding) return;
        var store = MainApplication.NotificationStore;
        store.SaveNotificationSettings(store.GetNotificationSettings() with
        {
            EndingSoon = _ending.Checked,
            GentleReminders = _gentle.Checked,
            Bedtime = _bedtime.Checked,
            WakeAlarm = _alarm.Checked,
        });
        NotificationScheduler.Sync(this, "settings changed"); // books or cancels, and removes what is now off
        BindSleep(store.GetNotificationSettings(), NotificationPermission.CanPost(this));
    }

    private void Allow()
    {
        if (NotificationPermission.CanAsk(this))
            NotificationPermission.Request(this, AskCode);
        else
            NotificationPermission.OpenSystemPage(this); // Bind runs again in OnResume on return
    }
}
