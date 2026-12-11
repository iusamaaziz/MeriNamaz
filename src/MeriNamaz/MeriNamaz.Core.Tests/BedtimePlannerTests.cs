using System.Globalization;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Reminders;

namespace MeriNamaz.Core.Tests;

/// <summary>SLP-2: the bedtime notification's time and rules (decisions 17–19).</summary>
public class BedtimePlannerTests
{
    private static readonly Profile Man = new("احمد", Gender.Male, new DateOnly(2026, 1, 1));
    private static readonly Profile Woman = new("فاطمہ", Gender.Female, new DateOnly(2026, 1, 1));
    private static readonly NotificationSettings On = NotificationSettings.Default;

    private static DayWindows For(string iso) => DayWindows.For(DateOnly.Parse(iso, CultureInfo.InvariantCulture));

    private static string Hhmm(DateTimeOffset instant) => PakistanTime.ToLocal(instant).ToString("HH:mm", CultureInfo.InvariantCulture);

    private static PlannedNotification? PlanAtFajr(DayWindows w, NotificationSettings? settings = null, Profile? profile = null, bool excused = false) =>
        BedtimePlanner.Plan(w, excused, profile ?? Man, settings ?? On, w.Fajr.Start);

    public static TheoryData<int, int> Choices()
    {
        var data = new TheoryData<int, int>();
        foreach (var target in NotificationSettings.SleepTargetChoices)
            foreach (var offset in NotificationSettings.WakeOffsetChoices)
                data.Add(target, offset);
        return data;
    }

    [Theory]
    [MemberData(nameof(Choices))]
    public void Across_a_year_bedtime_is_after_Isha_30_and_before_the_next_Fajr(int target, int offset)
    {
        var settings = new NotificationSettings(SleepTargetMinutes: target, WakeOffsetMinutes: offset);
        for (var day = new DateOnly(2026, 1, 1); day.Year == 2026; day = day.AddDays(target == 420 && offset == 15 ? 1 : 5))
        {
            var w = DayWindows.For(day);
            var night = BedtimePlanner.Night(w, settings);

            Assert.True(night.At >= w.Isha.Start.AddMinutes(30), $"{day}: {Hhmm(night.At)} is before Isha + 30");
            Assert.True(night.At < w.Day.NextFajr, $"{day}: {Hhmm(night.At)} is not before the next Fajr");
            Assert.Equal(w.Day.NextFajr.AddMinutes(offset), night.WakeAt);
            if (night.IsShortNight)
            {
                Assert.Equal(w.Isha.Start.AddMinutes(30), night.At);
                Assert.True(night.SleepPossible < settings.SleepTarget);
                Assert.Equal(night.WakeAt - night.At - TimeSpan.FromMinutes(15), night.SleepPossible);
            }
            else
            {
                Assert.Equal(night.WakeAt - settings.SleepTarget - TimeSpan.FromMinutes(15), night.At);
                Assert.Equal(settings.SleepTarget, night.SleepPossible);
            }
        }
    }

    [Fact]
    public void On_21_June_it_is_a_short_night_at_Isha_30_with_about_6_hours()
    {
        var w = For("2026-06-21");

        var planned = PlanAtFajr(w)!;
        var night = planned.Bedtime!;

        Assert.Equal("20:50", Hhmm(w.Isha.Start));
        Assert.True(night.IsShortNight);
        Assert.Equal("21:20", Hhmm(planned.FireAt));
        Assert.InRange(night.SleepPossible, TimeSpan.FromHours(6), TimeSpan.FromHours(6.5));
        Assert.Equal(TimeSpan.FromHours(6), BedtimePlanner.RoundDownToHalfHour(night.SleepPossible));
    }

    [Theory]
    [InlineData("2026-12-01")]
    [InlineData("2026-12-11")]
    [InlineData("2026-12-21")]
    public void In_December_it_fires_at_the_computed_time_with_the_full_target(string date)
    {
        var w = For(date);

        var planned = PlanAtFajr(w)!;

        Assert.False(planned.Bedtime!.IsShortNight);
        Assert.Equal(w.Day.NextFajr - TimeSpan.FromHours(7), planned.FireAt); // + 15 wake − 7 h − 15 asleep
        Assert.Equal(TimeSpan.FromHours(7), planned.Bedtime.SleepPossible);
        Assert.InRange(Hhmm(planned.FireAt), "22:15", "22:35");
        Assert.Equal(NotificationKind.Bedtime, planned.Kind);
        Assert.Equal(BedtimePlanner.Key, planned.Key);
        Assert.Equal(w.Day.Date, planned.PrayerDay);
        Assert.Equal(w.Day.NextFajr, planned.ExpiresAt);
    }

    [Theory]
    [MemberData(nameof(Choices))]
    public void Each_sleep_target_and_wake_offset_moves_a_December_bedtime(int target, int offset)
    {
        var w = For("2026-12-11");
        var settings = new NotificationSettings(SleepTargetMinutes: target, WakeOffsetMinutes: offset);

        var night = BedtimePlanner.Night(w, settings);

        Assert.False(night.IsShortNight);
        Assert.Equal(w.Day.NextFajr + TimeSpan.FromMinutes(offset - target - 15), night.At);
    }

    [Fact]
    public void Nothing_with_the_switch_off_before_onboarding_or_on_a_womans_excused_day()
    {
        var w = For("2026-12-11");

        Assert.Null(PlanAtFajr(w, On with { Bedtime = false }));
        Assert.Null(BedtimePlanner.Plan(w, false, null, On, w.Fajr.Start));
        Assert.Null(PlanAtFajr(w, profile: Woman, excused: true));
        Assert.NotNull(PlanAtFajr(w, profile: Man, excused: true));
        Assert.NotNull(PlanAtFajr(w, profile: Woman));
    }

    [Fact]
    public void Once_a_night_and_late_only_for_30_minutes()
    {
        var w = For("2026-12-11");
        var at = BedtimePlanner.Night(w, On).At;
        SentNotification[] sent = [new(NotificationKind.Bedtime, BedtimePlanner.Key, w.Day.Date, at)];

        Assert.Null(BedtimePlanner.Plan(w, false, Man, On, at.AddMinutes(1), sent));
        Assert.Equal(at.AddMinutes(10), BedtimePlanner.Plan(w, false, Man, On, at.AddMinutes(10))!.FireAt);
        Assert.Equal(at.AddMinutes(30), BedtimePlanner.Plan(w, false, Man, On, at.AddMinutes(30))!.FireAt);
        Assert.Null(BedtimePlanner.Plan(w, false, Man, On, at.AddMinutes(31)));
    }

    [Fact]
    public void Should_post_rechecks_at_fire_time()
    {
        var w = For("2026-12-11");
        var planned = PlanAtFajr(w)!;
        var at = planned.FireAt;

        Assert.True(BedtimePlanner.ShouldPost(planned, false, Man, On, at));
        Assert.False(BedtimePlanner.ShouldPost(planned, false, Man, On with { Bedtime = false }, at));
        Assert.False(BedtimePlanner.ShouldPost(planned, true, Woman, On, at));
        Assert.False(BedtimePlanner.ShouldPost(planned, false, Man, On, at.AddMinutes(31)));
        Assert.False(BedtimePlanner.ShouldPost(planned, false, Man, On, at,
            [new SentNotification(NotificationKind.Bedtime, BedtimePlanner.Key, w.Day.Date, at)]));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(29, 0)]
    [InlineData(30, 30)]
    [InlineData(367, 360)]
    [InlineData(390, 390)]
    [InlineData(419, 390)]
    public void Sleep_is_said_in_half_hours_rounded_down(int minutes, int said)
    {
        Assert.Equal(TimeSpan.FromMinutes(said), BedtimePlanner.RoundDownToHalfHour(TimeSpan.FromMinutes(minutes)));
    }

    // ---- Decision 19: bedtime and the gentle reminders ----

    private static PlannedNotification Gentle(DayWindows w, DateTimeOffset at) =>
        new(NotificationKind.Gentle, "r1", w.Day.Date, at, w.Day.NextFajr) { Reminder = new ReminderDetail(ReminderRule.MissedToday, [Prayer.Zuhr]) };

    [Theory]
    [InlineData(0, true)]
    [InlineData(20, true)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    [InlineData(40, false)]
    [InlineData(-5, false)]
    public void A_reminder_due_within_30_minutes_before_bedtime_is_folded_in(int minutesBefore, bool folded)
    {
        var w = For("2026-12-11");
        var bedtime = PlanAtFajr(w)!;
        var gentle = Gentle(w, bedtime.FireAt.AddMinutes(-minutesBefore));

        var (b, g) = BedtimePlanner.Fold(bedtime, gentle);

        Assert.Equal(folded ? gentle : null, b!.Bedtime!.Folded);
        Assert.Equal(folded ? null : gentle, g);
    }

    [Fact]
    public void Without_a_bedtime_the_reminder_goes_alone()
    {
        var w = For("2026-12-11");
        var gentle = Gentle(w, w.Isha.Start.AddMinutes(30));

        Assert.Equal((null, gentle), BedtimePlanner.Fold(null, gentle));
    }

    [Fact]
    public void On_a_short_night_R1_at_Isha_30_folds_into_bedtime()
    {
        var today = new DateOnly(2026, 6, 21);
        var h = new History(today).AllOnTimeFor(4).Record(Prayer.Fajr).Record(Prayer.Asr).Record(Prayer.Maghrib);
        var ctx = h.At("12:00");

        var (bedtime, gentle) = BedtimePlanner.Fold(
            BedtimePlanner.Plan(ctx.Today, false, ctx.Profile, ctx.Settings, ctx.Now, ctx.Sent),
            ReminderPlanner.Next(ctx));

        Assert.Null(gentle);
        Assert.Equal("r1", bedtime!.Bedtime!.Folded!.Key);
        Assert.Equal([Prayer.Zuhr], bedtime.Bedtime.Folded.Reminder!.Prayers);
    }

    [Fact]
    public void A_folded_reminder_is_rechecked_at_bedtime()
    {
        var today = new DateOnly(2026, 6, 21);
        var h = new History(today).AllOnTimeFor(4).Record(Prayer.Fajr).Record(Prayer.Asr);
        var bedtime = BedtimePlanner.Night(DayWindows.For(today), On).At;

        Assert.Equal([Prayer.Zuhr, Prayer.Maghrib], ReminderPlanner.StillDue("r1", h.At(bedtime))!.Detail.Prayers);

        h.Record(Prayer.Zuhr).Record(Prayer.Maghrib);
        Assert.Null(ReminderPlanner.StillDue("r1", h.At(bedtime)));
    }

    [Fact]
    public void R2s_Fajr_nudge_is_skipped_on_bedtime_nights_and_back_when_bedtime_is_off()
    {
        var today = new DateOnly(2026, 11, 28);
        var h = new History(today).Days("-oooo", "ooooo", "qoooo", "ooooo", "-oooo", "ooooo", "ooooo");

        Assert.DoesNotContain(h.Candidates(), c => c.Key == "r2:fajr");

        h.Notes.SaveNotificationSettings(new NotificationSettings(Bedtime: false));
        Assert.Contains(h.Candidates(), c => c.Key == "r2:fajr");
    }

    [Fact]
    public void Bedtime_does_not_count_toward_the_one_a_day_cap()
    {
        var today = new DateOnly(2026, 12, 11);
        var h = new History(today).AllOnTimeFor(4).Record(Prayer.Fajr).Record(Prayer.Asr).Record(Prayer.Maghrib)
            .Sent(BedtimePlanner.Key, 0, NotificationKind.Bedtime);

        Assert.Equal("r1", ReminderPlanner.Next(h.At("12:00"))?.Key);
    }
}
