namespace MeriNamaz.Core.Tests;

public class SwitchableDayServiceTests
{
    private readonly FakeClock _clock = new(PakistanTime.At(new DateOnly(2026, 11, 28), new TimeOnly(15, 51)));

    [Fact]
    public void Forwards_to_the_current_service_and_its_Changed_events()
    {
        var first = new FakeDayService(_clock);
        var second = new FakeDayService(_clock);
        second.LoadScenario("asr-current");
        var service = new SwitchableDayService(first);
        var changes = 0;
        service.Changed += (_, _) => changes++;

        Assert.Null(service.GetProfile());
        service.SwitchTo(second);
        Assert.Equal(1, changes);
        Assert.Equal("احمد", service.GetProfile()?.Name);

        second.Record(Prayer.Asr);
        Assert.Equal(2, changes);
        first.LoadScenario("week"); // the old service no longer reaches subscribers
        Assert.Equal(2, changes);

        service.SwitchTo(second); // no-op
        Assert.Equal(2, changes);
    }
}
