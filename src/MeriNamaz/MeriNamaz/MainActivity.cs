using Android.Content;
using Android.Widget;
using MeriNamaz.Core;
using MeriNamaz.Views;
using MeriNamaz.Widgets;

namespace MeriNamaz;

/// <summary>
/// Today, the screen people use every day, and the app's entry point. With no profile it hands
/// over to onboarding; otherwise it draws <see cref="IDayService.GetToday"/>.
/// <para>
/// The activity keeps no state of its own: everything comes from the day service, which lives
/// in <see cref="MainApplication"/> for the whole process. So when Android recreates the
/// activity (rotation, coming back from another app), it just draws again from the service.
/// </para>
/// <para>
/// The fixed <c>Name</c> keeps the component name stable (.NET otherwise generates a hashed
/// <c>crc64…</c> Java name), so launcher icons and widget taps (WID-3) keep working after a refactor.
/// </para>
/// </summary>
[Activity(Name = "com.usamaaziz.merinamaz.MainActivity", Label = "@string/app_name", MainLauncher = true)]
public class MainActivity : AppActivity
{
    private static IDayService Days => MainApplication.DayService;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (RouteToOnboardingIfNeeded())
            return;

        SetContentView(Resource.Layout.activity_today);
        CreateRows();

        // Opened from a widget: focus its prayer once drawn. Not again when Android recreates the
        // screen (rotation), which replays the same intent.
        if (savedInstanceState is null)
            _focus = WidgetLaunch.Read(Intent);
    }

    /// <summary>A widget tapped while Today is already open: Android reuses this screen and hands it the new intent.</summary>
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Intent = intent;
        _focus = WidgetLaunch.Read(intent);
    }

    protected override void OnResume()
    {
        base.OnResume();
        if (RouteToOnboardingIfNeeded())
            return;

        // Like subscribing to an event while a page is visible: changes made elsewhere (a widget,
        // the debug switch) redraw the screen at once.
        Days.Changed += OnDaysChanged;
        Render();
    }

    protected override void OnPause()
    {
        Days.Changed -= OnDaysChanged;
        base.OnPause();
    }

    private void OnDaysChanged(object? sender, EventArgs e) => RunOnUiThread(() =>
    {
        if (!IsFinishing && !RouteToOnboardingIfNeeded())
            Render();
    });

    private void Render()
    {
        var day = Days.GetToday();

        FindViewById<TextView>(Resource.Id.greeting)!.Text = GetString(Resource.String.greeting, new Java.Lang.String(day.Name ?? ""));
        FindViewById<TextView>(Resource.Id.day_date)!.Text =
            day.IsToday ? GetString(Resource.String.today_date, new Java.Lang.String(day.DateText)) : day.DateText;

        // Arrows grey out when there is no day that way; PAST-1 makes them move between days.
        FindViewById(Resource.Id.previous_day)!.Enabled = day.CanGoBack;
        FindViewById(Resource.Id.next_day)!.Enabled = day.CanGoForward;

        FindViewById<HeroCardView>(Resource.Id.hero)!.Bind(day);

        for (var i = 0; i < _rows.Length; i++)
            _rows[i].Bind(day.Rows[i], day.IsExcused);

        if (_focus is { } focus)
        {
            _focus = null;
            // The day's own current row wins: the widget's extra can be up to a minute old.
            FocusRow(day.CurrentRow?.Prayer ?? focus);
        }
    }

    private Prayer? _focus;

    /// <summary>
    /// Scrolls the prayer's row into view and briefly flashes it (TASKS.md WID-3). The row already
    /// shows its current-prayer border; the flash shows where the eye should go.
    /// </summary>
    private void FocusRow(Prayer prayer)
    {
        var row = _rows[(int)prayer];
        var scroll = FindViewById<ScrollView>(Resource.Id.today_scroll)!;
        // Wait for layout, so the row has its final position.
        scroll.Post(() =>
        {
            var rect = new Android.Graphics.Rect();
            row.GetDrawingRect(rect);
            scroll.OffsetDescendantRectToMyCoords(row, rect);
            scroll.SmoothScrollTo(0, Math.Max(0, rect.Top - scroll.Height / 3));
            row.Alpha = 0.35f;
            row.Animate()!.Alpha(1f).SetStartDelay(150).SetDuration(700).Start();
        });
    }

    private PrayerRowView[] _rows = [];

    /// <summary>Five fixed rows, Fajr at the top; no list adapter is needed for five items.</summary>
    private void CreateRows()
    {
        var container = FindViewById<LinearLayout>(Resource.Id.rows_container)!;
        var gap = Resources!.GetDimensionPixelSize(Resource.Dimension.row_gap);
        _rows = Enum.GetValues<Prayer>().Select(_ =>
        {
            var row = new PrayerRowView(this);
            row.ActionTapped += OnRowAction;
            container.AddView(row, new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MatchParent, LinearLayout.LayoutParams.WrapContent)
            {
                BottomMargin = gap,
            });
            return row;
        }).ToArray();
    }

    /// <summary>Taps on a row's button or link. Recording and undo are wired in TODAY-6 and TODAY-7.</summary>
    private void OnRowAction(Prayer prayer, RowAction action)
    {
    }

    /// <summary>
    /// Opens onboarding as a fresh task (so Back can't return here) and closes Today, when there
    /// is no profile yet. Returns true if it did.
    /// </summary>
    private bool RouteToOnboardingIfNeeded()
    {
        if (Days.GetProfile() is not null)
            return false;

        StartActivity(new Intent(this, typeof(OnboardingActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTask));
        Finish();
        return true;
    }
}
