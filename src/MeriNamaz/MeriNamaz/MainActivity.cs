using Android.Content;
using Android.OS;
using Android.Widget;
using MeriNamaz.Core;
using MeriNamaz.Views;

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

        // Reopen the question if the activity was recreated (rotation) while it was showing.
        if (savedInstanceState?.ContainsKey(SheetKey) == true)
            _reopenSheetFor = (Prayer)savedInstanceState.GetInt(SheetKey);
    }

    private const string SheetKey = "late_sheet_prayer";
    private LatePrayerSheet? _sheet;
    private Prayer? _reopenSheetFor;

    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        if (_sheet is { IsShowing: true } sheet)
            outState.PutInt(SheetKey, (int)sheet.Prayer);
    }

    protected override void OnDestroy()
    {
        _sheet?.Dismiss();
        base.OnDestroy();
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

        if (_reopenSheetFor is { } prayer)
        {
            _reopenSheetFor = null;
            AskOnTimeOrQaza(prayer);
        }
    }

    protected override void OnPause()
    {
        Days.Changed -= OnDaysChanged;
        _ticker.RemoveCallbacksAndMessages(null);
        base.OnPause();
    }

    // Live refresh while Today is visible (TODAY-8): a UI-thread timer, like a DispatcherTimer,
    // that fires at the next whole minute or at the next boundary (DayView.NextRefreshAt),
    // whichever is first: the same rule the widgets use (WidgetRefresh). Each redraw schedules
    // the next one, so crossing sunset or Fajr updates the screen without reopening it.
    private readonly Handler _ticker = new(Looper.MainLooper!);

    private void ScheduleNextRedraw(DayView day)
    {
        _ticker.RemoveCallbacksAndMessages(null);
        if (!day.IsToday)
            return; // a past day never changes on its own
        var delay = WidgetRefresh.DelayAfter(day) + TimeSpan.FromMilliseconds(50); // land just after, not before
        _ticker.PostDelayed(Render, (long)delay.TotalMilliseconds);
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

        ScheduleNextRedraw(day);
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

    /// <summary>
    /// Taps on a row's button or link (PRD, "Recording rules"). The service decides what a tap
    /// means: inside the window it records on time at once; after it, the answer to
    /// "وقت پر پڑھی یا قضا؟" is needed first; "واپس" undoes a record. Every change raises
    /// <c>Changed</c>, which redraws this screen (and, from WID-4, the widgets).
    /// </summary>
    private void OnRowAction(Prayer prayer, RowAction action)
    {
        switch (action)
        {
            case RowAction.Record:
            case RowAction.RecordLate:
                if (Days.Record(prayer) == RecordResult.NeedsOnTimeOrQazaAnswer)
                    AskOnTimeOrQaza(prayer);
                break;
            case RowAction.Undo:
                // "واپس" fixes a mis-tap: the prayer goes back to Current inside its window, or
                // to Missed after it. No confirmation, as in the artboard: the button is right
                // there to record it again.
                Days.Undo(prayer);
                break;
        }
    }

    private void AskOnTimeOrQaza(Prayer prayer)
    {
        var row = Days.GetToday().Rows[(int)prayer];
        if (row.Action != RowAction.RecordLate)
            return; // the day moved on (e.g. past Fajr) since the tap

        _sheet?.Dismiss();
        _sheet = new LatePrayerSheet(this, row, answer => Days.Record(prayer, answer));
        _sheet.Show();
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
