using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Tests.Fixtures;

namespace MeriNamaz.Core.Tests;

/// <summary>CORE-5: Islamic midnight and the Fajr-to-Fajr prayer day.</summary>
public class PrayerDayTests
{
    private static DateTimeOffset At(int y, int m, int d, int hh, int mm, int ss = 0) =>
        PakistanTime.At(new DateOnly(y, m, d), new TimeOnly(hh, mm, ss));

    [Fact]
    public void Half_past_midnight_belongs_to_the_previous_date()
    {
        Assert.Equal(new DateOnly(2026, 11, 28), PrayerDay.For(At(2026, 11, 29, 0, 30)).Date);
    }

    [Fact]
    public void The_prayer_day_changes_exactly_at_Fajr()
    {
        var fajr = PrayerTimeCalculator.Okara.For(new DateOnly(2026, 11, 29)).Fajr;

        Assert.Equal(new DateOnly(2026, 11, 28), PrayerDay.For(fajr.AddMinutes(-1)).Date);
        Assert.Equal(new DateOnly(2026, 11, 28), PrayerDay.For(fajr.AddTicks(-1)).Date);
        Assert.Equal(new DateOnly(2026, 11, 29), PrayerDay.For(fajr).Date);
        Assert.Equal(new DateOnly(2026, 11, 29), PrayerDay.For(fajr.AddSeconds(1)).Date);
    }

    [Fact]
    public void A_prayer_day_runs_from_its_Fajr_to_the_next()
    {
        var day = PrayerDay.For(new DateOnly(2026, 11, 28));

        Assert.Equal(day.Times.Fajr, day.Start);
        Assert.Equal(PrayerTimeCalculator.Okara.For(new DateOnly(2026, 11, 29)).Fajr, day.End);
        Assert.True(day.Contains(day.Start));
        Assert.False(day.Contains(day.End));
        Assert.True(day.IslamicMidnight > day.Times.Isha && day.IslamicMidnight < day.End);
    }

    /// <summary>Two days worked by hand from the calculated times, and every fixture day against AlAdhan.</summary>
    [Theory]
    [InlineData(2026, 11, 28, 17, 4, 5, 19, 23, 12)] // night 12 h 15 min, half 6 h 7 min 30 s → 23:11:30, rounds up
    [InlineData(2026, 6, 21, 19, 12, 3, 26, 23, 19)] // night 8 h 14 min, half 4 h 7 min → 23:19 exactly
    public void Islamic_midnight_is_halfway_from_sunset_to_the_next_Fajr(
        int y, int m, int d, int sunsetH, int sunsetM, int fajrH, int fajrM, int hh, int mm)
    {
        var day = PrayerDay.For(new DateOnly(y, m, d));

        Assert.Equal(new TimeOnly(sunsetH, sunsetM), TimeOnly.FromDateTime(day.Times.Maghrib.DateTime));
        Assert.Equal(new TimeOnly(fajrH, fajrM), TimeOnly.FromDateTime(day.NextFajr.DateTime));
        Assert.Equal(new TimeOnly(hh, mm), TimeOnly.FromDateTime(day.IslamicMidnight.DateTime));
    }

    [Theory]
    [MemberData(nameof(OkaraTimetable.Rows), MemberType = typeof(OkaraTimetable))]
    public void Islamic_midnight_matches_the_reference(TimetableRow row)
    {
        var midnight = PrayerDay.For(row.Date).IslamicMidnight;
        var expected = PakistanTime.At(row.Date, row.Midnight);

        Assert.InRange(Math.Abs((midnight - expected).TotalMinutes), 0, 1);
    }

    [Fact]
    public void An_odd_night_rounds_its_half_minute_up()
    {
        var day = PrayerDay.For(new DateOnly(2027, 1, 1));
        var exact = day.Times.Maghrib + (day.NextFajr - day.Times.Maghrib) / 2;

        Assert.Equal(0, day.IslamicMidnight.Second);
        Assert.InRange((day.IslamicMidnight - exact).TotalSeconds, 0, 30);
    }

    [Theory]
    [InlineData(2026, 12, 31, 2027, 1, 1)]
    [InlineData(2027, 2, 28, 2027, 3, 1)]
    [InlineData(2028, 2, 28, 2028, 2, 29)] // leap year
    [InlineData(2028, 2, 29, 2028, 3, 1)]
    public void Prayer_days_roll_over_month_and_year_ends(int y1, int m1, int d1, int y2, int m2, int d2)
    {
        var first = new DateOnly(y1, m1, d1);
        var next = new DateOnly(y2, m2, d2);
        var day = PrayerDay.For(first);

        Assert.Equal(PrayerDay.For(next).Start, day.End);
        Assert.Equal(first, PrayerDay.For(day.End.AddMinutes(-1)).Date);
        Assert.Equal(next, PrayerDay.For(day.End).Date);
        // Calendar midnight between them still belongs to the first prayer day.
        Assert.Equal(first, PrayerDay.For(PakistanTime.At(next, new TimeOnly(0, 0))).Date);
    }

    [Fact]
    public void Consecutive_prayer_days_tile_time_with_no_gap_or_overlap()
    {
        for (var date = new DateOnly(2027, 1, 1); date.Year == 2027; date = date.AddDays(1))
            Assert.Equal(PrayerDay.For(date.AddDays(1)).Start, PrayerDay.For(date).End);
    }
}
