using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Tests;

/// <summary>CORE-12: the next refresh boundary.</summary>
public class BoundaryCalculatorTests
{
    private static readonly BoundaryCalculator Calculator = new();
    private static readonly MomentResolver Resolver = new();

    /// <summary>What a screen would draw differently, apart from the countdown: the moment's case, prayer and badge.</summary>
    private static string Shape(Moment m) => m switch
    {
        Moment.InWindow w => $"in {w.Prayer}{(w.MakroohBadge ? " +badge" : "")}",
        Moment.Makrooh k => $"makrooh {k.Kind}",
        Moment.Gap g => $"gap {g.Next}",
        Moment.AfterMidnight => "after midnight",
        _ => m.GetType().Name,
    };

    [Theory]
    [InlineData("2026-11-28")]
    [InlineData("2027-06-21")]
    public void The_moment_only_changes_at_the_instants_Next_returns(string isoDate)
    {
        var date = DateOnly.Parse(isoDate, System.Globalization.CultureInfo.InvariantCulture);
        var day = PrayerDay.For(date);
        var boundaries = new HashSet<DateTimeOffset>();
        var changes = new List<DateTimeOffset>();

        var previous = Shape(Resolver.Resolve(day.Start));
        var previousDate = day.Date;
        for (var t = day.Start; t <= day.End; t = t.AddMinutes(1))
        {
            if (t < day.End)
                boundaries.Add(Calculator.Next(t));

            var shape = Shape(Resolver.Resolve(t));
            var dayOfT = PrayerDay.For(t).Date;
            if (shape != previous || dayOfT != previousDate)
                changes.Add(t);
            previous = shape;
            previousDate = dayOfT;
        }

        Assert.NotEmpty(changes);
        Assert.All(changes, c => Assert.Contains(c, boundaries));
        // And every boundary is a real change (no wasted alarms), apart from the next day's Fajr which ends the walk.
        Assert.All(boundaries, b => Assert.Contains(b, changes));
    }

    [Fact]
    public void Next_is_strictly_in_the_future()
    {
        var w = DayWindows.For(new DateOnly(2026, 11, 28));

        Assert.Equal(w.Day.Times.Sunrise, Calculator.Next(w.Day.Times.Fajr));
        Assert.Equal(w.SunriseMakrooh.End, Calculator.Next(w.Day.Times.Sunrise));
        Assert.Equal(w.EndOfAsrMakrooh.Start, Calculator.Next(w.Day.Times.Asr));
        Assert.Equal(w.Day.Times.Maghrib, Calculator.Next(w.EndOfAsrMakrooh.Start));
        Assert.Equal(w.Day.IslamicMidnight, Calculator.Next(w.Day.Times.Isha.AddMinutes(5)));
        Assert.Equal(w.Day.NextFajr, Calculator.Next(w.Day.IslamicMidnight));
    }

    [Fact]
    public void After_midnight_the_next_boundary_is_the_next_Fajr()
    {
        var now = PakistanTime.At(new DateOnly(2026, 11, 29), new TimeOnly(0, 30));

        Assert.Equal(PrayerTimeCalculator.Okara.For(new DateOnly(2026, 11, 29)).Fajr, Calculator.Next(now));
    }
}
