namespace MeriNamaz.Core.Tests;

public class FakeDebugTests
{
    [Theory]
    [InlineData("10m", 0, 10, 0)]
    [InlineData("2h", 2, 0, 0)]
    [InlineData("1h30m", 1, 30, 0)]
    [InlineData("45s", 0, 0, 45)]
    [InlineData("1d", 24, 0, 0)]
    [InlineData("-5m", 0, -5, 0)]
    [InlineData("+90M", 0, 90, 0)]
    [InlineData(" 3h ", 3, 0, 0)]
    public void Durations_parse(string text, int hours, int minutes, int seconds)
    {
        Assert.True(FakeDebug.TryParseDuration(text, out var duration));
        Assert.Equal(new TimeSpan(hours, minutes, seconds), duration);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("10")]
    [InlineData("m")]
    [InlineData("10 m")]
    [InlineData("1.5h")]
    [InlineData("10x")]
    public void Bad_durations_are_refused(string? text)
    {
        Assert.False(FakeDebug.TryParseDuration(text, out _));
    }

    [Fact]
    public void Describe_summarises_a_view_on_one_line()
    {
        var service = new FakeDayService(new FakeClock(DateTimeOffset.UnixEpoch));
        service.LoadScenario("asr-current");

        Assert.Equal(
            "2026-11-28 @ 2026-11-28 15:51 | InWindow Asr 72m left | Fajr=OnTime Zuhr=Missed Asr=Current* Maghrib=Upcoming Isha=Upcoming | profile: set",
            FakeDebug.Describe(service.GetToday()));

        service.LoadScenario("after-midnight");
        Assert.Equal(
            "2026-11-28 @ 2026-11-29 00:30 | AfterMidnight Isha, Fajr in 282m | Fajr=OnTime Zuhr=Qaza Asr=OnTime Maghrib=OnTime Isha=Missed* | profile: set",
            FakeDebug.Describe(service.GetToday()));
    }

    [Fact]
    public void AdvanceClock_moves_the_fake_and_raises_Changed()
    {
        var service = new FakeDayService(new FakeClock(DateTimeOffset.UnixEpoch));
        service.LoadScenario("asr-current");
        var changes = 0;
        service.Changed += (_, _) => changes++;

        service.AdvanceClock(TimeSpan.FromMinutes(70));

        Assert.Equal(1, changes);
        Assert.True(Assert.IsType<Moment.InWindow>(service.GetToday().Moment).MakroohBadge);
    }
}
