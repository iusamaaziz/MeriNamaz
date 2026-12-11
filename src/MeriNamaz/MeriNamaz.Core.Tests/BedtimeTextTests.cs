using System.Globalization;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Reminders;

namespace MeriNamaz.Core.Tests;

/// <summary>SLP-4: the bedtime text (copy §3) and the plan that books it beside M10's notifications.</summary>
public class BedtimeTextTests
{
    private static string I(string s) => UrduFormat.Isolate(s);

    private static readonly DayWindows Dec = DayWindows.For(new DateOnly(2026, 12, 1));
    private static readonly DayWindows Jun = DayWindows.For(new DateOnly(2026, 6, 21));

    private static string Fajr(DayWindows w) => $"فجر کا وقت {I(UrduFormat.Time(w.Day.NextFajr))} سے ہے۔";

    [Theory]
    [InlineData(360, "6 گھنٹے")]
    [InlineData(389, "6 گھنٹے")]
    [InlineData(390, "ساڑھے 6 گھنٹے")]
    [InlineData(420, "7 گھنٹے")]
    [InlineData(450, "ساڑھے 7 گھنٹے")]
    [InlineData(540, "9 گھنٹے")]
    [InlineData(100, "1 گھنٹہ")]
    [InlineData(10, "1 گھنٹہ")]
    public void Sleep_is_said_in_whole_and_half_hours(int minutes, string text)
    {
        Assert.Equal(text, UrduFormat.SleepHours(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void A_Isha_recorded()
    {
        var text = NotificationText.Bedtime(BedtimePlanner.Night(Dec, NotificationSettings.Default), Dec, ishaRecorded: true, null);

        Assert.Equal("سونے کا وقت", text.Title);
        Assert.Equal($"ابھی سو جائیں تو فجر سے پہلے 7 گھنٹے کی نیند ہو جائے گی۔ {Fajr(Dec)}", text.Body);
        Assert.Null(text.Reference); // Q6 ships off until checked
    }

    [Fact]
    public void B_Isha_not_recorded()
    {
        var text = NotificationText.Bedtime(BedtimePlanner.Night(Dec, NotificationSettings.Default), Dec, ishaRecorded: false, null);

        Assert.Equal($"عشاء ابھی درج نہیں ہوئی۔ عشاء پڑھ کر سو جائیں تو فجر سے پہلے 7 گھنٹے کی نیند ہو جائے گی۔ {Fajr(Dec)}", text.Body);
    }

    [Fact]
    public void C_short_night_with_and_without_Isha()
    {
        var night = BedtimePlanner.Night(Jun, NotificationSettings.Default);

        Assert.Equal($"آج رات فجر سے پہلے نیند کے لیے تقریباً 6 گھنٹے ہیں، اس لیے جلدی سو جائیں۔ {Fajr(Jun)}",
            NotificationText.Bedtime(night, Jun, true, null).Body);
        Assert.Equal($"عشاء ابھی درج نہیں ہوئی۔ آج رات فجر سے پہلے نیند کے لیے تقریباً 6 گھنٹے ہیں، اس لیے عشاء پڑھ کر جلدی سو جائیں۔ {Fajr(Jun)}",
            NotificationText.Bedtime(night, Jun, false, null).Body);
    }

    [Fact]
    public void Half_hour_targets_read_as_saarhe()
    {
        var night = BedtimePlanner.Night(Dec, new NotificationSettings(SleepTargetMinutes: 450));

        Assert.Contains("ساڑھے 7 گھنٹے کی نیند", NotificationText.Bedtime(night, Dec, true, null).Body);
    }

    [Fact]
    public void A_folded_reminder_adds_one_line()
    {
        var night = BedtimePlanner.Night(Jun, NotificationSettings.Default);

        Assert.EndsWith("\nآج کی ظہر درج نہیں ہوئی، فجر سے پہلے قضا پڑھ کر درج کی جا سکتی ہے۔",
            NotificationText.Bedtime(night, Jun, true, new ReminderDetail(ReminderRule.MissedToday, [Prayer.Zuhr])).Body);
        Assert.EndsWith("\nآج کی 2 نمازیں درج نہیں ہوئیں، فجر سے پہلے قضا پڑھ کر درج کی جا سکتی ہیں۔",
            NotificationText.Bedtime(night, Jun, true, new ReminderDetail(ReminderRule.MissedToday, [Prayer.Zuhr, Prayer.Asr])).Body);
        Assert.DoesNotContain("\n",
            NotificationText.Bedtime(night, Jun, false, new ReminderDetail(ReminderRule.OftenMissed, [Prayer.Isha], Jun.Isha)).Body);
    }

    [Fact]
    public void Q6_shows_once_checked_and_uses_Urdu_letters()
    {
        Assert.Equal($"رسول اللہ ﷺ عشاء سے پہلے سونے اور عشاء کے بعد باتیں کرنے کو ناپسند فرماتے تھے۔ (صحیح بخاری {I("568")})",
            ReferenceLines.For(ReferenceLines.Q6 with { Checked = true }));

        char[] arabicOnly = ['ه', 'ي', 'ى', 'ك'];
        var night = BedtimePlanner.Night(Jun, NotificationSettings.Default);
        foreach (var recorded in new[] { true, false })
        {
            var t = NotificationText.Bedtime(night, Jun, recorded, new ReminderDetail(ReminderRule.MissedToday, [Prayer.Zuhr]));
            Assert.Equal(-1, (t.Title + t.Body).IndexOfAny(arabicOnly));
        }
    }

    [Fact]
    public void The_generic_text_builder_refuses_bedtime()
    {
        var planned = BedtimePlanner.Plan(Dec, false, new Profile("احمد", Gender.Male, new DateOnly(2026, 1, 1)), NotificationSettings.Default, Dec.Fajr.Start)!;

        Assert.Throws<ArgumentException>(() => NotificationText.For(planned, Dec, new Profile("احمد", Gender.Male, default), Dec.Fajr.Start));
    }

    // ---- NotificationPlan ----

    private static DateTimeOffset At(DateOnly day, string hhmm) => PakistanTime.At(day, TimeOnly.Parse(hhmm, CultureInfo.InvariantCulture));

    [Fact]
    public void In_December_R1_goes_alone_at_Isha_30_and_bedtime_comes_later()
    {
        var today = new DateOnly(2026, 12, 1);
        var h = new History(today).AllOnTimeFor(4).Record(Prayer.Fajr).Record(Prayer.Asr).Record(Prayer.Maghrib);

        var plan = NotificationPlan.Load(h.Store, h.Notes, At(today, "12:00"));

        Assert.Equal("r1", plan.Gentle?.Key);
        Assert.Equal(Dec.Isha.Start.AddMinutes(30), plan.Gentle!.FireAt);
        Assert.Null(plan.Bedtime!.Bedtime!.Folded);
        Assert.Equal(Dec.Day.NextFajr - TimeSpan.FromHours(7), plan.Bedtime.FireAt);
    }

    [Theory]
    [InlineData("12:00")]
    [InlineData("20:55")]
    [InlineData("21:20")]
    public void On_a_short_night_R1_rides_in_bedtime_from_noon_to_the_minute_it_fires(string hhmm)
    {
        var today = new DateOnly(2026, 6, 21);
        var h = new History(today).AllOnTimeFor(4).Record(Prayer.Fajr).Record(Prayer.Asr).Record(Prayer.Maghrib);

        var plan = NotificationPlan.Load(h.Store, h.Notes, At(today, hhmm));

        Assert.Null(plan.Gentle);
        Assert.Equal("r1", plan.Bedtime?.Bedtime?.Folded?.Key);
        Assert.Equal(new[] { BedtimePlanner.Key }, plan.All.Where(p => p.Kind != NotificationKind.EndingSoon).Select(p => p.Key));
    }

    [Fact]
    public void Once_bedtime_and_its_folded_reminder_are_logged_nothing_more_comes_that_night()
    {
        var today = new DateOnly(2026, 6, 21);
        var h = new History(today).AllOnTimeFor(4).Record(Prayer.Fajr).Record(Prayer.Asr).Record(Prayer.Maghrib);
        h.Record(Prayer.Isha);
        var at = At(today, "21:20");
        h.Notes.AppendSent(new SentNotification(NotificationKind.Bedtime, BedtimePlanner.Key, today, at));
        h.Notes.AppendSent(new SentNotification(NotificationKind.Gentle, "r1", today, at));

        for (var now = at; now < Jun.Day.NextFajr; now = now.AddMinutes(15))
            Assert.Empty(NotificationPlan.Load(h.Store, h.Notes, now).All);
    }
}

public class NotificationPlanFoldTests
{
    private static DateTimeOffset At(DateOnly day, string hhmm) => PakistanTime.At(day, TimeOnly.Parse(hhmm, CultureInfo.InvariantCulture));

    [Fact]
    public void A_reminder_due_now_inside_the_fold_window_rides_in_bedtime_instead_of_going_alone()
    {
        // 21 Jun: R2 for Isha comes at Isha + 5 (20:55), 25 minutes before the 21:20 bedtime.
        var today = new DateOnly(2026, 6, 21);
        var h = new History(today).Days("oooo-", "ooooo", "oooo-", "ooooo", "oooo-", "ooooo", "ooooo")
            .Record(Prayer.Fajr).Record(Prayer.Zuhr).Record(Prayer.Asr).Record(Prayer.Maghrib);

        foreach (var hhmm in new[] { "18:00", "20:55", "21:10" })
        {
            var plan = NotificationPlan.Load(h.Store, h.Notes, At(today, hhmm));
            Assert.Null(plan.Gentle);
            Assert.Equal("r2:isha", plan.Bedtime?.Bedtime?.Folded?.Key);
        }
    }
}

public class LateBedtimeFoldTests
{
    [Fact]
    public void When_the_alarm_fires_a_moment_late_a_reminder_due_at_the_same_moment_still_folds()
    {
        var today = new DateOnly(2026, 6, 21);
        var h = new History(today).AllOnTimeFor(4).Record(Prayer.Fajr).Record(Prayer.Asr).Record(Prayer.Maghrib);
        var night = BedtimePlanner.Night(DayWindows.For(today), NotificationSettings.Default);

        var plan = NotificationPlan.Load(h.Store, h.Notes, night.At.AddMilliseconds(300));

        Assert.Null(plan.Gentle);
        Assert.Equal("r1", plan.Bedtime?.Bedtime?.Folded?.Key);
    }
}
