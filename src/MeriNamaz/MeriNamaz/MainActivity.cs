using Android.Content;
using Android.OS;
using Android.Views;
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
        // "ہٹائیں" removes the excused mark from today (the service allows it only for a woman's profile).
        FindViewById(Resource.Id.excused_remove)!.Click += (_, _) => Days.SetExcused(false);

        // Settings (NTF-11): the notification switches.
        FindViewById(Resource.Id.settings_button)!.Click += (_, _) => StartActivity(new Intent(this, typeof(SettingsActivity)));

        // Day navigation (PAST-1): arrows and a horizontal swipe anywhere on the screen.
        FindViewById(Resource.Id.previous_day)!.Click += (_, _) => GoToDay(-1);
        FindViewById(Resource.Id.next_day)!.Click += (_, _) => GoToDay(+1);
        _swipe = new GestureDetector(this, new DaySwipe(this));

        if (savedInstanceState?.ContainsKey(ShownDateKey) == true)
            _shownDate = DateOnly.FromDayNumber(savedInstanceState.GetInt(ShownDateKey));

        // Reopen the question if the activity was recreated (rotation) while it was showing.
        if (savedInstanceState?.ContainsKey(SheetKey) == true)
            _reopenSheetFor = (Prayer)savedInstanceState.GetInt(SheetKey);

        // Just after onboarding (ONB-2): offer to put the main widget on the home screen, once.
        // Not again when Android recreates the screen, which replays the same intent.
        if (savedInstanceState is null && Intent?.GetBooleanExtra(SuggestWidgetExtra, false) == true)
            _suggestWidget = true;

        // Opened from a widget: focus its prayer once drawn. Not again when Android recreates the
        // screen (rotation), which replays the same intent.
        if (savedInstanceState is null)
            _focus = WidgetLaunch.Read(Intent);

        // Opened from the late-prayer question on a notification (NTF-9): ask it here too.
        if (savedInstanceState is null && ReadAskLate(Intent) is { } ask)
            _reopenSheetFor = ask;
    }

    /// <summary>A widget tapped while Today is already open: Android reuses this screen and hands it the new intent.</summary>
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Intent = intent;
        _focus = WidgetLaunch.Read(intent);
        if (_focus is not null)
            _shownDate = null; // a widget always opens today
        if (ReadAskLate(intent) is { } ask)
            _reopenSheetFor = ask;
    }

    /// <summary>Intent extra set by a notification's late-prayer question: open Today asking "وقت پر پڑھی یا قضا؟" for that prayer.</summary>
    public const string AskLateExtra = "ask_late";

    private static Prayer? ReadAskLate(Intent? intent)
    {
        var value = intent?.GetIntExtra(AskLateExtra, -1) ?? -1;
        return Enum.IsDefined(typeof(Prayer), value) ? (Prayer)value : null;
    }

    /// <summary>Intent extra set by onboarding: suggest adding the widget once Today is drawn.</summary>
    public const string SuggestWidgetExtra = "suggest_widget";

    private bool _suggestWidget;

    /// <summary>
    /// Asks the launcher to place the main widget (PRD, "Onboarding": "suggests adding the
    /// widget"). Android shows its own "Add to home screen" dialog with a preview; declining just
    /// closes it. Skipped if the launcher can't pin widgets or one is already placed.
    /// </summary>
    private void SuggestMainWidget()
    {
        var manager = Android.Appwidget.AppWidgetManager.GetInstance(this)!;
        var provider = new ComponentName(this, Java.Lang.Class.FromType(typeof(MainWidget)));
        if (!manager.IsRequestPinAppWidgetSupported || manager.GetAppWidgetIds(provider)?.Length > 0)
            return;
        manager.RequestPinAppWidget(provider, null, null);
    }

    private const string SheetKey = "late_sheet_prayer";
    private LatePrayerSheet? _sheet;
    private Prayer? _reopenSheetFor;

    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        if (_sheet is { IsShowing: true } sheet)
            outState.PutInt(SheetKey, (int)sheet.Prayer);
        if (_shownDate is { } date)
            outState.PutInt(ShownDateKey, date.DayNumber);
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

        if (_suggestWidget)
        {
            _suggestWidget = false;
            SuggestMainWidget();
        }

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

    // ---- Past days (PAST-1) ----

    private const string ShownDateKey = "shown_date";

    /// <summary>The past day on screen, or null for today (the usual case).</summary>
    private DateOnly? _shownDate;

    private GestureDetector _swipe = null!;

    /// <summary>The day to draw: today, or the past day the arrows moved to.</summary>
    private DayView CurrentView()
    {
        if (_shownDate is { } date)
        {
            try
            {
                var past = Days.GetDay(date);
                if (!past.IsToday)
                    return past;
            }
            catch (ArgumentOutOfRangeException)
            {
                // Out of range now (the profile or the debug clock changed): fall back to today.
            }
            _shownDate = null;
        }
        return Days.GetToday();
    }

    /// <summary>Moves one day back (-1) or forward (+1) if the day bar's arrow that way is active.</summary>
    private void GoToDay(int step)
    {
        var day = CurrentView();
        if (step < 0 ? !day.CanGoBack : !day.CanGoForward)
            return;

        var target = day.Date.AddDays(step);
        _shownDate = target >= Days.GetToday().Date ? null : target;
        _sheet?.Dismiss();
        Render();
        FindViewById<ScrollView>(Resource.Id.today_scroll)!.ScrollTo(0, 0);
    }

    public override bool DispatchTouchEvent(MotionEvent? e)
    {
        // Let the swipe detector watch every touch, then deliver it as usual (taps, scrolling).
        if (e is not null && _swipe is not null)
            _swipe.OnTouchEvent(e);
        return base.DispatchTouchEvent(e);
    }

    /// <summary>
    /// A clear horizontal fling changes the day. The layout is right to left, so earlier days lie
    /// to the right, as the previous-day arrow there shows: a finger moving left brings in the
    /// previous day, moving right the next one.
    /// </summary>
    private sealed class DaySwipe(MainActivity screen) : GestureDetector.SimpleOnGestureListener
    {
        public override bool OnFling(MotionEvent? e1, MotionEvent e2, float velocityX, float velocityY)
        {
            if (e1 is null)
                return false;
            var dx = e2.GetX() - e1.GetX();
            var dy = e2.GetY() - e1.GetY();
            var minDistance = 80 * screen.Resources!.DisplayMetrics!.Density;
            if (Math.Abs(dx) < minDistance || Math.Abs(dx) < 2 * Math.Abs(dy))
                return false;

            screen.GoToDay(dx < 0 ? -1 : +1);
            return true;
        }
    }

    private void Render()
    {
        var day = CurrentView();

        FindViewById<TextView>(Resource.Id.greeting)!.Text = GetString(Resource.String.greeting, new Java.Lang.String(day.Name ?? ""));
        FindViewById<TextView>(Resource.Id.city_name)!.Text = day.PlaceName; // the shown day's own city (LOC-5)
        FindViewById<TextView>(Resource.Id.day_date)!.Text =
            day.IsToday ? GetString(Resource.String.today_date, new Java.Lang.String(day.DateText)) : day.DateText;

        // Arrows grey out when there is no day that way.
        FindViewById(Resource.Id.previous_day)!.Enabled = day.CanGoBack;
        FindViewById(Resource.Id.next_day)!.Enabled = day.CanGoForward;

        FindViewById(Resource.Id.lock_banner)!.Visibility = day.IsToday ? ViewStates.Gone : ViewStates.Visible;
        FindViewById<HeroCardView>(Resource.Id.hero)!.Bind(day);

        for (var i = 0; i < _rows.Length; i++)
            _rows[i].Bind(day.Rows[i], day.IsExcused);

        // An excused day (TODAY-10): grey rows and track come from the statuses; the artboard also
        // drops the section title and adds the footer with "ہٹائیں".
        var rowsTitle = FindViewById<TextView>(Resource.Id.rows_title)!;
        rowsTitle.Visibility = day.IsExcused ? ViewStates.Gone : ViewStates.Visible;
        rowsTitle.SetText(day.IsToday ? Resource.String.section_today : Resource.String.section_past);
        FindViewById(Resource.Id.excused_footer)!.Visibility =
            day.IsExcused && day.IsToday ? ViewStates.Visible : ViewStates.Gone;

        ScheduleNextRedraw(day);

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
