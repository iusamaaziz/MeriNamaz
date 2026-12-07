using MeriNamaz.Core.Tests.Fixtures;

namespace MeriNamaz.Core.Tests;

public class OkaraTimetableTests
{
    private static readonly IReadOnlyList<TimetableRow> Rows = OkaraTimetable.Load();

    [Fact]
    public void The_fixture_has_the_dates_CORE_4_needs()
    {
        Assert.True(Rows.Count >= 14, $"only {Rows.Count} rows");
        var dates = Rows.Select(r => r.Date).ToHashSet();

        // Both solstices, both equinoxes, the 1st of every month, and the design sample.
        DateOnly[] required =
        [
            new(2026, 3, 20), new(2026, 6, 21), new(2026, 9, 23), new(2026, 12, 21), new(2026, 11, 28),
            .. Enumerable.Range(1, 12).Select(m => new DateOnly(2026, m, 1)),
        ];
        Assert.All(required, d => Assert.Contains(d, dates));
    }

    [Theory]
    [MemberData(nameof(OkaraTimetable.Rows), MemberType = typeof(OkaraTimetable))]
    public void Each_day_runs_in_order(TimetableRow day)
    {
        TimeOnly[] times = [day.Fajr, day.Sunrise, day.Dhuhr, day.Asr, day.Maghrib, day.Isha, day.Midnight];

        for (var i = 1; i < times.Length; i++)
            Assert.True(times[i] > times[i - 1], $"{day}: {times[i - 1]} then {times[i]}");
    }
}
