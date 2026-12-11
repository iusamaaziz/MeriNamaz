using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Places;
using MeriNamaz.Core.Reminders;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Tests;

/// <summary>
/// LOC-6: after a change of city, what is planned outside the day service (notifications and
/// reminders) follows the new city's times, while the history it reads is the person's own records.
/// </summary>
public sealed class LocationChangeTests
{
    private static readonly DateOnly Day = new(2026, 12, 8);
    private static readonly PrayerTimeCalculator Rawalpindi = PrayerTimeCalculator.For(Location.Of(PlaceCatalog.Find("rawalpindi")!));

    [Fact]
    public void Calculators_are_shared_per_location()
    {
        var place = Location.Of(PlaceCatalog.Find("multan")!);

        Assert.Same(PrayerTimeCalculator.For(place), PrayerTimeCalculator.For(place));
        Assert.Same(PrayerTimeCalculator.Default, PrayerTimeCalculator.For(Location.Okara));
        Assert.Same(PrayerTimeCalculator.Default, PrayerTimeCalculator.For(Location.Of(PlaceCatalog.Okara)));
    }

    [Fact]
    public void Ending_soon_follows_the_new_citys_windows()
    {
        var store = new FakePrayerStore();
        store.SaveProfile(new Profile("احمد", Gender.Male, Day.AddDays(-3)));
        var now = PakistanTime.At(Day, new TimeOnly(9, 0));

        var okara = ReminderContext.Load(store, new FakeNotificationStore(), now);
        var pindi = ReminderContext.Load(store, new FakeNotificationStore(), now, Rawalpindi);

        Assert.Equal(DayWindows.For(Day, Rawalpindi).Zuhr, pindi.Today.Zuhr);
        var okaraPlan = EndingSoonPlanner.Plan(okara.Today, [], false, okara.Profile, NotificationSettings.Default, now, []);
        var pindiPlan = EndingSoonPlanner.Plan(pindi.Today, [], false, pindi.Profile, NotificationSettings.Default, now, []);
        Assert.Equal(okaraPlan.Select(p => p.Key), pindiPlan.Select(p => p.Key));
        Assert.NotEqual(okaraPlan.Select(p => p.FireAt), pindiPlan.Select(p => p.FireAt));
        Assert.All(pindiPlan, p => Assert.Equal(
            EndingSoonPlanner.CountdownTo(pindi.Today, p.Prayer!.Value) - NotificationSettings.EndingSoonLead, p.FireAt));
    }

    [Fact]
    public void Tomorrows_Fajr_for_R2_comes_from_the_new_city()
    {
        var store = new FakePrayerStore();
        store.SaveProfile(new Profile("احمد", Gender.Male, Day.AddDays(-3)));

        var ctx = ReminderContext.Load(store, new FakeNotificationStore(), PakistanTime.At(Day, new TimeOnly(9, 0)), Rawalpindi);

        Assert.Same(Rawalpindi, ctx.Calculator);
        Assert.Equal(Rawalpindi.For(Day.AddDays(1)).Fajr, new DayWindows(PrayerDay.For(Day.AddDays(1), ctx.Calculator)).Fajr.Start);
    }

    [Fact]
    public void Past_days_and_the_streak_read_records_not_times()
    {
        // The reminder history is built from what was recorded, so a city change can't turn an
        // on-time day into a missed one.
        var store = new FakePrayerStore();
        store.SaveProfile(new Profile("احمد", Gender.Male, Day.AddDays(-3)));
        foreach (var prayer in Enum.GetValues<Prayer>())
            store.SaveRecord(new PrayerRecord(Day.AddDays(-1), prayer, PrayerStatus.OnTime, PakistanTime.At(Day.AddDays(-1), new TimeOnly(12, 0))));

        var now = PakistanTime.At(Day, new TimeOnly(9, 0));
        var okara = ReminderContext.Load(store, new FakeNotificationStore(), now);
        var pindi = ReminderContext.Load(store, new FakeNotificationStore(), now, Rawalpindi);

        Assert.True(okara.History[0].AllOnTime);
        Assert.Equal(okara.History.Select(d => d.Statuses), pindi.History.Select(d => d.Statuses));
    }
}
