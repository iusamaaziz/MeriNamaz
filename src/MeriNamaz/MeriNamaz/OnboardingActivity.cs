using Android.Content;
using MeriNamaz.Core;

namespace MeriNamaz;

/// <summary>
/// Placeholder for onboarding (ONB-1 builds the real screen). Shown when there is no profile.
/// As soon as a profile exists (for now only through the debug switch, e.g. <c>--es scenario week</c>)
/// it opens Today in a fresh task, so Back from Today leaves the app instead of returning here.
/// </summary>
[Activity(Label = "@string/app_name")]
public class OnboardingActivity : AppActivity
{
    private static IDayService Days => MainApplication.DayService;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.activity_onboarding);
    }

    protected override void OnResume()
    {
        base.OnResume();
        Days.Changed += OnDaysChanged;
        OpenTodayIfOnboarded();
    }

    protected override void OnPause()
    {
        Days.Changed -= OnDaysChanged;
        base.OnPause();
    }

    private void OnDaysChanged(object? sender, EventArgs e) => RunOnUiThread(OpenTodayIfOnboarded);

    private void OpenTodayIfOnboarded()
    {
        if (IsFinishing || Days.GetProfile() is null)
            return;

        StartActivity(new Intent(this, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTask));
        Finish();
    }
}
