using MeriNamaz.Core.Storage;
using MeriNamaz.Data;
using SQLite;

namespace MeriNamaz.Core.Tests;

/// <summary>A fresh database file per test, in its own temp folder, deleted afterwards.</summary>
public sealed class TempDatabase : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("merinamaz-db-").FullName;
    private readonly List<SqlitePrayerStore> _opened = [];

    public string Path => System.IO.Path.Combine(_folder, "merinamaz.db");

    /// <summary>Opens the store on this file; every store opened here is closed on dispose.</summary>
    public SqlitePrayerStore Open()
    {
        var store = new SqlitePrayerStore(Path);
        _opened.Add(store);
        return store;
    }

    public void Dispose()
    {
        foreach (var store in _opened)
            store.Dispose();
        Directory.Delete(_folder, recursive: true);
    }
}

/// <summary>The shared <see cref="IPrayerStore"/> contract against a real SQLite file (DATA-2).</summary>
public sealed class SqlitePrayerStoreContractTests : PrayerStoreContractTests, IDisposable
{
    private readonly TempDatabase _db = new();

    protected override IPrayerStore CreateStore() => _db.Open();

    public void Dispose() => _db.Dispose();
}

/// <summary>What only the SQLite store can get wrong: surviving a reopen, and schema versions.</summary>
public sealed class SqlitePrayerStoreTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 11, 28);
    private static readonly DateTimeOffset Now = PakistanTime.At(Day, new TimeOnly(15, 51));

    private readonly TempDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Data_survives_closing_and_reopening_the_file()
    {
        using (var first = new SqlitePrayerStore(_db.Path))
        {
            first.SaveProfile(new Profile("فاطمہ", Gender.Female, Day));
            first.SaveRecord(new PrayerRecord(Day, Prayer.Fajr, PrayerStatus.Qaza, Now));
            first.SaveRecord(new PrayerRecord(Day, Prayer.Asr, PrayerStatus.OnTime, Now));
            first.SetExcused(Day.AddDays(-2), true);
        }

        var reopened = _db.Open();

        Assert.Equal(new Profile("فاطمہ", Gender.Female, Day), reopened.GetProfile());
        Assert.Equal(
            [new PrayerRecord(Day, Prayer.Fajr, PrayerStatus.Qaza, Now), new PrayerRecord(Day, Prayer.Asr, PrayerStatus.OnTime, Now)],
            reopened.GetRecords(Day));
        Assert.True(reopened.IsExcused(Day.AddDays(-2)));
    }

    [Fact]
    public void A_new_file_is_created_at_the_current_schema_version()
    {
        Assert.False(File.Exists(_db.Path));

        var store = _db.Open();

        Assert.True(File.Exists(_db.Path));
        Assert.Equal(SqlitePrayerStore.SchemaVersion, store.FileVersion);
    }

    [Fact]
    public void An_old_version_file_is_migrated_to_the_current_version()
    {
        // A version-0 file: a SQLite database with none of our tables, the oldest "old version" there is.
        using (var raw = new SQLiteConnection(_db.Path))
            Assert.Equal(0, raw.ExecuteScalar<int>("PRAGMA user_version"));

        var store = _db.Open();

        Assert.Equal(SqlitePrayerStore.SchemaVersion, store.FileVersion);
        store.SaveRecord(new PrayerRecord(Day, Prayer.Zuhr, PrayerStatus.OnTime, Now));
        Assert.Single(store.GetRecords(Day));
    }

    [Fact]
    public void Reopening_a_current_file_runs_no_migration_again()
    {
        using (var first = new SqlitePrayerStore(_db.Path))
            first.SaveRecord(new PrayerRecord(Day, Prayer.Maghrib, PrayerStatus.OnTime, Now));

        // A second CREATE TABLE would throw "table already exists", so opening again proves the skip.
        var second = _db.Open();

        Assert.Equal(SqlitePrayerStore.SchemaVersion, second.FileVersion);
        Assert.Single(second.GetRecords(Day));
    }

    [Fact]
    public void A_file_from_a_newer_app_is_refused_and_left_untouched()
    {
        var newer = SqlitePrayerStore.SchemaVersion + 1;
        using (var raw = new SQLiteConnection(_db.Path))
            raw.Execute($"PRAGMA user_version = {newer}");

        var error = Assert.Throws<InvalidOperationException>(() => new SqlitePrayerStore(_db.Path));
        Assert.Contains("newer", error.Message);

        using var check = new SQLiteConnection(_db.Path);
        Assert.Equal(newer, check.ExecuteScalar<int>("PRAGMA user_version"));
        Assert.Equal(0, check.ExecuteScalar<int>("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table'"));
    }

    [Fact]
    public void The_database_rejects_a_status_that_is_not_on_time_or_qaza()
    {
        // The CHECK constraint is a second line behind PrayerRecord.Validated().
        _db.Open().Dispose();
        using var raw = new SQLiteConnection(_db.Path);

        Assert.Throws<SQLiteException>(() =>
            raw.Execute("INSERT INTO prayer_record (prayer_day, prayer, status, recorded_at) VALUES (1, 0, 4, 0)"));
    }

    [Fact]
    public void Wipe_empties_the_store_but_keeps_it_usable()
    {
        using var store = new SqlitePrayerStore(_db.Path);
        var day = new DateOnly(2026, 12, 7);
        store.SaveProfile(new Profile("احمد", Gender.Male, day));
        store.SaveRecord(new Storage.PrayerRecord(day, Prayer.Asr, PrayerStatus.OnTime, DateTimeOffset.UnixEpoch));
        store.SetExcused(day, true);

        store.Wipe();

        Assert.Null(store.GetProfile());
        Assert.Empty(store.GetRecords(day));
        Assert.False(store.IsExcused(day));
        Assert.Equal(SqlitePrayerStore.SchemaVersion, store.FileVersion);
        store.SaveProfile(new Profile("عائشہ", Gender.Female, day));
        Assert.Equal("عائشہ", store.GetProfile()?.Name);
    }
}
