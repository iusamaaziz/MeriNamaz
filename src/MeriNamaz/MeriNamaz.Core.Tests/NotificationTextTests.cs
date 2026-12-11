using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Reminders;

namespace MeriNamaz.Core.Tests;

/// <summary>NTF-5: the exact Urdu text of every notification (docs/notifications-copy.md).</summary>
public class NotificationTextTests
{
    private static readonly DayWindows W = DayWindows.For(new DateOnly(2026, 11, 28));
    private static readonly Profile Ahmad = new("احمد", Gender.Male, new DateOnly(2026, 11, 1));

    /// <summary>A time as the text shows it: wrapped in an LTR isolate.</summary>
    private static string I(string time) => UrduFormat.Isolate(time);

    private static NotificationContent EndingSoonAt(Prayer prayer, TimeSpan before)
    {
        var plan = EndingSoonPlanner.Plan(W, [], false, Ahmad, NotificationSettings.Default, W.Fajr.Start);
        var planned = plan.Single(p => p.Prayer == prayer);
        return NotificationText.For(planned, W, Ahmad, planned.CountdownTo!.Value - before);
    }

    private static NotificationContent Gentle(ReminderDetail detail) =>
        NotificationText.For(new PlannedNotification(NotificationKind.Gentle, "r", W.Day.Date, W.Fajr.Start, W.Day.End) { Reminder = detail }, W, Ahmad, W.Fajr.Start);

    [Theory]
    [InlineData(Prayer.Fajr, "فجر", "6:43")]
    [InlineData(Prayer.Zuhr, "ظہر", "2:45")]
    [InlineData(Prayer.Maghrib, "مغرب", "6:29")]
    [InlineData(Prayer.Isha, "عشاء", "11:12")]
    public void Ending_soon(Prayer prayer, string name, string end)
    {
        var text = EndingSoonAt(prayer, TimeSpan.FromMinutes(20));

        Assert.Equal($"{name} کا وقت 20 منٹ میں ختم ہو رہا ہے", text.Title);
        Assert.Equal($"{name} ابھی درج نہیں ہوئی۔ وقت {I(end)} تک ہے۔", text.Body);
        Assert.Null(text.Reference);
    }

    [Fact]
    public void Ending_soon_for_Asr_names_the_makrooh_start_and_sunset()
    {
        var text = EndingSoonAt(Prayer.Asr, TimeSpan.FromMinutes(20));

        Assert.Equal("عصر کا مکروہ وقت 20 منٹ میں شروع ہو رہا ہے", text.Title);
        Assert.Equal($"عصر ابھی درج نہیں ہوئی۔ مکروہ وقت {I("4:49")} سے، اور عصر کا وقت {I("5:04")} تک ہے۔", text.Body);
    }

    [Fact]
    public void A_late_ending_soon_counts_what_is_left()
    {
        Assert.Equal("مغرب کا وقت 8 منٹ میں ختم ہو رہا ہے", EndingSoonAt(Prayer.Maghrib, TimeSpan.FromMinutes(7.5)).Title);
    }

    [Fact]
    public void R1_with_one_prayer_and_with_several()
    {
        var one = Gentle(new ReminderDetail(ReminderRule.MissedToday, [Prayer.Zuhr]));
        var two = Gentle(new ReminderDetail(ReminderRule.MissedToday, [Prayer.Zuhr, Prayer.Maghrib]));

        Assert.Equal("آج کی ظہر درج نہیں ہوئی", one.Title);
        Assert.Equal("آج کی 2 نمازیں درج نہیں ہوئیں", two.Title);
        Assert.Equal("اگر رہ گئی ہوں تو فجر سے پہلے قضا پڑھ کر یہاں درج کی جا سکتی ہیں۔", one.Body);
    }

    [Fact]
    public void R2_Fajr_gives_tomorrows_time()
    {
        var tomorrow = DayWindows.For(W.Day.Date.AddDays(1)).Fajr;
        var text = Gentle(new ReminderDetail(ReminderRule.OftenMissed, [Prayer.Fajr], tomorrow));

        Assert.Equal("کل کی فجر", text.Title);
        Assert.Equal($"کل فجر کا وقت {I(UrduFormat.Time(tomorrow.Start))} سے {I(UrduFormat.Time(tomorrow.End))} تک ہے۔ اللہ آسانی فرمائے۔", text.Body);
        Assert.Equal($"کل فجر کا وقت {I("5:19")} سے {I("6:44")} تک ہے۔ اللہ آسانی فرمائے۔", text.Body);
    }

    [Fact]
    public void R2_another_prayer()
    {
        var text = Gentle(new ReminderDetail(ReminderRule.OftenMissed, [Prayer.Zuhr], W.Zuhr));

        Assert.Equal("ظہر کا وقت شروع ہو گیا ہے", text.Title);
        Assert.Equal($"ظہر کا وقت {I("2:45")} تک ہے۔", text.Body);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(30)]
    public void R3_streak(int days)
    {
        var text = Gentle(new ReminderDetail(ReminderRule.Streak, [], StreakDays: days));

        Assert.Equal("ماشاءاللہ", text.Title);
        Assert.Equal($"مسلسل {days} دن پانچوں نمازیں وقت پر۔ اللہ قبول فرمائے۔", text.Body);
    }

    [Fact]
    public void R4_greets_by_name()
    {
        var text = Gentle(new ReminderDetail(ReminderRule.Idle, []));

        Assert.Equal("احمد، السلام علیکم", text.Title);
        Assert.Equal("کچھ دنوں سے کوئی نماز درج نہیں ہوئی۔ آج کی نمازیں درج کرتے رہیں تو حساب رکھنا آسان رہے گا۔", text.Body);
    }

    [Fact]
    public void Reference_lines_stay_off_until_each_is_checked()
    {
        Assert.All(ReferenceLines.All, line => Assert.False(line.Checked, $"{line.Id} was switched on: has Usama checked it against its source?"));
        Assert.Null(Gentle(new ReminderDetail(ReminderRule.Streak, [], StreakDays: 7)).Reference);
        Assert.Null(ReferenceLines.For(ReferenceLines.Q4));
        Assert.Equal($"اللہ کو وہ عمل سب سے زیادہ پسند ہے جو ہمیشہ کیا جائے، چاہے تھوڑا ہو۔ (صحیح بخاری {I("6464")})",
            ReferenceLines.For(ReferenceLines.Q4 with { Checked = true }));
    }

    [Fact]
    public void Every_reference_line_carries_a_citation_with_a_number()
    {
        Assert.Equal(["Q1", "Q2", "Q3", "Q4", "Q5", "Q6"], ReferenceLines.All.Select(l => l.Id));
        Assert.All(ReferenceLines.All, l =>
        {
            Assert.Matches(@"^(صحیح مسلم|صحیح بخاری|سورۃ \S+) ", l.Source);
            Assert.Matches(@"\d", l.Source);
            Assert.EndsWith(")", l.Display);
        });
    }

    /// <summary>No Arabic lookalike letters (ه, ي, ى, ك) anywhere, as in CORE-11's guard.</summary>
    [Fact]
    public void Uses_Urdu_letters_not_Arabic_lookalikes()
    {
        char[] arabicOnly = ['ه', 'ي', 'ى', 'ك'];
        var texts = Enum.GetValues<Prayer>().Select(p => EndingSoonAt(p, TimeSpan.FromMinutes(20)))
            .Append(Gentle(new ReminderDetail(ReminderRule.MissedToday, [Prayer.Zuhr])))
            .Append(Gentle(new ReminderDetail(ReminderRule.MissedToday, [Prayer.Zuhr, Prayer.Asr])))
            .Append(Gentle(new ReminderDetail(ReminderRule.OftenMissed, [Prayer.Fajr], W.Fajr)))
            .Append(Gentle(new ReminderDetail(ReminderRule.OftenMissed, [Prayer.Asr], W.Asr)))
            .Append(Gentle(new ReminderDetail(ReminderRule.Streak, [], StreakDays: 7)))
            .Append(Gentle(new ReminderDetail(ReminderRule.Idle, [])))
            .SelectMany(t => new[] { t.Title, t.Body })
            .Concat(ReferenceLines.All.Select(l => l.Display));

        Assert.All(texts, text => Assert.Equal(-1, text.IndexOfAny(arabicOnly)));
    }
}
