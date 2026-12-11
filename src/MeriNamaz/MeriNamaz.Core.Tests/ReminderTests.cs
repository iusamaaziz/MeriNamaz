using System.Globalization;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Reminders;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Tests;

/// <summary>A store with history, built day by day, for the reminder rules (NTF-4).</summary>
internal sealed class History
{
    public FakePrayerStore Store { get; } = new();
    public FakeNotificationStore Notes { get; } = new();
    public DateOnly Today { get; }

    private readonly bool _fixedAge;

    /// <summary>
    /// A profile that started <paramref name="profileDaysOld"/> days ago, or by default on the oldest
    /// day written (days before it would otherwise count as missed) and at least yesterday.
    /// </summary>
    public History(DateOnly today, int? profileDaysOld = null, Gender gender = Gender.Male)
    {
        Today = today;
        _fixedAge = profileDaysOld is not null;
        Store.SaveProfile(new Profile(gender == Gender.Female ? "فاطمہ" : "احمد", gender, today.AddDays(-(profileDaysOld ?? 1))));
    }

    private void Covers(DateOnly day)
    {
        var profile = Store.GetProfile()!;
        if (!_fixedAge && day < profile.FirstDay)
            Store.SaveProfile(profile with { FirstDay = day });
    }

    /// <summary>Days back from yesterday (1 = yesterday): "ooooo" all on time, "q" qaza, "-" not recorded, "x" excused.</summary>
    public History Days(params string[] newestFirst)
    {
        for (var i = 0; i < newestFirst.Length; i++)
            Day(Today.AddDays(-(i + 1)), newestFirst[i]);
        return this;
    }

    public History Day(DateOnly day, string pattern)
    {
        Covers(day);
        if (pattern == "x")
        {
            Store.SetExcused(day, true);
            return this;
        }
        for (var p = 0; p < 5; p++)
        {
            var status = pattern[p] switch { 'o' => PrayerStatus.OnTime, 'q' => PrayerStatus.Qaza, _ => (PrayerStatus?)null };
            if (status is { } s)
                Store.SaveRecord(new PrayerRecord(day, (Prayer)p, s, DayWindows.For(day)[(Prayer)p].Start.AddMinutes(10)));
        }
        return this;
    }

    public History AllOnTimeFor(int days) => Days(Enumerable.Repeat("ooooo", days).ToArray());

    public History Sent(string key, int daysAgo, NotificationKind kind = NotificationKind.Gentle)
    {
        var day = Today.AddDays(-daysAgo);
        Notes.AppendSent(new SentNotification(kind, key, day, PakistanTime.At(day, new TimeOnly(19, 0))));
        return this;
    }

    public History Record(Prayer prayer)
    {
        Store.SaveRecord(new PrayerRecord(Today, prayer, PrayerStatus.OnTime, DayWindows.For(Today)[prayer].Start.AddMinutes(10)));
        return this;
    }

    public ReminderContext At(string hhmm) => At(PakistanTime.At(Today, TimeOnly.Parse(hhmm, CultureInfo.InvariantCulture)));

    public ReminderContext At(DateTimeOffset now) => ReminderContext.Load(Store, Notes, now);

    /// <summary>Every candidate the rules propose (before the policy).</summary>
    public List<ReminderCandidate> Candidates(string hhmm = "06:00")
    {
        var ctx = At(hhmm);
        return ReminderPlanner.Rules.SelectMany(r => r.Evaluate(ctx)).ToList();
    }
}

public class ReminderRuleTests
{
    private static readonly DateOnly Today = new(2026, 11, 28);
    private static readonly DayWindows W = DayWindows.For(Today);

    // ---- R1 ----

    [Fact]
    public void R1_names_the_prayers_that_will_be_missed_by_the_evening_slot()
    {
        var h = new History(Today).AllOnTimeFor(3).Record(Prayer.Fajr).Record(Prayer.Asr);

        var r1 = Assert.Single(h.Candidates(), c => c.Detail.Rule == ReminderRule.MissedToday);

        Assert.Equal([Prayer.Zuhr, Prayer.Maghrib], r1.Detail.Prayers);
        Assert.Equal(W.Isha.Start.AddMinutes(30), r1.DeliverAt);
        Assert.Equal("r1", r1.Key);
    }

    [Fact]
    public void R1_is_quiet_when_Fajr_to_Maghrib_are_recorded()
    {
        var h = new History(Today).AllOnTimeFor(3).Record(Prayer.Fajr).Record(Prayer.Zuhr).Record(Prayer.Asr).Record(Prayer.Maghrib);

        Assert.DoesNotContain(h.Candidates(), c => c.Detail.Rule == ReminderRule.MissedToday);
    }

    [Fact]
    public void R1_not_on_two_days_in_a_row_nor_on_the_day_of_onboarding()
    {
        Assert.DoesNotContain(new History(Today).AllOnTimeFor(3).Sent("r1", 1).Candidates(), c => c.Key == "r1");
        Assert.Contains(new History(Today).AllOnTimeFor(3).Sent("r1", 2).Candidates(), c => c.Key == "r1");
        Assert.DoesNotContain(new History(Today, profileDaysOld: 0).Candidates(), c => c.Key == "r1");
    }

    // ---- R2 ----

    [Fact]
    public void R2_Fajr_on_3_of_7_comes_the_evening_before_with_tomorrows_time()
    {
        var h = new History(Today).Days("-oooo", "ooooo", "qoooo", "ooooo", "-oooo", "ooooo", "ooooo", "-----");
        h.Notes.SaveNotificationSettings(new NotificationSettings(Bedtime: false)); // with bedtime on it is skipped (M11)

        var r2 = Assert.Single(h.Candidates(), c => c.Detail.Rule == ReminderRule.OftenMissed);

        Assert.Equal("r2:fajr", r2.Key);
        Assert.Equal(W.Isha.Start.AddMinutes(30), r2.DeliverAt);
        Assert.Equal(DayWindows.For(Today.AddDays(1)).Fajr, r2.Detail.Window);
    }

    [Fact]
    public void R2_needs_3_of_the_last_7_not_2()
    {
        var h = new History(Today).Days("-oooo", "ooooo", "ooooo", "ooooo", "-oooo", "ooooo", "ooooo", "-oooo");

        Assert.DoesNotContain(h.Candidates(), c => c.Detail.Rule == ReminderRule.OftenMissed);
    }

    [Fact]
    public void R2_another_prayer_comes_5_minutes_into_its_window_unless_recorded()
    {
        var h = new History(Today).Days("o-ooo", "o-ooo", "oqooo", "ooooo");

        var r2 = Assert.Single(h.Candidates(), c => c.Detail.Rule == ReminderRule.OftenMissed);
        Assert.Equal("r2:zuhr", r2.Key);
        Assert.Equal(W.Zuhr.Start.AddMinutes(5), r2.DeliverAt);
        Assert.Equal(W.Zuhr, r2.Detail.Window);

        Assert.DoesNotContain(h.Record(Prayer.Zuhr).Candidates(), c => c.Detail.Rule == ReminderRule.OftenMissed);
    }

    [Fact]
    public void R2_each_prayer_at_most_once_every_3_days()
    {
        string[] days = ["o-ooo", "o-ooo", "o-ooo"];
        Assert.DoesNotContain(new History(Today).Days(days).Sent("r2:zuhr", 2).Candidates(), c => c.Key == "r2:zuhr");
        Assert.Contains(new History(Today).Days(days).Sent("r2:zuhr", 3).Candidates(), c => c.Key == "r2:zuhr");
        Assert.Contains(new History(Today).Days(days).Sent("r2:asr", 1).Candidates(), c => c.Key == "r2:zuhr");
    }

    [Fact]
    public void R2_skips_excused_days_when_counting()
    {
        // A woman: 3 excused days don't count as missed; only 2 real misses in the last 7 counted days.
        var h = new History(Today, gender: Gender.Female).Days("-oooo", "x", "x", "x", "-oooo", "ooooo", "ooooo", "ooooo", "ooooo", "ooooo", "-oooo");

        Assert.DoesNotContain(h.Candidates(), c => c.Detail.Rule == ReminderRule.OftenMissed);
    }

    // ---- R3 ----

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(7, true)]
    [InlineData(10, true)]
    [InlineData(14, true)]
    [InlineData(15, false)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    [InlineData(45, false)]
    [InlineData(60, true)]
    [InlineData(90, true)]
    public void R3_milestones(int days, bool milestone) => Assert.Equal(milestone, StreakRule.IsMilestone(days));

    [Fact]
    public void R3_seven_days_on_time_at_the_morning_slot()
    {
        var h = new History(Today).AllOnTimeFor(7).Day(Today.AddDays(-8), "oo-oo");

        var r3 = Assert.Single(h.Candidates(), c => c.Detail.Rule == ReminderRule.Streak);

        Assert.Equal(7, r3.Detail.StreakDays);
        Assert.Equal(PakistanTime.At(Today, new TimeOnly(8, 0)), r3.DeliverAt);
    }

    [Fact]
    public void R3_not_at_6_and_a_qaza_breaks_the_streak()
    {
        Assert.DoesNotContain(new History(Today).AllOnTimeFor(6).Day(Today.AddDays(-7), "oqooo").Candidates(), c => c.Detail.Rule == ReminderRule.Streak);
    }

    [Fact]
    public void R3_once_per_milestone()
    {
        var h = new History(Today).AllOnTimeFor(7).Day(Today.AddDays(-8), "-----");
        var key = Assert.Single(h.Candidates(), c => c.Detail.Rule == ReminderRule.Streak).Key;

        h.Notes.AppendSent(new SentNotification(NotificationKind.Gentle, key, Today.AddDays(-1), PakistanTime.At(Today, new TimeOnly(8, 0))));

        Assert.DoesNotContain(h.Candidates(), c => c.Detail.Rule == ReminderRule.Streak);
    }

    [Fact]
    public void R3_excused_days_do_not_break_a_womans_streak()
    {
        var h = new History(Today, gender: Gender.Female).Days("ooooo", "ooooo", "ooooo", "x", "x", "ooooo", "ooooo", "ooooo", "ooooo", "-----");

        Assert.Equal(7, Assert.Single(h.Candidates(), c => c.Detail.Rule == ReminderRule.Streak).Detail.StreakDays);
    }

    [Fact]
    public void R3_a_mans_profile_ignores_excused_dates()
    {
        // For a man the "excused" date has no records, so it is a missed day and breaks the streak at 3.
        var h = new History(Today).Days("ooooo", "ooooo", "ooooo", "x", "ooooo", "ooooo", "ooooo", "ooooo");

        Assert.Equal(3, Assert.Single(h.Candidates(), c => c.Detail.Rule == ReminderRule.Streak).Detail.StreakDays);
    }

    // ---- R4 ----

    [Fact]
    public void R4_after_two_days_with_nothing_recorded()
    {
        var h = new History(Today, profileDaysOld: 5).Days("-----", "-----", "ooooo");

        var r4 = Assert.Single(h.Candidates(), c => c.Detail.Rule == ReminderRule.Idle);

        Assert.Equal(PakistanTime.At(Today, new TimeOnly(8, 0)), r4.DeliverAt);
    }

    [Fact]
    public void R4_not_for_a_new_profile_nor_after_a_record_today()
    {
        Assert.DoesNotContain(new History(Today, profileDaysOld: 2).Days("-----", "-----").Candidates(), c => c.Key == "r4");
        Assert.DoesNotContain(new History(Today, profileDaysOld: 5).Days("-----", "-----").Record(Prayer.Fajr).Candidates(), c => c.Key == "r4");
        Assert.DoesNotContain(new History(Today, profileDaysOld: 5).Days("-----", "o----").Candidates(), c => c.Key == "r4");
    }

    [Fact]
    public void R4_at_most_once_every_7_days_and_silent_after_2_unanswered()
    {
        string[] idle = ["-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "-----", "ooooo"];

        Assert.DoesNotContain(new History(Today, 30).Days(idle).Sent("r4", 6).Candidates(), c => c.Key == "r4");
        Assert.Contains(new History(Today, 30).Days(idle).Sent("r4", 7).Candidates(), c => c.Key == "r4");
        Assert.DoesNotContain(new History(Today, 30).Days(idle).Sent("r4", 14).Sent("r4", 7).Candidates(), c => c.Key == "r4");

        // Recording again (3 days ago, after both) answers them: R4 may come back once two days pass empty again.
        var answered = new History(Today, 30).Days(idle).Sent("r4", 14).Sent("r4", 7).Day(Today.AddDays(-3), "o----");
        Assert.Contains(answered.Candidates(), c => c.Key == "r4");
    }
}

public class ReminderPlannerTests
{
    private static readonly DateOnly Today = new(2026, 11, 28);
    private static readonly DayWindows W = DayWindows.For(Today);

    [Fact]
    public void Nothing_with_the_switch_off_or_before_onboarding()
    {
        var h = new History(Today).Days("-----", "-----", "-----");
        Assert.NotNull(ReminderPlanner.Next(h.At("06:00")));

        h.Notes.SaveNotificationSettings(new NotificationSettings(GentleReminders: false));
        Assert.Null(ReminderPlanner.Next(h.At("06:00")));

        var none = new FakePrayerStore();
        Assert.Null(ReminderPlanner.Next(ReminderContext.Load(none, new FakeNotificationStore(), PakistanTime.At(Today, new TimeOnly(6, 0)))));
    }

    [Fact]
    public void Nothing_on_a_womans_excused_day_but_a_man_is_unaffected()
    {
        var woman = new History(Today, gender: Gender.Female).Days("-----", "-----", "-----");
        woman.Store.SetExcused(Today, true);
        Assert.Null(ReminderPlanner.Next(woman.At("06:00")));

        var man = new History(Today).Days("-----", "-----", "-----");
        man.Store.SetExcused(Today, true);
        Assert.NotNull(ReminderPlanner.Next(man.At("06:00")));
    }

    [Fact]
    public void At_most_one_per_prayer_day()
    {
        var h = new History(Today).Days("-----", "-----", "-----");
        Assert.NotNull(ReminderPlanner.Next(h.At("06:00")));

        h.Sent("r2:zuhr", 0);

        Assert.Null(ReminderPlanner.Next(h.At("06:00")));
    }

    [Fact]
    public void R1_beats_R2_Fajr_at_the_same_evening_slot()
    {
        var h = new History(Today).Days("-oooo", "-oooo", "-oooo").Record(Prayer.Fajr).Record(Prayer.Asr).Record(Prayer.Maghrib);
        h.Notes.SaveNotificationSettings(new NotificationSettings(Bedtime: false));

        var next = ReminderPlanner.Next(h.At("17:30"));

        Assert.Equal("r1", next?.Key);
        Assert.Equal(W.Isha.Start.AddMinutes(30), next?.FireAt);
        Assert.Equal([Prayer.Zuhr], next?.Reminder?.Prayers);
    }

    [Fact]
    public void The_earliest_reminder_of_the_day_wins()
    {
        // Idle at 08:00 beats R1 in the evening: only one a day, and the first one due takes it.
        var h = new History(Today, profileDaysOld: 5).Days("-----", "-----");

        Assert.Equal("r4", ReminderPlanner.Next(h.At("06:00"))?.Key);
    }

    [Fact]
    public void A_slot_missed_while_the_phone_was_off_goes_out_late_until_its_limit()
    {
        var h = new History(Today).AllOnTimeFor(7).Day(Today.AddDays(-8), "-----");

        var late = ReminderPlanner.Next(h.At("13:05"));
        Assert.StartsWith("r3:7:", late?.Key);
        Assert.Equal(PakistanTime.At(Today, new TimeOnly(13, 5)), late?.FireAt);
    }

    [Fact]
    public void Nothing_in_quiet_hours_or_after_Islamic_midnight()
    {
        var h = new History(Today).AllOnTimeFor(4).Record(Prayer.Fajr);

        Assert.Equal("r1", ReminderPlanner.Next(h.At("21:30"))?.Key);
        Assert.Null(ReminderPlanner.Next(h.At("22:00")));
        Assert.Null(ReminderPlanner.Next(h.At("22:30")));
        Assert.Null(ReminderPlanner.Next(h.At(W.Day.IslamicMidnight.AddMinutes(5))));
        Assert.Null(ReminderPlanner.Next(h.At(W.Day.NextFajr.AddMinutes(-30))));
    }

    [Fact]
    public void A_reminder_keeps_30_minutes_from_an_ending_soon_notification()
    {
        // Asr's R2 slot (Asr start + 5) is 25 minutes after Zuhr's "ending soon" (Zuhr end − 20) when Zuhr is unrecorded.
        var h = new History(Today).Days("oo-oo", "oo-oo", "oo-oo").Record(Prayer.Fajr);
        var zuhrEnding = W.Zuhr.End.AddMinutes(-20);

        var next = ReminderPlanner.Next(h.At("12:00"));
        Assert.Equal("r2:asr", next?.Key);
        Assert.Equal(zuhrEnding.AddMinutes(30), next?.FireAt);

        h.Record(Prayer.Zuhr);
        Assert.Equal(W.Asr.Start.AddMinutes(5), ReminderPlanner.Next(h.At("12:00"))?.FireAt);
    }

    [Fact]
    public void ShouldPost_asks_again_at_fire_time()
    {
        var h = new History(Today).AllOnTimeFor(4).Record(Prayer.Fajr);
        var planned = ReminderPlanner.Next(h.At("12:00"))!;
        Assert.Equal("r1", planned.Key);

        Assert.True(ReminderPlanner.ShouldPost(planned, h.At(planned.FireAt)));

        h.Record(Prayer.Zuhr).Record(Prayer.Asr).Record(Prayer.Maghrib);
        Assert.False(ReminderPlanner.ShouldPost(planned, h.At(planned.FireAt)));
    }

    /// <summary>
    /// Fourteen days stepped by the minute with a person who misses some prayers and goes idle for two
    /// days: notifications are "posted" as they fall due, as the scheduler would. Never two gentle
    /// reminders in one prayer day, never in quiet hours or after Islamic midnight, never within 30
    /// minutes of an "ending soon", and every rule gets a turn.
    /// </summary>
    [Fact]
    public void Fourteen_days_by_the_minute_keep_every_cap()
    {
        var first = new DateOnly(2026, 11, 20);
        var store = new FakePrayerStore();
        var notes = new FakeNotificationStore();
        store.SaveProfile(new Profile("احمد", Gender.Male, first.AddDays(-10)));
        for (var d = first.AddDays(-10); d < first; d = d.AddDays(1))
            foreach (var p in Enum.GetValues<Prayer>())
                store.SaveRecord(new PrayerRecord(d, p, PrayerStatus.OnTime, DayWindows.For(d)[p].Start.AddMinutes(10)));

        // The person's habit: on time 10 minutes into each window, except Fajr every third day, Asr on
        // day 2 and 3, nothing at all on days 6 and 7, and not Fajr on day 8 either (so R4 is due that morning).
        bool Prays(int dayIndex, Prayer p) =>
            dayIndex is not (6 or 7) && !(p == Prayer.Fajr && dayIndex % 3 == 0) && !(p == Prayer.Asr && dayIndex is 2 or 3)
            && !(p == Prayer.Fajr && dayIndex == 8);

        var start = DayWindows.For(first).Day.Start;
        var end = DayWindows.For(first.AddDays(14)).Day.Start;
        for (var now = start; now < end; now = now.AddMinutes(1))
        {
            var windows = DayWindows.At(now);
            var dayIndex = windows.Day.Date.DayNumber - first.DayNumber;
            foreach (var p in Enum.GetValues<Prayer>())
                if (now == windows[p].Start.AddMinutes(10) && Prays(dayIndex, p))
                    store.SaveRecord(new PrayerRecord(windows.Day.Date, p, PrayerStatus.OnTime, now));

            var log = notes.GetSent(windows.Day.Date.AddDays(-59), windows.Day.Date);
            var records = store.GetRecords(windows.Day.Date);
            foreach (var due in EndingSoonPlanner.Plan(windows, records, false, store.GetProfile(), notes.GetNotificationSettings(), now, log))
                if (due.FireAt <= now && EndingSoonPlanner.ShouldPost(due, records, false, store.GetProfile(), notes.GetNotificationSettings(), now))
                    notes.AppendSent(new SentNotification(NotificationKind.EndingSoon, due.Key, due.PrayerDay, now));

            var ctx = ReminderContext.Load(store, notes, now);
            if (ReminderPlanner.Next(ctx) is { } next && next.FireAt <= now && ReminderPlanner.ShouldPost(next, ctx))
                notes.AppendSent(new SentNotification(NotificationKind.Gentle, next.Key, next.PrayerDay, now));
        }

        var all = notes.GetSent(DateOnly.MinValue, DateOnly.MaxValue);
        var gentle = all.Where(s => s.Kind == NotificationKind.Gentle).ToList();
        var ending = all.Where(s => s.Kind == NotificationKind.EndingSoon).ToList();

        Assert.All(gentle.GroupBy(s => s.PrayerDay), g => Assert.Single(g));
        Assert.All(gentle, s =>
        {
            Assert.False(NotificationSettings.IsQuietHour(TimeOnly.FromDateTime(PakistanTime.ToLocal(s.SentAt).DateTime)), $"{s.Key} at {s.SentAt}");
            Assert.True(s.SentAt < DayWindows.For(s.PrayerDay).Day.IslamicMidnight);
            Assert.All(ending.Where(e => e.PrayerDay == s.PrayerDay), e => Assert.True((s.SentAt - e.SentAt).Duration() >= TimeSpan.FromMinutes(30), $"{s.Key} near {e.Key}"));
        });
        var keys = string.Join(", ", gentle.Select(s => $"{s.PrayerDay:MM-dd} {s.Key} {PakistanTime.ToLocal(s.SentAt):HH:mm}"));
        Assert.True(gentle.Any(s => s.Key == "r1"), keys);
        Assert.True(gentle.Any(s => s.Key.StartsWith("r2:", StringComparison.Ordinal)), keys);
        Assert.True(gentle.Any(s => s.Key.StartsWith("r3:", StringComparison.Ordinal)), keys);
        Assert.True(gentle.Any(s => s.Key == "r4"), keys);
        Assert.Contains(ending, e => e.Key == "ending:fajr");
    }
}
