namespace MeriNamaz.Core.Engine;

/// <summary>
/// One day's prayer times for Okara, each rounded to the minute, as instants in Pakistan time
/// (+05:00). The windows built from them (CORE-6) start and end at these instants.
/// </summary>
/// <param name="Date">The calendar date the times are for.</param>
/// <param name="Fajr">True dawn: the sun 18° below the horizon (Karachi).</param>
/// <param name="Sunrise">Fajr's window ends; the sunrise makrooh period starts.</param>
/// <param name="SolarNoon">Zawal: the sun at its highest. Not a prayer time itself.</param>
/// <param name="Zuhr">Zuhr starts: solar noon plus Adhan's 1-minute Karachi adjustment (TASKS.md open decision 5).</param>
/// <param name="Asr">Standard Asr: an object's shadow equals its length plus its noon shadow.</param>
/// <param name="Maghrib">Sunset: Asr ends and Maghrib starts.</param>
/// <param name="Isha">Twilight ends: the sun 18° below the horizon (Karachi).</param>
public sealed record DailyTimes(
    DateOnly Date,
    DateTimeOffset Fajr,
    DateTimeOffset Sunrise,
    DateTimeOffset SolarNoon,
    DateTimeOffset Zuhr,
    DateTimeOffset Asr,
    DateTimeOffset Maghrib,
    DateTimeOffset Isha);

/// <summary>
/// Calculates <see cref="DailyTimes"/> with the University of Islamic Sciences, Karachi method
/// (Fajr and Isha at 18°) and Standard Asr (shadow factor 1), as in the PRD. A port of the parts of
/// Adhan (adhan-js) that this needs; see <c>CLAUDE.md</c> → Decisions (CORE-1).
/// Pure and deterministic: the same date always gives the same times, on any machine.
/// </summary>
public sealed class PrayerTimeCalculator(Location location)
{
    /// <summary>Fajr and Isha twilight angle for the Karachi method, in degrees below the horizon.</summary>
    public const double TwilightAngle = 18.0;

    /// <summary>Shadow factor for Standard (not Hanafi) Asr.</summary>
    public const double AsrShadowFactor = 1.0;

    /// <summary>Adhan's Karachi method adds a minute to Zuhr, so it never starts before zawal has passed.</summary>
    public static readonly TimeSpan ZuhrAdjustment = TimeSpan.FromMinutes(1);

    /// <summary>The calculator for Okara, the only place v1 supports.</summary>
    public static PrayerTimeCalculator Okara { get; } = new(Location.Okara);

    public Location Location { get; } = location;

    public DailyTimes For(DateOnly date)
    {
        var offsetHours = PakistanTime.Offset.TotalHours;
        var solar = new SolarTime(date, Location.Latitude, Location.Longitude, offsetHours);

        var fajr = solar.HourAngle(-TwilightAngle, afterTransit: false);
        var isha = solar.HourAngle(-TwilightAngle, afterTransit: true);
        var asr = solar.Afternoon(AsrShadowFactor);

        return new DailyTimes(
            date,
            Fajr: At(date, fajr, nameof(DailyTimes.Fajr)),
            Sunrise: At(date, solar.Sunrise, nameof(DailyTimes.Sunrise)),
            SolarNoon: At(date, solar.Transit, nameof(DailyTimes.SolarNoon)),
            Zuhr: At(date, solar.Transit, nameof(DailyTimes.Zuhr), ZuhrAdjustment),
            Asr: At(date, asr, nameof(DailyTimes.Asr)),
            Maghrib: At(date, solar.Sunset, nameof(DailyTimes.Maghrib)),
            Isha: At(date, isha, nameof(DailyTimes.Isha)));
    }

    /// <summary>
    /// Hours from 0h UT of <paramref name="date"/> to an instant in Pakistan time, rounded to the
    /// nearest minute the way Adhan does it: whole seconds first (adhan-js TimeComponents), then
    /// round half up.
    /// </summary>
    private static DateTimeOffset At(DateOnly date, double hoursUt, string what, TimeSpan adjustment = default)
    {
        if (double.IsNaN(hoursUt))
            throw new InvalidOperationException($"{what} can't be calculated on {date:yyyy-MM-dd} at this latitude.");

        var hours = Math.Floor(hoursUt);
        var minutes = Math.Floor((hoursUt - hours) * 60);
        var seconds = Math.Floor((hoursUt - (hours + minutes / 60)) * 3600);

        var utcMidnight = new DateTimeOffset(date.Year, date.Month, date.Day, 0, 0, 0, TimeSpan.Zero);
        var instant = utcMidnight.AddHours(hours).AddMinutes(minutes).AddSeconds(seconds) + adjustment;

        var wholeMinutes = Math.Floor(instant.ToUnixTimeSeconds() / 60.0 + 0.5);
        return PakistanTime.ToLocal(DateTimeOffset.FromUnixTimeSeconds((long)wholeMinutes * 60));
    }
}
