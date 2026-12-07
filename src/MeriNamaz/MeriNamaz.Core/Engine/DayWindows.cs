namespace MeriNamaz.Core.Engine;

/// <summary>What part of a prayer day a <see cref="DayWindows.Segment"/> is.</summary>
public enum SegmentKind
{
    Fajr = 0,
    SunriseMakrooh = 1,
    Gap = 2,
    ZawalMakrooh = 3,
    Zuhr = 4,
    Asr = 5,
    Maghrib = 6,
    Isha = 7,
    AfterMidnight = 8,
}

/// <summary>
/// The windows, makrooh periods and the gap of one prayer day (PRD, "Prayer time rules"), all
/// half-open <c>[start, end)</c>. Laid end to end, the <see cref="Segments"/> cover the prayer day
/// from Fajr to the next Fajr with no gap and no overlap. The last 15 minutes of Asr are the one
/// overlap the PRD wants: they are still Asr, flagged makrooh (<see cref="EndOfAsrMakrooh"/>).
/// </summary>
public sealed class DayWindows
{
    /// <summary>Every makrooh period lasts 15 minutes (PRD).</summary>
    public static readonly TimeSpan MakroohLength = TimeSpan.FromMinutes(15);

    public DayWindows(PrayerDay day)
    {
        Day = day;
        var t = day.Times;

        Fajr = new TimeWindow(t.Fajr, t.Sunrise);
        Zuhr = new TimeWindow(t.Zuhr, t.Asr);
        Asr = new TimeWindow(t.Asr, t.Maghrib);
        Maghrib = new TimeWindow(t.Maghrib, t.Isha);
        Isha = new TimeWindow(t.Isha, day.IslamicMidnight);

        SunriseMakrooh = new TimeWindow(t.Sunrise, t.Sunrise + MakroohLength);
        ZawalMakrooh = new TimeWindow(t.Zuhr - MakroohLength, t.Zuhr);
        EndOfAsrMakrooh = new TimeWindow(t.Maghrib - MakroohLength, t.Maghrib);
        Gap = new TimeWindow(SunriseMakrooh.End, ZawalMakrooh.Start);
        AfterMidnight = new TimeWindow(day.IslamicMidnight, day.NextFajr);

        Segments =
        [
            new(SegmentKind.Fajr, Fajr),
            new(SegmentKind.SunriseMakrooh, SunriseMakrooh),
            new(SegmentKind.Gap, Gap),
            new(SegmentKind.ZawalMakrooh, ZawalMakrooh),
            new(SegmentKind.Zuhr, Zuhr),
            new(SegmentKind.Asr, Asr),
            new(SegmentKind.Maghrib, Maghrib),
            new(SegmentKind.Isha, Isha),
            new(SegmentKind.AfterMidnight, AfterMidnight),
        ];
    }

    public PrayerDay Day { get; }

    /// <summary>Fajr: true dawn to sunrise.</summary>
    public TimeWindow Fajr { get; }

    /// <summary>Zuhr: after zawal (Zuhr start) to Asr.</summary>
    public TimeWindow Zuhr { get; }

    /// <summary>Asr: Standard Asr to sunset, including its makrooh last 15 minutes.</summary>
    public TimeWindow Asr { get; }

    /// <summary>Maghrib: sunset to Isha.</summary>
    public TimeWindow Maghrib { get; }

    /// <summary>Isha: twilight's end to Islamic midnight.</summary>
    public TimeWindow Isha { get; }

    /// <summary>The first 15 minutes after sunrise.</summary>
    public TimeWindow SunriseMakrooh { get; }

    /// <summary>The 15 minutes before Zuhr starts.</summary>
    public TimeWindow ZawalMakrooh { get; }

    /// <summary>The last 15 minutes of Asr. Still on-time Asr; the widget adds the makrooh badge.</summary>
    public TimeWindow EndOfAsrMakrooh { get; }

    /// <summary>From the end of the sunrise period to the zawal period: no fard prayer is due.</summary>
    public TimeWindow Gap { get; }

    /// <summary>Islamic midnight to the next Fajr: Isha has ended but the prayer day hasn't.</summary>
    public TimeWindow AfterMidnight { get; }

    /// <summary>The nine segments in order, covering <see cref="PrayerDay.Start"/> to <see cref="PrayerDay.End"/>.</summary>
    public IReadOnlyList<Segment> Segments { get; }

    /// <summary>A prayer's window.</summary>
    public TimeWindow this[Prayer prayer] => prayer switch
    {
        Prayer.Fajr => Fajr,
        Prayer.Zuhr => Zuhr,
        Prayer.Asr => Asr,
        Prayer.Maghrib => Maghrib,
        Prayer.Isha => Isha,
        _ => throw new ArgumentOutOfRangeException(nameof(prayer), prayer, null),
    };

    /// <summary>The segment an instant falls in, or null outside this prayer day.</summary>
    public Segment? SegmentAt(DateTimeOffset instant)
    {
        foreach (var segment in Segments)
        {
            if (segment.Window.Contains(instant))
                return segment;
        }
        return null; // not FirstOrDefault: on a struct that would be a default Fajr segment, not null
    }

    /// <summary>The windows of the prayer day an instant falls in.</summary>
    public static DayWindows At(DateTimeOffset instant, PrayerTimeCalculator? calculator = null) =>
        new(PrayerDay.For(instant, calculator));

    /// <summary>The windows of a date's prayer day.</summary>
    public static DayWindows For(DateOnly date, PrayerTimeCalculator? calculator = null) =>
        new(PrayerDay.For(date, calculator));

    /// <summary>One labelled piece of the prayer day.</summary>
    public readonly record struct Segment(SegmentKind Kind, TimeWindow Window);
}
