namespace MeriNamaz.Core;

/// <summary>
/// What is happening right now: the top half of the widget and Today's hero card (PRD,
/// "Home-screen widget", top half). Exactly one of four cases, like a discriminated union;
/// match on it with a <c>switch</c>. Countdowns are measured from <see cref="DayView.AsOf"/>.
/// <para>
/// On an excused day the moment is the same; the screens only swap the label to "موجودہ وقت".
/// </para>
/// </summary>
public abstract record Moment
{
    // Closed hierarchy: only the four cases below can exist.
    private Moment() { }

    /// <summary>The time left on the countdown the hero and widget show, if any.</summary>
    public abstract TimeSpan? Countdown { get; }

    /// <summary>The countdown as Urdu text ("1 گھنٹہ 22 منٹ"), or null when there is none. See <see cref="UrduFormat.Countdown"/>.</summary>
    public string? CountdownText => Countdown is { } left ? UrduFormat.Countdown(left) : null;

    /// <summary>
    /// How much of the running window or makrooh period is left, from 1 (just started) to 0 (over),
    /// for the 1×1 widget's time-left ring (TASKS.md WID-10). Null when nothing is running out: in
    /// the gap and after midnight the countdown is to a start, not an end.
    /// </summary>
    public double? FractionLeft => this switch
    {
        InWindow w => Fraction(w.EndsIn, w.Window),
        Makrooh m => Fraction(m.EndsIn, m.Period),
        _ => null,
    };

    private static double Fraction(TimeSpan left, TimeWindow window)
    {
        var length = window.End - window.Start;
        return length <= TimeSpan.Zero ? 0 : Math.Clamp(left / length, 0, 1);
    }

    /// <summary>
    /// Inside a prayer's window: "موجودہ نماز", the name, the range and "ختم ہونے میں …".
    /// In the last 15 minutes of Asr, <paramref name="MakroohBadge"/> is true and the amber
    /// "مکروہ وقت" badge shows; it still counts as on-time Asr (CLAUDE.md, "Makrooh").
    /// </summary>
    public sealed record InWindow(Prayer Prayer, TimeWindow Window, TimeSpan EndsIn, bool MakroohBadge) : Moment
    {
        public override TimeSpan? Countdown => EndsIn;
    }

    /// <summary>
    /// The 15-minute sunrise or zawal period, when no fard prayer is due: "مکروہ وقت" and the
    /// minutes until it ends (PRD, "Forbidden (makrooh) periods"). The end of Asr is not this
    /// case; it is <see cref="InWindow"/> with the badge.
    /// </summary>
    public sealed record Makrooh(MakroohKind Kind, TimeWindow Period, TimeSpan EndsIn) : Moment
    {
        public override TimeSpan? Countdown => EndsIn;
    }

    /// <summary>
    /// The gap from the end of the sunrise period until the zawal period: "اگلی نماز", Zuhr,
    /// its range and "شروع ہونے میں …" (PRD, "Gap"). <paramref name="Next"/> is always Zuhr.
    /// </summary>
    public sealed record Gap(Prayer Next, TimeWindow NextWindow, TimeSpan StartsIn) : Moment
    {
        public override TimeSpan? Countdown => StartsIn;
    }

    /// <summary>
    /// From Islamic midnight until Fajr: the screens keep showing Isha and the previous prayer
    /// day's date; Isha is red if unrecorded and can still be recorded (CLAUDE.md, "Islamic
    /// midnight to Fajr"). <paramref name="FajrStartsIn"/> is the "فجر شروع ہونے میں …" countdown,
    /// or null if no countdown is shown here (an open question; the plan's default is to show it).
    /// </summary>
    public sealed record AfterMidnight(TimeWindow IshaWindow, TimeSpan? FajrStartsIn) : Moment
    {
        public override TimeSpan? Countdown => FajrStartsIn;
    }
}

/// <summary>Which 15-minute makrooh period <see cref="Moment.Makrooh"/> is.</summary>
public enum MakroohKind
{
    /// <summary>The first 15 minutes after sunrise.</summary>
    Sunrise = 0,

    /// <summary>The 15 minutes before Zuhr starts.</summary>
    Zawal = 1,
}
