using Android.Content;
using Android.Content.PM;
using Android.Widget;
using MeriNamaz.Notifications;

namespace MeriNamaz;

/// <summary>
/// Onboarding step 2 (NTF-7, decision 9): explains the two notifications and asks for the
/// permission once. "اجازت دیں" shows Android's dialog; "ابھی نہیں" (or Back) goes on without it,
/// and Settings (NTF-11) can turn it on later. Below Android 13 there is no dialog, so the step only
/// explains and its button says "ٹھیک ہے". Either way it then opens Today with the ONB-2 widget
/// offer, so two system sheets never appear at once.
/// </summary>
[Activity(Label = "@string/app_name")]
public class NotificationStepActivity : AppActivity
{
    private const int AskCode = 7;
    private bool _done;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_notification_step);

        var allow = FindViewById<Button>(Resource.Id.allow_button)!;
        var notNow = FindViewById<Button>(Resource.Id.not_now_button)!;

        if (NotificationPermission.IsRuntime && !NotificationPermission.CanPost(this))
        {
            allow.Click += (_, _) => NotificationPermission.Request(this, AskCode);
            notNow.Click += (_, _) => OpenToday();
        }
        else
        {
            // Below Android 13, or already allowed: nothing to ask.
            allow.SetText(Resource.String.notify_ok);
            allow.Click += (_, _) => OpenToday();
            notNow.Visibility = Android.Views.ViewStates.Gone;
        }

        // Back means "not now". From Android 13 apps that target 33+ get Back through a callback
        // (predictive back); OnBackPressed below covers older versions.
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, new BackCallback(OpenToday));
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode != AskCode) return;
        // Allowed: book today's notifications now, not at the next app start.
        Notifications.NotificationScheduler.Sync(this, "permission answered in onboarding");
        OpenToday(); // allowed or not, onboarding goes on
    }

#pragma warning disable CS0672, CA1422 // OnBackPressed is obsolete from API 33, where the callback above is used
    public override void OnBackPressed() => OpenToday();
#pragma warning restore CS0672, CA1422

    private void OpenToday()
    {
        if (_done)
            return;
        _done = true;
        var today = new Intent(this, typeof(MainActivity))
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTask)
            .PutExtra(MainActivity.SuggestWidgetExtra, true); // ONB-2: offer the widget once
        StartActivity(today);
        Finish();
    }

    private sealed class BackCallback(Action onBack) : Java.Lang.Object, Android.Window.IOnBackInvokedCallback
    {
        public void OnBackInvoked() => onBack();
    }
}
