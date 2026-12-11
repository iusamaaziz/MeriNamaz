namespace MeriNamaz.Core.Engine;

/// <summary>
/// One day's prayer times for a <see cref="Location"/>, each rounded to the minute, as instants in Pakistan time
/// (+05:00). The windows built from them (CORE-6) start and end at these instants.
/// </summary>
/// <param name="Date">The calendar date the times are for.</param>
/// <param name="Fajr">True dawn: the sun the method's Fajr angle below the horizon (Karachi: 18°).</param>
/// <param name="Sunrise">Fajr's window ends; the sunrise makrooh period starts.</param>
/// <param name="SolarNoon">Zawal: the sun at its highest. Not a prayer time itself.</param>
/// <param name="Zuhr">Zuhr starts: solar noon plus the method's adjustment (Karachi: Adhan's 1 minute, TASKS.md open decision 5).</param>
/// <param name="Asr">Asr by the method's shadow rule (Standard: an object's shadow equals its length plus its noon shadow).</param>
/// <param name="Maghrib">Sunset: Asr ends and Maghrib starts.</param>
/// <param name="Isha">Twilight ends: the sun the method's Isha angle below the horizon (Karachi: 18°).</param>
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
/// Calculates <see cref="DailyTimes"/> for a <see cref="Location"/> with its
/// <see cref="CalculationMethod"/>: in practice the University of Islamic Sciences, Karachi method
/// (Fajr and Isha at 18°) and Standard Asr (shadow factor 1), as in the PRD. A port of the parts of
/// Adhan (adhan-js) that this needs; see <c>CLAUDE.md</c> → Decisions (CORE-1).
/// Pure and deterministic: the same place and date always give the same times, on any machine.
/// </summary>
public sealed class PrayerTimeCalculator
{
    /// <summary>The calculator for <see cref="Location.Default"/> (Okara), used when no location is given.</summary>
    public static PrayerTimeCalculator Default { get; } = new(Location.Default);

    /// <summary>The calculator for Okara.</summary>
    public static PrayerTimeCalculator Okara => Default;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Location, PrayerTimeCalculator> Cache = new();

    /// <summary>The calculator for a location, made once and shared (it holds no state).</summary>
    public static PrayerTimeCalculator For(Location location) =>
        location == Location.Default ? Default : Cache.GetOrAdd(location, l => new PrayerTimeCalculator(l));

    /// <param name="location">Where. Its time zone must be <see cref="Location.PakistanTimeZoneId"/>, since Core works in Pakistan time.</param>
    public PrayerTimeCalculator(Location location)
    {
        if (location.TimeZoneId != Location.PakistanTimeZoneId)
            throw new NotSupportedException($"Only {Location.PakistanTimeZoneId} is supported, not {location.TimeZoneId}.");
        ArgumentNullException.ThrowIfNull(location.Method);
        Location = location;
    }

    public Location Location { get; }

    public DailyTimes For(DateOnly date)
    {
        var offsetHours = PakistanTime.Offset.TotalHours;
        var solar = new SolarTime(date, Location.Latitude, Location.Longitude, offsetHours);

        var method = Location.Method;
        var fajr = solar.HourAngle(-method.FajrAngle, afterTransit: false);
        var isha = solar.HourAngle(-method.IshaAngle, afterTransit: true);
        var asr = solar.Afternoon(method.AsrShadowFactor);

        return new DailyTimes(
            date,
            Fajr: At(date, fajr, nameof(DailyTimes.Fajr)),
            Sunrise: At(date, solar.Sunrise, nameof(DailyTimes.Sunrise)),
            SolarNoon: At(date, solar.Transit, nameof(DailyTimes.SolarNoon)),
            Zuhr: At(date, solar.Transit, nameof(DailyTimes.Zuhr), method.ZuhrAdjustment),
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
