namespace MeriNamaz.Core.Engine;

/// <summary>What a tap on a prayer should do (PRD, "Recording rules").</summary>
public enum TapOutcome
{
    /// <summary>Inside the window: record on time at once, no question.</summary>
    RecordOnTime = 0,

    /// <summary>After the window, still on the current prayer day: ask "وقت پر پڑھی یا قضا؟" first.</summary>
    AskOnTimeOrQaza = 1,

    /// <summary>Upcoming, already recorded, an excused day, or a past prayer day.</summary>
    NotAllowed = 2,
}

/// <summary>
/// The recording and undo rules, separate from storage so they can be tested on their own. Records
/// can change only on the current prayer day (until the next Fajr); never for an upcoming prayer;
/// never on a past day (PRD decision, "Editing past days").
/// </summary>
public static class RecordingPolicy
{
    /// <summary>What a tap on <paramref name="prayer"/> of <paramref name="windows"/>' prayer day does at <paramref name="now"/>.</summary>
    public static TapOutcome OnTap(Prayer prayer, PrayerStatus? recorded, bool isExcused, DayWindows windows, DateTimeOffset now)
    {
        if (!IsCurrentPrayerDay(windows, now) || isExcused || recorded is not null)
            return TapOutcome.NotAllowed;

        return StatusEvaluator.Evaluate(prayer, null, isExcused, windows, now) switch
        {
            PrayerStatus.Current => TapOutcome.RecordOnTime,
            PrayerStatus.Missed => TapOutcome.AskOnTimeOrQaza,
            _ => TapOutcome.NotAllowed, // upcoming
        };
    }

    /// <summary>Whether a record of that prayer day can be removed now ("واپس"): only on the current prayer day, never when excused.</summary>
    public static bool CanUndo(PrayerStatus? recorded, bool isExcused, DayWindows windows, DateTimeOffset now) =>
        recorded is not null && !isExcused && IsCurrentPrayerDay(windows, now);

    /// <summary>
    /// What a prayer goes back to once its record is removed: <see cref="PrayerStatus.Current"/>
    /// while its window is open, <see cref="PrayerStatus.Missed"/> after it.
    /// </summary>
    public static PrayerStatus AfterUndo(Prayer prayer, DayWindows windows, DateTimeOffset now) =>
        StatusEvaluator.Evaluate(prayer, null, false, windows, now);

    /// <summary>The control a prayer row shows (UI-1 <see cref="RowAction"/>), from the same rules.</summary>
    public static RowAction RowActionFor(Prayer prayer, PrayerStatus? recorded, bool isExcused, DayWindows windows, DateTimeOffset now)
    {
        if (CanUndo(recorded, isExcused, windows, now))
            return RowAction.Undo;
        return OnTap(prayer, recorded, isExcused, windows, now) switch
        {
            TapOutcome.RecordOnTime => RowAction.Record,
            TapOutcome.AskOnTimeOrQaza => RowAction.RecordLate,
            _ => RowAction.None,
        };
    }

    private static bool IsCurrentPrayerDay(DayWindows windows, DateTimeOffset now) => windows.Day.Contains(now);
}
