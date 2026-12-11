using MeriNamaz.Core.Places;
using MeriNamaz.Core.Storage;
using MeriNamaz.Data;
using SQLite;

namespace MeriNamaz.Core.Tests;

/// <summary>What every <see cref="ILocationStore"/> must do (LOC-3); the fake and SQLite run them.</summary>
public abstract class LocationStoreContractTests
{
    protected abstract ILocationStore CreateStore();

    private static readonly DateOnly First = new(2026, 12, 1);
    private static readonly DateOnly Change = new(2026, 12, 11);

    private static LocationEntry Rawalpindi(DateOnly from) => LocationEntry.Of(PlaceCatalog.Find("rawalpindi")!, from);

    [Fact]
    public void Starts_empty()
    {
        var store = CreateStore();

        Assert.Null(store.GetCurrentLocation());
        Assert.Null(store.GetLocation(First));
        Assert.Empty(store.GetLocationHistory());
    }

    [Fact]
    public void Reads_back_what_was_added()
    {
        var store = CreateStore();
        var entry = Rawalpindi(First);

        store.AddLocation(entry);

        Assert.Equal(entry, store.GetCurrentLocation());
        Assert.Equal([entry], store.GetLocationHistory());
        Assert.Equal("راولپنڈی", store.GetCurrentLocation()!.UrduName);
        Assert.Same(CalculationMethod.Karachi, store.GetCurrentLocation()!.Location.Method);
    }

    [Fact]
    public void Lookup_on_before_and_after_a_change()
    {
        var store = CreateStore();
        store.AddLocation(LocationEntry.Okara(First));
        store.AddLocation(Rawalpindi(Change));

        Assert.Equal("okara", store.GetLocation(First)!.PlaceId);
        Assert.Equal("okara", store.GetLocation(Change.AddDays(-1))!.PlaceId);
        Assert.Equal("rawalpindi", store.GetLocation(Change)!.PlaceId);
        Assert.Equal("rawalpindi", store.GetLocation(Change.AddDays(30))!.PlaceId);
        Assert.Equal("rawalpindi", store.GetCurrentLocation()!.PlaceId);
    }

    [Fact]
    public void A_day_before_the_first_row_gets_the_first_row()
    {
        var store = CreateStore();
        store.AddLocation(Rawalpindi(Change));

        Assert.Equal("rawalpindi", store.GetLocation(Change.AddDays(-5))!.PlaceId);
    }

    [Fact]
    public void A_second_row_for_the_same_day_replaces_the_first()
    {
        var store = CreateStore();
        store.AddLocation(LocationEntry.Okara(Change));
        store.AddLocation(Rawalpindi(Change));

        Assert.Equal([Rawalpindi(Change)], store.GetLocationHistory());
    }

    [Fact]
    public void History_is_oldest_first()
    {
        var store = CreateStore();
        store.AddLocation(Rawalpindi(Change));
        store.AddLocation(LocationEntry.Okara(First));

        Assert.Equal([First, Change], store.GetLocationHistory().Select(e => e.EffectiveFrom));
    }

    [Fact]
    public void Okara_keeps_v1s_exact_coordinates()
    {
        var store = CreateStore();
        store.AddLocation(LocationEntry.Okara(First));

        var okara = store.GetCurrentLocation()!.Location;
        Assert.Equal(Location.Okara.Latitude, okara.Latitude);
        Assert.Equal(Location.Okara.Longitude, okara.Longitude);
        Assert.Equal(Location.PakistanTimeZoneId, okara.TimeZoneId);
    }
}

public sealed class InMemoryLocationStoreContractTests : LocationStoreContractTests
{
    protected override ILocationStore CreateStore() => new InMemoryLocationStore();
}

public sealed class SqliteLocationStoreContractTests : LocationStoreContractTests, IDisposable
{
    private readonly TempDatabase _db = new();

    protected override ILocationStore CreateStore() => _db.Open();

    public void Dispose() => _db.Dispose();
}

/// <summary>LOC-3's schema v3 migration: existing users stay on Okara.</summary>
public sealed class LocationMigrationTests : IDisposable
{
    private static readonly DateOnly Onboarded = new(2026, 11, 28);
    private static readonly DateTimeOffset Now = PakistanTime.At(Onboarded, new TimeOnly(15, 51));

    private readonly TempDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private void WriteVersion2FileWithData()
    {
        using var v2 = new SqlitePrayerStore(_db.Path, targetVersion: 2);
        v2.SaveProfile(new Profile("احمد", Gender.Male, Onboarded));
        v2.SaveRecord(new PrayerRecord(Onboarded, Prayer.Asr, PrayerStatus.OnTime, Now));
        v2.SaveRecord(new PrayerRecord(Onboarded.AddDays(3), Prayer.Fajr, PrayerStatus.Qaza, Now.AddDays(3)));
        v2.SetExcused(Onboarded.AddDays(1), true);
        v2.SaveNotificationSettings(new(EndingSoon: false, GentleReminders: true));
        Assert.Equal(2, v2.FileVersion);
    }

    [Fact]
    public void A_version_2_file_gets_one_Okara_row_from_its_onboarding_date()
    {
        WriteVersion2FileWithData();

        var store = _db.Open();

        Assert.Equal(3, store.FileVersion);
        Assert.Equal([LocationEntry.Okara(Onboarded)], store.GetLocationHistory());
    }

    [Fact]
    public void Migration_keeps_the_data_intact()
    {
        WriteVersion2FileWithData();

        var store = _db.Open();

        Assert.Equal(new Profile("احمد", Gender.Male, Onboarded), store.GetProfile());
        Assert.Equal(2, store.GetRecords(Onboarded, Onboarded.AddDays(3)).Count);
        Assert.True(store.IsExcused(Onboarded.AddDays(1)));
        Assert.Equal(new(false, true), store.GetNotificationSettings());
    }

    [Fact]
    public void The_migrated_Okara_row_has_v1s_exact_constants()
    {
        WriteVersion2FileWithData();
        _db.Open().Dispose();

        using var raw = new SQLiteConnection(_db.Path);
        var row = raw.Query<RawRow>(
            "SELECT place_id AS PlaceId, name_ur AS NameUr, latitude AS Latitude, longitude AS Longitude, timezone AS TimeZone, method AS Method FROM location_history").Single();

        Assert.Equal(("okara", "اوکاڑہ", 30.81, 73.45, "Asia/Karachi", "karachi"),
            (row.PlaceId, row.NameUr, row.Latitude, row.Longitude, row.TimeZone, row.Method));
    }

    [Fact]
    public void Reopening_does_not_migrate_again()
    {
        WriteVersion2FileWithData();
        _db.Open().AddLocation(LocationEntry.Of(PlaceCatalog.Find("lahore")!, Onboarded.AddDays(10)));

        var reopened = _db.Open();

        Assert.Equal(2, reopened.GetLocationHistory().Count);
    }

    [Fact]
    public void A_version_2_file_before_onboarding_gets_no_row()
    {
        using (var v2 = new SqlitePrayerStore(_db.Path, targetVersion: 2))
            Assert.Null(v2.GetProfile());

        Assert.Empty(_db.Open().GetLocationHistory());
    }

    [Fact]
    public void A_fresh_file_starts_with_no_location()
    {
        Assert.Empty(_db.Open().GetLocationHistory());
    }

    [Fact]
    public void Wipe_clears_the_history()
    {
        var store = _db.Open();
        store.AddLocation(LocationEntry.Okara(Onboarded));

        store.Wipe();

        Assert.Empty(store.GetLocationHistory());
    }

    private sealed class RawRow
    {
        public string PlaceId { get; set; } = "";
        public string NameUr { get; set; } = "";
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string TimeZone { get; set; } = "";
        public string Method { get; set; } = "";
    }
}
