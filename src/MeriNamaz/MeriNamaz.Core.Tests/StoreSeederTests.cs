namespace MeriNamaz.Core.Tests;

public class StoreSeederTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);
    private static readonly DateTimeOffset Now = PakistanTime.At(Today, new TimeOnly(16, 0));

    [Fact]
    public void Seeds_a_week_that_the_real_day_service_reads_back()
    {
        var store = new FakePrayerStore();
        StoreSeeder.SeedWeek(store, Today, Now);
        var service = new DayService(new FakeClock(Now), store);

        Assert.Equal(new Profile("احمد", Gender.Male, Today.AddDays(-7)), store.GetProfile());
        Assert.Empty(store.GetRecords(Today));
        for (var i = 0; i < 7; i++)
            Assert.Equal(StoreSeeder.OnTimeCounts[i], service.GetDay(Today.AddDays(-7 + i)).OnTimeCount);
        Assert.False(service.GetDay(Today.AddDays(-7)).CanGoBack);
        Assert.True(store.IsExcused(Today.AddDays(-4)));
        Assert.False(service.GetDay(Today.AddDays(-4)).IsExcused); // a man's profile
    }

    [Fact]
    public void Seeding_again_replaces_rather_than_adds()
    {
        var store = new FakePrayerStore();
        StoreSeeder.SeedWeek(store, Today, Now);
        store.SaveRecord(new Storage.PrayerRecord(Today.AddDays(-3), Prayer.Fajr, PrayerStatus.Qaza, Now));
        StoreSeeder.SeedWeek(store, Today, Now, Gender.Female);

        Assert.Empty(store.GetRecords(Today.AddDays(-3)));
        Assert.Equal(Gender.Female, store.GetProfile()?.Gender);
    }
}
