namespace MeriNamaz.Core.Engine;

/// <summary>
/// Works out <see cref="Moment"/>, what is happening right now (PRD, "Home-screen widget", top
/// half), from the real prayer times: the hero card and every widget draw it.
/// </summary>
public sealed class MomentResolver(PrayerTimeCalculator? calculator = null)
{
    /// <summary>
    /// Between Islamic midnight and Fajr, show "فجر شروع ہونے میں …"? An open question in
    /// CLAUDE.md; the plan's default is yes (TASKS.md open decision 1). One constant, so the answer
    /// is a one-line change.
    /// </summary>
    public const bool ShowFajrCountdownAfterMidnight = true;

    private readonly PrayerTimeCalculator _calculator = calculator ?? PrayerTimeCalculator.Default;

    /// <summary>The moment at an instant.</summary>
    public Moment Resolve(DateTimeOffset now) => Resolve(DayWindows.At(now, _calculator), now);

    /// <summary>The moment at an instant inside <paramref name="windows"/>' prayer day.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The instant is outside that prayer day.</exception>
    public static Moment Resolve(DayWindows windows, DateTimeOffset now)
    {
        var segment = windows.SegmentAt(now)
            ?? throw new ArgumentOutOfRangeException(nameof(now), now, $"Not in the prayer day of {windows.Day.Date}.");

        TimeSpan Until(DateTimeOffset end) => end - now;

        return segment.Kind switch
        {
            SegmentKind.Fajr => new Moment.InWindow(Prayer.Fajr, windows.Fajr, Until(windows.Fajr.End), false),
            SegmentKind.SunriseMakrooh => new Moment.Makrooh(MakroohKind.Sunrise, windows.SunriseMakrooh, Until(windows.SunriseMakrooh.End)),
            SegmentKind.Gap => new Moment.Gap(Prayer.Zuhr, windows.Zuhr, Until(windows.Zuhr.Start)),
            SegmentKind.ZawalMakrooh => new Moment.Makrooh(MakroohKind.Zawal, windows.ZawalMakrooh, Until(windows.ZawalMakrooh.End)),
            SegmentKind.Zuhr => new Moment.InWindow(Prayer.Zuhr, windows.Zuhr, Until(windows.Zuhr.End), false),
            SegmentKind.Asr => new Moment.InWindow(Prayer.Asr, windows.Asr, Until(windows.Asr.End), windows.EndOfAsrMakrooh.Contains(now)),
            SegmentKind.Maghrib => new Moment.InWindow(Prayer.Maghrib, windows.Maghrib, Until(windows.Maghrib.End), false),
            SegmentKind.Isha => new Moment.InWindow(Prayer.Isha, windows.Isha, Until(windows.Isha.End), false),
            SegmentKind.AfterMidnight => new Moment.AfterMidnight(windows.Isha,
                ShowFajrCountdownAfterMidnight ? Until(windows.Day.NextFajr) : null),
            _ => throw new InvalidOperationException($"Unknown segment {segment.Kind}."),
        };
    }
}
