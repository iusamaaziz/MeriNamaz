using Android.Content;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// A widget tap opens Today with the prayer the widget shows in focus (PRD, "Home-screen widget":
/// "Tapping anywhere opens the app on Today with the current prayer focused"; TASKS.md WID-3).
/// The tap carries that prayer as an extra, like a query-string parameter on a deep link.
/// </summary>
public static class WidgetLaunch
{
    public const string ExtraPrayer = "com.usamaaziz.merinamaz.extra.PRAYER";

    /// <summary>
    /// The prayer the widget is about: the one in its window, Zuhr in the gap and at zawal (the
    /// next prayer), Isha after midnight. None in the sunrise period, when no prayer is due.
    /// </summary>
    public static Prayer? FocusFor(DayView day) => day.Moment switch
    {
        Moment.InWindow w => w.Prayer,
        Moment.Gap g => g.Next,
        Moment.Makrooh { Kind: MakroohKind.Zawal } => Prayer.Zuhr,
        Moment.AfterMidnight => Prayer.Isha,
        _ => null,
    };

    /// <summary>
    /// The tap: opens Today, or brings it forward if it's already open (then Today gets the new
    /// intent in <c>OnNewIntent</c> instead of being created again). Works whether or not the app
    /// is running, because a PendingIntent is held by the system, not by our process.
    /// </summary>
    public static PendingIntent OpenToday(Context context, DayView day)
    {
        var intent = new Intent(context, typeof(MainActivity))
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop | ActivityFlags.SingleTop);
        if (FocusFor(day) is { } prayer)
            intent.PutExtra(ExtraPrayer, (int)prayer);
        // One PendingIntent per app; UpdateCurrent swaps in the latest extra on each redraw.
        return PendingIntent.GetActivity(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }

    /// <summary>The prayer a widget tap asked to focus, or null if Today wasn't opened from a widget.</summary>
    public static Prayer? Read(Intent? intent)
    {
        if (intent is null || !intent.HasExtra(ExtraPrayer)) return null;
        var value = intent.GetIntExtra(ExtraPrayer, -1);
        return Enum.IsDefined(typeof(Prayer), value) ? (Prayer)value : null;
    }
}
