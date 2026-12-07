using System.Globalization;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Tests;

/// <summary>NTF-3: "prayer ending soon" fire times and the rules around them.</summary>
public class EndingSoonPlannerTests
{
    private static readonly Profile Man = new("احمد", Gender.Male, new DateOnly(2026, 11, 1));
    private static readonly Profile Woman = new("فاطمہ", Gender.Female, new DateOnly(2026, 11, 1));
    private static readonly NotificationSettings On = NotificationSettings.Default;
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    private static DayWindows For(string iso) => DayWindows.For(DateOnly.Parse(iso, CultureInfo.InvariantCulture));

    private static DateTimeOffset At(DayWindows w, string hhmm) =>
        PakistanTime.At(w.Day.Date, TimeOnly.Parse(hhmm, CultureInfo.InvariantCulture));

    private static PrayerRecord Recorded(DayWindows w, Prayer prayer) =>
        new(w.Day.Date, prayer, PrayerStatus.OnTime, w[prayer].Start);

    private static IReadOnlyList<PlannedNotification> PlanAtFajr(DayWindows w, Profile? profile = null, IReadOnlyCollection<PrayerRecord>? records = null, bool excused = false) =>
        EndingSoonPlanner.Plan(w, records ?? [], excused, profile ?? Man, On, w.Fajr.Start);

    private static string Hhmm(DateTimeOffset instant) => PakistanTime.ToLocal(instant).ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The five fire times, pinned to the engine's Okara times (window end − 20; Asr: sunset − 35).</summary>
    [Theory]
    [InlineData("2026-11-28", "06:23", "14:25", "16:29", "18:09", "22:52")]
    [InlineData("2027-06-21", "04:44", "15:25", "18:37", "20:30", "22:59")]
    public void Five_fire_times_one_per_prayer(string date, string fajr, string zuhr, string asr, string maghrib, string isha)
    {
        var w = For(date);

        var plan = PlanAtFajr(w);

        Assert.Equal([Prayer.Fajr, Prayer.Zuhr, Prayer.Asr, Prayer.Maghrib, Prayer.Isha], plan.Select(p => p.Prayer!.Value));
        Assert.Equal([fajr, zuhr, asr, maghrib, isha], plan.Select(p => Hhmm(p.FireAt)));
    }

    [Theory]
    [InlineData("2026-11-28")]
    [InlineData("2027-06-21")]
    public void Fire_times_follow_the_windows(string date)
    {
        var w = For(date);

        var plan = PlanAtFajr(w).ToDictionary(p => p.Prayer!.Value);

        foreach (var prayer in new[] { Prayer.Fajr, Prayer.Zuhr, Prayer.Maghrib, Prayer.Isha })
        {
            Assert.Equal(w[prayer].End.AddMinutes(-20), plan[prayer].FireAt);
            Assert.Equal(w[prayer].End, plan[prayer].CountdownTo);
            Assert.Equal(w[prayer].End, plan[prayer].ExpiresAt);
        }

        Assert.Equal(w.Asr.End.AddMinutes(-35), plan[Prayer.Asr].FireAt);
        Assert.Equal(w.EndOfAsrMakrooh.Start, plan[Prayer.Asr].CountdownTo);
        Assert.Equal(w.Asr.End, plan[Prayer.Asr].ExpiresAt);
        Assert.Equal(w.Isha.End, w.Day.IslamicMidnight);
        Assert.All(plan.Values, p =>
        {
            Assert.Equal(NotificationKind.EndingSoon, p.Kind);
            Assert.Equal(w.Day.Date, p.PrayerDay);
            Assert.Equal(EndingSoonPlanner.KeyFor(p.Prayer!.Value), p.Key);
        });
    }

    [Fact]
    public void Keys_are_stable()
    {
        Assert.Equal("ending:fajr", EndingSoonPlanner.KeyFor(Prayer.Fajr));
        Assert.Equal("ending:isha", EndingSoonPlanner.KeyFor(Prayer.Isha));
    }

    [Fact]
    public void Recorded_prayers_drop_out()
    {
        var w = For("2026-11-28");

        var plan = PlanAtFajr(w, records: [Recorded(w, Prayer.Fajr), Recorded(w, Prayer.Asr)]);

        Assert.Equal([Prayer.Zuhr, Prayer.Maghrib, Prayer.Isha], plan.Select(p => p.Prayer!.Value));
    }

    [Fact]
    public void A_womans_excused_day_plans_nothing()
    {
        Assert.Empty(PlanAtFajr(For("2026-11-28"), Woman, excused: true));
    }

    [Fact]
    public void A_mans_profile_ignores_an_excused_date()
    {
        Assert.Equal(5, PlanAtFajr(For("2026-11-28"), Man, excused: true).Count);
    }

    [Fact]
    public void Nothing_before_onboarding_or_with_the_switch_off()
    {
        var w = For("2026-11-28");

        Assert.Empty(EndingSoonPlanner.Plan(w, [], false, null, On, w.Fajr.Start));
        Assert.Empty(EndingSoonPlanner.Plan(w, [], false, Man, new NotificationSettings(EndingSoon: false), w.Fajr.Start));
        Assert.Equal(5, EndingSoonPlanner.Plan(w, [], false, Man, new NotificationSettings(GentleReminders: false), w.Fajr.Start).Count);
    }

    [Fact]
    public void A_notification_already_sent_is_not_planned_again()
    {
        var w = For("2026-11-28");
        var asrFire = w.Asr.End.AddMinutes(-35);
        IReadOnlyCollection<SentNotification> sent =
        [
            new(NotificationKind.EndingSoon, "ending:asr", w.Day.Date, asrFire),
            new(NotificationKind.EndingSoon, "ending:maghrib", w.Day.Date.AddDays(-1), asrFire.AddDays(-1)),
        ];

        var plan = EndingSoonPlanner.Plan(w, [], false, Man, On, asrFire.AddMinutes(2), sent);

        Assert.Equal([Prayer.Maghrib, Prayer.Isha], plan.Select(p => p.Prayer!.Value));
    }

    /// <summary>One second before, at and after each fire time: the plan keeps it until it is due, then posts it now.</summary>
    [Theory]
    [InlineData(Prayer.Fajr)]
    [InlineData(Prayer.Zuhr)]
    [InlineData(Prayer.Asr)]
    [InlineData(Prayer.Maghrib)]
    [InlineData(Prayer.Isha)]
    public void Around_each_fire_time(Prayer prayer)
    {
        var w = For("2026-11-28");
        var fireAt = EndingSoonPlanner.CountdownTo(w, prayer) - NotificationSettings.EndingSoonLead;

        PlannedNotification? Find(DateTimeOffset now) =>
            EndingSoonPlanner.Plan(w, [], false, Man, On, now).SingleOrDefault(p => p.Prayer == prayer);

        Assert.Equal(fireAt, Find(fireAt - OneSecond)?.FireAt);
        Assert.Equal(fireAt, Find(fireAt)?.FireAt);
        Assert.Equal(fireAt + OneSecond, Find(fireAt + OneSecond)?.FireAt);
    }

    [Fact]
    public void After_a_reboot_with_10_minutes_left_it_fires_now()
    {
        var w = For("2026-11-28");
        var now = w.Maghrib.End.AddMinutes(-10);

        var maghrib = Assert.Single(EndingSoonPlanner.Plan(w, [], false, Man, On, now), p => p.Prayer == Prayer.Maghrib);

        Assert.Equal(now, maghrib.FireAt);
        Assert.True(EndingSoonPlanner.ShouldPost(maghrib, [], false, Man, On, now));
    }

    [Fact]
    public void After_a_reboot_with_3_minutes_left_it_is_skipped()
    {
        var w = For("2026-11-28");

        var plan = EndingSoonPlanner.Plan(w, [], false, Man, On, w.Maghrib.End.AddMinutes(-3));

        Assert.DoesNotContain(plan, p => p.Prayer == Prayer.Maghrib);
        Assert.Equal([Prayer.Isha], plan.Select(p => p.Prayer!.Value));
    }

    [Fact]
    public void Asr_counts_its_minimum_against_the_makrooh_start()
    {
        var w = For("2026-11-28");

        Assert.Contains(EndingSoonPlanner.Plan(w, [], false, Man, On, w.EndOfAsrMakrooh.Start.AddMinutes(-5)), p => p.Prayer == Prayer.Asr);
        Assert.DoesNotContain(EndingSoonPlanner.Plan(w, [], false, Man, On, w.EndOfAsrMakrooh.Start.AddMinutes(-4)), p => p.Prayer == Prayer.Asr);
    }

    [Fact]
    public void After_Islamic_midnight_the_plan_is_empty()
    {
        var w = For("2026-11-28");

        Assert.Empty(EndingSoonPlanner.Plan(w, [], false, Man, On, w.Day.IslamicMidnight));
        Assert.Empty(EndingSoonPlanner.Plan(w, [], false, Man, On, w.Day.NextFajr - OneSecond));
    }

    [Fact]
    public void At_Fajr_the_new_days_plan_starts()
    {
        var yesterday = For("2026-11-28");
        var fajr = yesterday.Day.NextFajr;
        var today = DayWindows.At(fajr);

        var plan = EndingSoonPlanner.Plan(today, [], false, Man, On, fajr);

        Assert.Equal(new DateOnly(2026, 11, 29), today.Day.Date);
        Assert.Equal(5, plan.Count);
        Assert.All(plan, p => Assert.Equal(today.Day.Date, p.PrayerDay));
    }

    [Fact]
    public void ShouldPost_rechecks_at_fire_time()
    {
        var w = For("2026-11-28");
        var asr = Assert.Single(PlanAtFajr(w), p => p.Prayer == Prayer.Asr);
        var at = asr.FireAt;

        Assert.True(EndingSoonPlanner.ShouldPost(asr, [], false, Man, On, at));
        Assert.False(EndingSoonPlanner.ShouldPost(asr, [Recorded(w, Prayer.Asr)], false, Man, On, at));
        Assert.True(EndingSoonPlanner.ShouldPost(asr, [Recorded(w, Prayer.Zuhr)], false, Man, On, at));
        Assert.False(EndingSoonPlanner.ShouldPost(asr, [], true, Woman, On, at));
        Assert.True(EndingSoonPlanner.ShouldPost(asr, [], true, Man, On, at));
        Assert.False(EndingSoonPlanner.ShouldPost(asr, [], false, null, On, at));
        Assert.False(EndingSoonPlanner.ShouldPost(asr, [], false, Man, new NotificationSettings(EndingSoon: false), at));
        Assert.False(EndingSoonPlanner.ShouldPost(asr, [], false, Man, On, w.EndOfAsrMakrooh.Start.AddMinutes(-4)));
    }
}
