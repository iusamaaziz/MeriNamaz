using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Reminders;

namespace MeriNamaz.Core.Tests;

/// <summary>NTF-10: each debug seed makes exactly its rule fire, at its slot, and nothing else that day.</summary>
public class ReminderSeedTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);
    private static readonly DayWindows W = DayWindows.For(Today);

    /// <summary>R2's Fajr nudge is skipped while bedtime is on (M11), so its seed is checked with bedtime off.</summary>
    private static FakeNotificationStore NotesFor(string seed)
    {
        var notes = new FakeNotificationStore();
        if (seed == "fajr-misses")
            notes.SaveNotificationSettings(new NotificationSettings(Bedtime: false));
        return notes;
    }

    [Theory]
    [InlineData("fajr-misses", "r2:fajr")]
    [InlineData("missed-today", "r1")]
    [InlineData("streak-7", "r3:7:")]
    [InlineData("idle", "r4")]
    public void Each_seed_fires_its_rule_at_its_slot(string seed, string key)
    {
        var store = new FakePrayerStore();
        var notes = NotesFor(seed);
        StoreSeeder.SeedReminder(store, seed, Today);

        var next = ReminderPlanner.Next(ReminderContext.Load(store, notes, W.Fajr.Start));

        Assert.NotNull(next);
        Assert.StartsWith(key, next.Key);
        var slot = key is "r1" or "r2:fajr" ? W.Isha.Start.AddMinutes(30) : PakistanTime.At(Today, new TimeOnly(8, 0));
        Assert.Equal(slot, next.FireAt);
    }

    [Fact]
    public void Missed_today_names_both_prayers()
    {
        var store = new FakePrayerStore();
        StoreSeeder.SeedReminder(store, "missed-today", Today);

        var next = ReminderPlanner.Next(ReminderContext.Load(store, new FakeNotificationStore(), W.Fajr.Start));

        Assert.Equal([Prayer.Zuhr, Prayer.Maghrib], next?.Reminder?.Prayers);
    }

    [Theory]
    [InlineData("fajr-misses")]
    [InlineData("missed-today")]
    [InlineData("streak-7")]
    [InlineData("idle")]
    public void After_it_is_sent_nothing_else_comes_that_day(string seed)
    {
        var store = new FakePrayerStore();
        var notes = NotesFor(seed);
        StoreSeeder.SeedReminder(store, seed, Today);
        var first = ReminderPlanner.Next(ReminderContext.Load(store, notes, W.Fajr.Start))!;
        notes.AppendSent(new SentNotification(NotificationKind.Gentle, first.Key, first.PrayerDay, first.FireAt));

        for (var now = first.FireAt; now < W.Day.End; now = now.AddMinutes(10))
            Assert.Null(ReminderPlanner.Next(ReminderContext.Load(store, notes, now)));
    }

    [Fact]
    public void An_unknown_seed_is_refused()
    {
        Assert.Throws<ArgumentException>(() => StoreSeeder.SeedReminder(new FakePrayerStore(), "nope", Today));
    }
}
