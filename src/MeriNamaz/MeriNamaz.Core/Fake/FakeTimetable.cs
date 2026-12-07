namespace MeriNamaz.Core;

/// <summary>
/// The fake's prayer windows: the same Okara clock times on every date (the design sample for
/// 28 Nov). Only <see cref="FakeDayService"/> uses it; the real times come from the engine in M6.
/// </summary>
public sealed record FakeTimetable(TimeWindow Fajr, TimeWindow Zuhr, TimeWindow Asr, TimeWindow Maghrib, TimeWindow Isha)
{
    public static readonly TimeOnly Dawn = new(5, 12);
    public static readonly TimeOnly Sunrise = new(6, 38);
    public static readonly TimeOnly Zawal = new(11, 58);
    public static readonly TimeOnly AsrStart = new(14, 45);
    public static readonly TimeOnly Sunset = new(17, 3);
    public static readonly TimeOnly IshaStart = new(18, 29);

    public TimeWindow this[Prayer prayer] => prayer switch
    {
        Prayer.Fajr => Fajr,
        Prayer.Zuhr => Zuhr,
        Prayer.Asr => Asr,
        Prayer.Maghrib => Maghrib,
        Prayer.Isha => Isha,
        _ => throw new ArgumentOutOfRangeException(nameof(prayer), prayer, null),
    };

    /// <summary>
    /// The windows of one prayer day. Isha ends at Islamic midnight, halfway from sunset to the
    /// next Fajr (PRD, "Prayer time rules"): 23:07:30 with these times.
    /// </summary>
    public static FakeTimetable For(DateOnly day)
    {
        DateTimeOffset At(TimeOnly time) => PakistanTime.At(day, time);
        var sunset = At(Sunset);
        var nextFajr = PakistanTime.At(day.AddDays(1), Dawn);
        var midnight = sunset + (nextFajr - sunset) / 2;

        return new FakeTimetable(
            Fajr: new TimeWindow(At(Dawn), At(Sunrise)),
            Zuhr: new TimeWindow(At(Zawal), At(AsrStart)),
            Asr: new TimeWindow(At(AsrStart), sunset),
            Maghrib: new TimeWindow(sunset, At(IshaStart)),
            Isha: new TimeWindow(At(IshaStart), midnight));
    }
}
