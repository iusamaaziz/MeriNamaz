using MeriNamaz.Core.Notifications;
using MeriNamaz.Data;
using SQLite;

namespace MeriNamaz.Core.Tests;

/// <summary>What every <see cref="INotificationStore"/> must do (NTF-2): run on the in-memory fake and on SQLite.</summary>
public abstract class NotificationStoreContractTests
{
    protected abstract INotificationStore CreateStore();

    private static readonly DateOnly Day = new(2026, 12, 7);
    private static readonly DateTimeOffset Now = PakistanTime.At(Day, new TimeOnly(16, 29));

    [Fact]
    public void Both_switches_start_on()
    {
        Assert.Equal(new NotificationSettings(EndingSoon: true, GentleReminders: true), CreateStore().GetNotificationSettings());
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Saves_and_reads_the_switches(bool endingSoon, bool gentle)
    {
        var store = CreateStore();
        store.SaveNotificationSettings(new NotificationSettings(!endingSoon, !gentle));
        store.SaveNotificationSettings(new NotificationSettings(endingSoon, gentle));

        Assert.Equal(new NotificationSettings(endingSoon, gentle), store.GetNotificationSettings());
    }

    [Fact]
    public void Sleep_settings_start_at_their_defaults()
    {
        var settings = CreateStore().GetNotificationSettings();

        Assert.True(settings.Bedtime);
        Assert.Equal(TimeSpan.FromHours(7), settings.SleepTarget);
        Assert.Equal(TimeSpan.FromMinutes(15), settings.WakeOffset);
        Assert.False(settings.WakeAlarm);
        Assert.Equal(NotificationSettings.Default, settings);
    }

    [Theory]
    [InlineData(false, 360, 0, true)]
    [InlineData(true, 390, 30, false)]
    [InlineData(true, 450, 45, true)]
    [InlineData(false, 540, 15, false)]
    public void Saves_and_reads_the_sleep_settings(bool bedtime, int target, int offset, bool alarm)
    {
        var store = CreateStore();
        var saved = new NotificationSettings(EndingSoon: false, GentleReminders: true, bedtime, target, offset, alarm);
        store.SaveNotificationSettings(saved);

        Assert.Equal(saved, store.GetNotificationSettings());
    }

    [Theory]
    [InlineData(0, 15)]
    [InlineData(420, -15)]
    [InlineData(425, 15)]
    [InlineData(600, 60)]
    public void A_sleep_value_that_is_not_a_choice_reads_back_as_the_default(int target, int offset)
    {
        var store = CreateStore();
        store.SaveNotificationSettings(new NotificationSettings(SleepTargetMinutes: target, WakeOffsetMinutes: offset));

        var read = store.GetNotificationSettings();

        Assert.Contains(read.SleepTargetMinutes, NotificationSettings.SleepTargetChoices);
        Assert.Contains(read.WakeOffsetMinutes, NotificationSettings.WakeOffsetChoices);
        Assert.Equal(NotificationSettings.SleepTargetChoices.Contains(target) ? target : 420, read.SleepTargetMinutes);
        Assert.Equal(NotificationSettings.WakeOffsetChoices.Contains(offset) ? offset : 15, read.WakeOffsetMinutes);
    }

    [Fact]
    public void The_log_starts_empty()
    {
        Assert.Empty(CreateStore().GetSent(Day.AddDays(-60), Day));
    }

    [Fact]
    public void Appends_and_reads_the_log_by_prayer_day_oldest_first()
    {
        var store = CreateStore();
        var asr = new SentNotification(NotificationKind.EndingSoon, "ending:asr", Day, Now);
        var r3 = new SentNotification(NotificationKind.Gentle, "r3:7", Day, Now.AddHours(-8));
        var older = new SentNotification(NotificationKind.EndingSoon, "ending:fajr", Day.AddDays(-2), Now.AddDays(-2));
        store.AppendSent(asr);
        store.AppendSent(r3);
        store.AppendSent(older);

        Assert.Equal([r3, asr], store.GetSent(Day, Day));
        Assert.Equal([older, r3, asr], store.GetSent(Day.AddDays(-2), Day));
        Assert.Empty(store.GetSent(Day.AddDays(1), Day.AddDays(3)));
    }

    [Fact]
    public void Keeps_the_sent_instant_and_the_key_exactly()
    {
        var store = CreateStore();
        var at = new DateTimeOffset(2026, 12, 7, 11, 29, 3, TimeSpan.Zero);
        store.AppendSent(new SentNotification(NotificationKind.Gentle, "r2:fajr", Day, at));

        var sent = Assert.Single(store.GetSent(Day, Day));
        Assert.Equal(at, sent.SentAt);
        Assert.Equal("r2:fajr", sent.Key);
        Assert.Equal(NotificationKind.Gentle, sent.Kind);
    }

    [Fact]
    public void Pruning_keeps_the_last_60_days()
    {
        var store = CreateStore();
        for (var back = 0; back <= 70; back++)
            store.AppendSent(new SentNotification(NotificationKind.EndingSoon, "ending:isha", Day.AddDays(-back), Now.AddDays(-back)));

        var removed = store.PruneSent(Day.AddDays(-(NotificationSettings.LogDays - 1)));

        Assert.Equal(11, removed);
        var left = store.GetSent(DateOnly.MinValue, DateOnly.MaxValue);
        Assert.Equal(NotificationSettings.LogDays, left.Count);
        Assert.Equal(Day.AddDays(-59), left[0].PrayerDay);
        Assert.Equal(0, store.PruneSent(Day.AddDays(-59)));
    }
}

public sealed class FakeNotificationStoreContractTests : NotificationStoreContractTests
{
    protected override INotificationStore CreateStore() => new FakeNotificationStore();
}

public sealed class SqliteNotificationStoreContractTests : NotificationStoreContractTests, IDisposable
{
    private readonly TempDatabase _db = new();

    protected override INotificationStore CreateStore() => _db.Open();

    public void Dispose() => _db.Dispose();
}

/// <summary>Schema version 2 (NTF-2): an existing version-1 file keeps its data.</summary>
public sealed class SchemaV2MigrationTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 12, 7);
    private static readonly DateTimeOffset Now = PakistanTime.At(Day, new TimeOnly(16, 29));

    private readonly TempDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public void A_version_1_file_with_data_migrates_to_2_intact()
    {
        using (var v1 = new SqlitePrayerStore(_db.Path, targetVersion: 1))
        {
            Assert.Equal(1, v1.FileVersion);
            v1.SaveProfile(new Profile("Usama", Gender.Male, Day.AddDays(-3)));
            v1.SaveRecord(new Storage.PrayerRecord(Day, Prayer.Fajr, PrayerStatus.OnTime, Now));
            v1.SaveRecord(new Storage.PrayerRecord(Day.AddDays(-1), Prayer.Isha, PrayerStatus.Qaza, Now));
            v1.SetExcused(Day.AddDays(-2), true);
        }

        using (var raw = new SQLiteConnection(_db.Path))
            Assert.Equal(0, raw.ExecuteScalar<int>("SELECT COUNT(*) FROM sqlite_master WHERE name = 'notification_log'"));

        var v2 = _db.Open();

        Assert.Equal(SqlitePrayerStore.SchemaVersion, v2.FileVersion);  // 2, then any later migrations
        Assert.Equal(new Profile("Usama", Gender.Male, Day.AddDays(-3)), v2.GetProfile());
        Assert.Equal(2, v2.GetRecords(Day.AddDays(-1), Day).Count);
        Assert.True(v2.IsExcused(Day.AddDays(-2)));
        Assert.Equal(NotificationSettings.Default, v2.GetNotificationSettings());
        v2.AppendSent(new SentNotification(NotificationKind.EndingSoon, "ending:asr", Day, Now));
        Assert.Single(v2.GetSent(Day, Day));
    }

    [Fact]
    public void Reopening_a_version_2_file_does_not_migrate_again()
    {
        using (var first = new SqlitePrayerStore(_db.Path))
        {
            first.SaveNotificationSettings(new NotificationSettings(EndingSoon: false));
            first.AppendSent(new SentNotification(NotificationKind.Gentle, "r1", Day, Now));
        }

        var second = _db.Open();

        Assert.Equal(SqlitePrayerStore.SchemaVersion, second.FileVersion);
        Assert.False(second.GetNotificationSettings().EndingSoon);
        Assert.Single(second.GetSent(Day, Day));
    }

    [Fact]
    public void Wipe_also_clears_the_switches_and_the_log()
    {
        var store = _db.Open();
        store.SaveNotificationSettings(new NotificationSettings(false, false));
        store.AppendSent(new SentNotification(NotificationKind.Gentle, "r1", Day, Now));

        store.Wipe();

        Assert.Equal(NotificationSettings.Default, store.GetNotificationSettings());
        Assert.Empty(store.GetSent(DateOnly.MinValue, DateOnly.MaxValue));
    }
}

/// <summary>M11's sleep settings (SLP-3) live as keys in the <c>setting</c> table from version 2: no schema change of their own.</summary>
public sealed class SleepSettingsStorageTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 12, 11);
    private static readonly DateTimeOffset Now = PakistanTime.At(Day, new TimeOnly(21, 0));

    private readonly TempDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public void They_are_rows_of_the_setting_table()
    {
        _db.Open().SaveNotificationSettings(new NotificationSettings(SleepTargetMinutes: 480, WakeAlarm: true));

        using var raw = new SQLiteConnection(_db.Path);
        Assert.Equal("480", raw.ExecuteScalar<string>("SELECT value FROM setting WHERE key = 'sleep.target_minutes'"));
        Assert.Equal("1", raw.ExecuteScalar<string>("SELECT value FROM setting WHERE key = 'sleep.wake_alarm'"));
    }

    [Fact]
    public void A_file_saved_before_them_opens_with_the_defaults_and_its_data_intact()
    {
        using (var before = new SqlitePrayerStore(_db.Path))
        {
            before.SaveProfile(new Profile("Usama", Gender.Male, Day.AddDays(-4)));
            before.SaveRecord(new Storage.PrayerRecord(Day, Prayer.Isha, PrayerStatus.OnTime, Now));
            before.AppendSent(new SentNotification(NotificationKind.Gentle, "r1", Day, Now));
        }
        // What M10 wrote: only its two keys.
        using (var raw = new SQLiteConnection(_db.Path))
        {
            raw.Execute("DELETE FROM setting");
            raw.Execute("INSERT INTO setting (key, value) VALUES ('notify.ending_soon', '0'), ('notify.gentle', '1')");
        }

        var store = _db.Open();

        Assert.Equal(new NotificationSettings(EndingSoon: false), store.GetNotificationSettings());
        Assert.Equal("Usama", store.GetProfile()!.Name);
        Assert.Single(store.GetRecords(Day));
        Assert.Single(store.GetSent(Day, Day));
    }

    [Theory]
    [InlineData("sleep.target_minutes", "seven")]
    [InlineData("sleep.target_minutes", "-420")]
    [InlineData("sleep.target_minutes", "421")]
    [InlineData("sleep.wake_offset_minutes", "")]
    [InlineData("sleep.wake_offset_minutes", "90")]
    [InlineData("sleep.bedtime", "yes")]
    [InlineData("sleep.wake_alarm", "2")]
    public void An_unreadable_or_out_of_range_stored_value_falls_back_to_the_default(string key, string value)
    {
        _db.Open();
        using (var raw = new SQLiteConnection(_db.Path))
            raw.Execute("INSERT INTO setting (key, value) VALUES (?, ?)", key, value);

        Assert.Equal(NotificationSettings.Default, _db.Open().GetNotificationSettings());
    }

    [Fact]
    public void Changing_the_switches_in_Settings_keeps_the_sleep_settings()
    {
        var store = _db.Open();
        store.SaveNotificationSettings(new NotificationSettings(Bedtime: false, SleepTargetMinutes: 480, WakeOffsetMinutes: 30, WakeAlarm: true));

        store.SaveNotificationSettings(store.GetNotificationSettings() with { EndingSoon = false });

        Assert.Equal(new NotificationSettings(false, true, false, 480, 30, true), store.GetNotificationSettings());
    }
}

public sealed class NotificationSettingsTests
{
    [Fact]
    public void The_sleep_choices_match_decision_17()
    {
        Assert.Equal([6.0, 6.5, 7, 7.5, 8, 9], NotificationSettings.SleepTargetChoices.Select(m => m / 60.0));
        Assert.Equal([0, 15, 30, 45], NotificationSettings.WakeOffsetChoices);
        Assert.Contains(NotificationSettings.DefaultSleepTargetMinutes, NotificationSettings.SleepTargetChoices);
        Assert.Contains(NotificationSettings.DefaultWakeOffsetMinutes, NotificationSettings.WakeOffsetChoices);
    }

    [Fact]
    public void Nothing_needs_the_notification_alarm_only_when_every_notification_is_off()
    {
        Assert.False(new NotificationSettings(false, false, Bedtime: true).AllOff);
        Assert.True(new NotificationSettings(false, false, Bedtime: false, WakeAlarm: true).AllOff);
    }

    [Theory]
    [InlineData("21:59", false)]
    [InlineData("22:00", true)]
    [InlineData("23:59", true)]
    [InlineData("00:00", true)]
    [InlineData("03:00", true)]
    [InlineData("06:59", true)]
    [InlineData("07:00", false)]
    [InlineData("12:00", false)]
    public void Quiet_hours_run_from_22_to_07(string time, bool quiet)
    {
        Assert.Equal(quiet, NotificationSettings.IsQuietHour(TimeOnly.Parse(time)));
    }

    [Fact]
    public void The_lead_is_20_minutes()
    {
        Assert.Equal(TimeSpan.FromMinutes(20), NotificationSettings.EndingSoonLead);
    }
}
