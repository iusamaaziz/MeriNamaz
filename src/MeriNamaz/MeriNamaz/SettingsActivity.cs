using Android.Content;
using Android.Content.PM;
using Android.Views;
using Android.Widget;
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
/// </summary>
[Activity(Label = "@string/settings")]
public class SettingsActivity : AppActivity
{
    private const int AskCode = 11;
    private const int PickCityCode = 12;

    private Switch _ending = null!, _gentle = null!;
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
        _binding = false;
        _ending.Enabled = _gentle.Enabled = canPost;
        FindViewById(Resource.Id.ending_row)!.Alpha = FindViewById(Resource.Id.gentle_row)!.Alpha = canPost ? 1f : 0.5f;
        _permissionRow.Visibility = canPost ? ViewStates.Gone : ViewStates.Visible;
    }

    private void Save()
    {
        if (_binding) return;
        var store = MainApplication.NotificationStore;
        store.SaveNotificationSettings(store.GetNotificationSettings() with { EndingSoon = _ending.Checked, GentleReminders = _gentle.Checked });
        NotificationScheduler.Sync(this, "settings changed"); // books or cancels, and removes what is now off
    }

    private void Allow()
    {
        if (NotificationPermission.CanAsk(this))
            NotificationPermission.Request(this, AskCode);
        else
            NotificationPermission.OpenSystemPage(this); // Bind runs again in OnResume on return
    }
}
