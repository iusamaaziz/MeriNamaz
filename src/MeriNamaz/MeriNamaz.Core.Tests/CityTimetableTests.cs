using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Places;
using MeriNamaz.Core.Tests.Fixtures;

namespace MeriNamaz.Core.Tests;

/// <summary>
/// LOC-2: the engine with a <see cref="Location"/> other than Okara, against the reference timetables
/// of Lahore, Rawalpindi, Multan, Bahawalpur and Dera Ghazi Khan, with the same tolerances as
/// Okara's (CORE-4): a minute, Asr two (AlAdhan's drift), solar noon for Dhuhr.
/// </summary>
public class CityTimetableTests
{
    private static TimeOnly Local(DateTimeOffset instant) => TimeOnly.FromDateTime(PakistanTime.ToLocal(instant).DateTime);

    private static void Near(TimeOnly expected, DateTimeOffset actual, int toleranceMinutes, string what, string city, TimetableRow day)
    {
        var diff = Math.Abs((Local(actual) - expected).TotalMinutes);
        diff = Math.Min(diff, 1440 - diff);
        Assert.True(diff <= toleranceMinutes,
            $"{city} {day} {what}: expected {expected:HH:mm} ±{toleranceMinutes}, got {Local(actual):HH:mm}");
    }

    private static PrayerTimeCalculator For(string placeId) =>
        new(Location.Of(PlaceCatalog.Find(placeId) ?? throw new ArgumentException(placeId)));

    [Fact]
    public void Each_city_has_the_same_dates_as_Okara()
    {
        var okara = OkaraTimetable.Load().Select(r => r.Date);
        Assert.All(CityTimetables.PlaceIds, id => Assert.Equal(okara, CityTimetables.Load(id).Select(r => r.Date)));
    }

    [Theory]
    [MemberData(nameof(CityTimetables.Rows), MemberType = typeof(CityTimetables))]
    public void Matches_the_city_reference_timetable(string placeId, TimetableRow day)
    {
        var calculator = For(placeId);
        var times = calculator.For(day.Date);

        Near(day.Fajr, times.Fajr, 1, "Fajr", placeId, day);
        Near(day.Sunrise, times.Sunrise, 1, "Sunrise", placeId, day);
        Near(day.Dhuhr, times.SolarNoon, 1, "Solar noon", placeId, day);
        Near(day.Asr, times.Asr, 2, "Asr", placeId, day);
        Near(day.Maghrib, times.Maghrib, 1, "Maghrib", placeId, day);
        Near(day.Isha, times.Isha, 1, "Isha", placeId, day);
        Near(day.Midnight, PrayerDay.For(day.Date, calculator).IslamicMidnight, 1, "Midnight", placeId, day);
    }

    [Theory]
    [MemberData(nameof(CityTimetables.Rows), MemberType = typeof(CityTimetables))]
    public void Zuhr_is_solar_noon_plus_the_Karachi_minute(string placeId, TimetableRow day)
    {
        var times = For(placeId).For(day.Date);
        Assert.Equal(TimeSpan.FromMinutes(1), times.Zuhr - times.SolarNoon);
    }

    /// <summary>Times move with the sun across Punjab: Dera Ghazi Khan, 3.8° west of Lahore, is about 15 minutes later.</summary>
    [Fact]
    public void A_western_city_prays_later_than_an_eastern_one()
    {
        var date = new DateOnly(2026, 12, 11);
        var lahore = For("lahore").For(date);
        var dgKhan = For("dera-ghazi-khan").For(date);

        Assert.InRange((dgKhan.SolarNoon - lahore.SolarNoon).TotalMinutes, 14, 16);
    }

    [Fact]
    public void Okara_from_the_places_file_gives_v1s_times()
    {
        var fromFile = new PrayerTimeCalculator(Location.Of(PlaceCatalog.Okara));
        foreach (var row in OkaraTimetable.Load())
            Assert.Equal(PrayerTimeCalculator.Okara.For(row.Date), fromFile.For(row.Date));
    }

    [Fact]
    public void A_location_carries_the_Karachi_method_and_Pakistan_time_by_default()
    {
        var location = new Location("Somewhere", 31, 73);
        Assert.Equal(Location.PakistanTimeZoneId, location.TimeZoneId);
        Assert.Same(CalculationMethod.Karachi, location.Method);
        Assert.Equal(Location.Okara, Location.Default);
        Assert.Same(CalculationMethod.Karachi, CalculationMethod.Find("karachi"));
        Assert.Null(CalculationMethod.Find("isna"));
    }

    [Fact]
    public void Another_time_zone_is_refused()
    {
        var location = Location.Okara with { TimeZoneId = "Asia/Kolkata" };
        Assert.Throws<NotSupportedException>(() => new PrayerTimeCalculator(location));
    }

    [Fact]
    public void The_method_decides_the_angles()
    {
        var date = new DateOnly(2026, 12, 11);
        var karachi = PrayerTimeCalculator.Okara.For(date);
        var hanafi = new PrayerTimeCalculator(Location.Okara with
        {
            Method = CalculationMethod.Karachi with { Id = "test", FajrAngle = 15, AsrShadowFactor = 2 },
        }).For(date);

        Assert.True(hanafi.Fajr > karachi.Fajr);
        Assert.True(hanafi.Asr > karachi.Asr);
        Assert.Equal(karachi.Isha, hanafi.Isha);
    }
}
