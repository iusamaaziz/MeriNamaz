using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Tests;

/// <summary>
/// What every <see cref="IPrayerStore"/> must do. The in-memory fake runs them here; DATA-2's
/// SQLite store adds a subclass that runs them against a real database file.
/// </summary>
public abstract class PrayerStoreContractTests
{
    protected abstract IPrayerStore CreateStore();

    private static readonly DateOnly Day = new(2026, 11, 28);
    private static readonly DateTimeOffset Now = PakistanTime.At(Day, new TimeOnly(15, 51));

    [Fact]
    public void Starts_empty()
    {
        var store = CreateStore();

        Assert.Null(store.GetProfile());
        Assert.Empty(store.GetRecords(Day));
        Assert.False(store.IsExcused(Day));
    }

    [Fact]
    public void Saves_and_replaces_the_one_profile()
    {
        var store = CreateStore();
        store.SaveProfile(new Profile("احمد", Gender.Male, Day));
        store.SaveProfile(new Profile("احمد علی", Gender.Male, Day));

        Assert.Equal(new Profile("احمد علی", Gender.Male, Day), store.GetProfile());
    }

    [Fact]
    public void Saves_reads_and_deletes_a_record()
    {
        var store = CreateStore();
        var record = new PrayerRecord(Day, Prayer.Asr, PrayerStatus.OnTime, Now);

        store.SaveRecord(record);
        Assert.Equal([record], store.GetRecords(Day));

        Assert.True(store.DeleteRecord(Day, Prayer.Asr));
        Assert.Empty(store.GetRecords(Day));
        Assert.False(store.DeleteRecord(Day, Prayer.Asr));
    }

    [Fact]
    public void A_second_record_for_the_same_prayer_replaces_the_first()
    {
        var store = CreateStore();
        store.SaveRecord(new PrayerRecord(Day, Prayer.Zuhr, PrayerStatus.OnTime, Now));
        var replacement = new PrayerRecord(Day, Prayer.Zuhr, PrayerStatus.Qaza, Now.AddMinutes(5));
        store.SaveRecord(replacement);

        Assert.Equal([replacement], store.GetRecords(Day));
    }

    [Fact]
    public void Records_come_back_by_day_in_prayer_order()
    {
        var store = CreateStore();
        store.SaveRecord(new PrayerRecord(Day, Prayer.Isha, PrayerStatus.OnTime, Now));
        store.SaveRecord(new PrayerRecord(Day, Prayer.Fajr, PrayerStatus.Qaza, Now));
        store.SaveRecord(new PrayerRecord(Day.AddDays(-1), Prayer.Asr, PrayerStatus.OnTime, Now));
        store.SaveRecord(new PrayerRecord(Day.AddDays(-3), Prayer.Asr, PrayerStatus.OnTime, Now));

        Assert.Equal([Prayer.Fajr, Prayer.Isha], store.GetRecords(Day).Select(r => r.Prayer));
        Assert.Equal(3, store.GetRecords(Day.AddDays(-1), Day).Count);
        Assert.Equal([Day.AddDays(-1), Day, Day], store.GetRecords(Day.AddDays(-2), Day).Select(r => r.PrayerDay));
    }

    [Fact]
    public void Keeps_the_recorded_instant()
    {
        var store = CreateStore();
        var at = new DateTimeOffset(2026, 11, 28, 10, 51, 7, TimeSpan.Zero);
        store.SaveRecord(new PrayerRecord(Day, Prayer.Asr, PrayerStatus.OnTime, at));

        Assert.Equal(at, store.GetRecords(Day)[0].RecordedAt);
    }

    [Theory]
    [InlineData(PrayerStatus.Upcoming)]
    [InlineData(PrayerStatus.Current)]
    [InlineData(PrayerStatus.Missed)]
    [InlineData(PrayerStatus.Excused)]
    public void Only_on_time_or_qaza_is_stored(PrayerStatus status)
    {
        var store = CreateStore();

        Assert.Throws<ArgumentException>(() => store.SaveRecord(new PrayerRecord(Day, Prayer.Asr, status, Now)));
        Assert.Empty(store.GetRecords(Day));
    }

    [Fact]
    public void Toggles_excused_days()
    {
        var store = CreateStore();

        Assert.True(store.SetExcused(Day, true));
        Assert.False(store.SetExcused(Day, true));
        Assert.True(store.IsExcused(Day));
        Assert.False(store.IsExcused(Day.AddDays(1)));
        Assert.True(store.SetExcused(Day, false));
        Assert.False(store.SetExcused(Day, false));
        Assert.False(store.IsExcused(Day));
    }

    [Fact]
    public void Excusing_a_day_keeps_its_records()
    {
        var store = CreateStore();
        store.SaveRecord(new PrayerRecord(Day, Prayer.Fajr, PrayerStatus.OnTime, Now));
        store.SetExcused(Day, true);
        store.SetExcused(Day, false);

        Assert.Single(store.GetRecords(Day));
    }
}

public sealed class FakePrayerStoreContractTests : PrayerStoreContractTests
{
    protected override IPrayerStore CreateStore() => new FakePrayerStore();
}
