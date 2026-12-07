namespace MeriNamaz.Core.Tests;

public class ClockTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 28, 7, 0, 0, TimeSpan.Zero);

    [Fact]
    public void FakeClock_starts_where_it_is_told()
    {
        var clock = new FakeClock(Start);

        Assert.Equal(Start, clock.UtcNow);
        Assert.Equal(TimeSpan.Zero, clock.UtcNow.Offset);
    }

    [Fact]
    public void FakeClock_normalises_a_local_start_to_utc()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 11, 28, 12, 0, 0, PakistanTime.Offset));

        Assert.Equal(Start, clock.UtcNow);
        Assert.Equal(TimeSpan.Zero, clock.UtcNow.Offset);
    }

    [Fact]
    public void FakeClock_stands_still_until_advanced()
    {
        var clock = new FakeClock(Start);
        var first = clock.UtcNow;
        Thread.Sleep(5);

        Assert.Equal(first, clock.UtcNow);
    }

    [Fact]
    public void FakeClock_advances_by_the_given_span()
    {
        var clock = new FakeClock(Start);

        clock.Advance(TimeSpan.FromMinutes(10));
        Assert.Equal(Start.AddMinutes(10), clock.UtcNow);

        clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(Start.AddMinutes(70), clock.UtcNow);

        clock.Advance(TimeSpan.FromMinutes(-30));
        Assert.Equal(Start.AddMinutes(40), clock.UtcNow);
    }

    [Fact]
    public void FakeClock_can_jump_to_an_instant()
    {
        var clock = new FakeClock(Start);
        var target = PakistanTime.At(new DateOnly(2026, 12, 1), new TimeOnly(5, 12));

        clock.Set(target);

        Assert.Equal(target, clock.UtcNow);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 12, 0, TimeSpan.Zero), clock.UtcNow);
    }

    [Fact]
    public void SystemClock_reports_utc_now()
    {
        var before = DateTimeOffset.UtcNow;
        var now = SystemClock.Instance.UtcNow;
        var after = DateTimeOffset.UtcNow;

        Assert.InRange(now, before, after);
        Assert.Equal(TimeSpan.Zero, now.Offset);
    }
}
