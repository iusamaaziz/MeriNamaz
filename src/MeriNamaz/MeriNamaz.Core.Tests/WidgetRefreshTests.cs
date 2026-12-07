namespace MeriNamaz.Core.Tests;

public class WidgetRefreshTests
{
    private static readonly DateOnly Day = new(2026, 11, 28);

    private static DateTimeOffset At(int hour, int minute, double seconds = 0) =>
        PakistanTime.At(Day, new TimeOnly(hour, minute)).AddSeconds(seconds);

    private static DayView View(DateTimeOffset asOf, DateTimeOffset? nextRefreshAt) => new()
    {
        AsOf = asOf,
        Date = Day,
        Name = null,
        IsToday = true,
        IsEditable = true,
        IsExcused = false,
        CanGoBack = false,
        Moment = null,
        Rows = [],
        Progress = new DayProgress([], Prayer.Fajr),
        NextRefreshAt = nextRefreshAt,
    };

    [Theory]
    [InlineData(0, 60_000)]    // exactly on a minute: the next one, never "now"
    [InlineData(50, 59_950)]
    [InlineData(20_500, 39_500)]
    [InlineData(59_900, 100)]
    public void Without_a_boundary_it_waits_for_the_next_whole_minute(int msIn, int expectedMs)
    {
        var delay = WidgetRefresh.DelayAfter(View(At(15, 51).AddMilliseconds(msIn), nextRefreshAt: null));

        Assert.Equal(TimeSpan.FromMilliseconds(expectedMs), delay);
    }

    [Fact]
    public void A_boundary_before_the_next_minute_comes_first()
    {
        // Not expected with whole-minute prayer times, but the rule must still hold mid-minute.
        var delay = WidgetRefresh.DelayAfter(View(At(17, 2, 30), At(17, 2, 45)));

        Assert.Equal(TimeSpan.FromSeconds(15), delay);
    }

    [Fact]
    public void A_boundary_after_the_next_minute_waits_for_the_minute()
    {
        var delay = WidgetRefresh.DelayAfter(View(At(15, 51, 10), At(17, 3)));

        Assert.Equal(TimeSpan.FromSeconds(50), delay);
    }

    [Fact]
    public void A_boundary_on_the_next_minute_is_the_same_instant()
    {
        var delay = WidgetRefresh.DelayAfter(View(At(17, 2, 10), At(17, 3)));

        Assert.Equal(TimeSpan.FromSeconds(50), delay);
    }

    [Theory]
    [InlineData(0)]   // the boundary is now: the view already shows the new state
    [InlineData(-30)] // a stale boundary
    public void A_boundary_that_is_not_in_the_future_is_ignored(int secondsFromNow)
    {
        var now = At(17, 3, 10);

        var delay = WidgetRefresh.DelayAfter(View(now, now.AddSeconds(secondsFromNow)));

        Assert.Equal(TimeSpan.FromSeconds(50), delay);
    }

    [Fact]
    public void Next_whole_minute_keeps_the_input_offset()
    {
        var next = WidgetRefresh.NextWholeMinute(At(23, 59, 59.5));

        Assert.Equal(PakistanTime.At(Day.AddDays(1), new TimeOnly(0, 0)), next);
        Assert.Equal(PakistanTime.Offset, next.Offset);
    }
}
