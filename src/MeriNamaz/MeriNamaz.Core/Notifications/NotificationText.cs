using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Reminders;

namespace MeriNamaz.Core.Notifications;

/// <summary>What a notification says: a title, a body and, for some gentle reminders, a reference line.</summary>
/// <param name="Title">The bold first line.</param>
/// <param name="Body">The text under it.</param>
/// <param name="Reference">A Quran or hadith line (مفہوم) with its source, or null (decision 14).</param>
public sealed record NotificationContent(string Title, string Body, string? Reference);

/// <summary>
/// Builds the Urdu text of every notification from <c>docs/notifications-copy.md</c> (NTF-5), with
/// <see cref="UrduFormat"/> for names, times and countdowns, as on Today. Fixed labels that hold no
/// data (channel names, the "نماز ادا کی" action) are Android string resources instead.
/// <para>
/// Tone (copy rules): speak to آپ, never blame, and say "درج نہیں ہوئی" (not recorded): the app only
/// knows what was recorded. The verbs agree with نماز (feminine), so one text fits men and women.
/// </para>
/// </summary>
public static class NotificationText
{
    /// <summary>The text for a planned notification, at the moment it is posted.</summary>
    /// <param name="planned">From <see cref="EndingSoonPlanner"/> or <see cref="ReminderPlanner"/>.</param>
    /// <param name="windows">The windows of the notification's prayer day.</param>
    /// <param name="profile">The person (R4 greets them by name).</param>
    /// <param name="now">When it is posted: the countdown is measured from here.</param>
    public static NotificationContent For(PlannedNotification planned, DayWindows windows, Profile profile, DateTimeOffset now) =>
        planned.Kind switch
        {
            NotificationKind.EndingSoon => EndingSoon(planned, windows, now),
            NotificationKind.Gentle => Gentle(planned, profile),
            NotificationKind.Bedtime => throw new ArgumentException("Bedtime text needs the records: use NotificationText.Bedtime.", nameof(planned)),
            _ => throw new ArgumentOutOfRangeException(nameof(planned), planned.Kind, null),
        };

    /// <summary>
    /// The bedtime text (M11, <c>docs/notifications-copy.md</c> §3), chosen when it fires: Isha recorded
    /// or not, a full or a short night, and one extra line for a folded-in gentle reminder.
    /// </summary>
    /// <param name="night">The night's numbers (<see cref="PlannedNotification.Bedtime"/>).</param>
    /// <param name="windows">The prayer day's windows: the Fajr time is its next Fajr.</param>
    /// <param name="ishaRecorded">Whether Isha is recorded now.</param>
    /// <param name="folded">A folded-in reminder that still holds now, or null.</param>
    public static NotificationContent Bedtime(BedtimeNight night, DayWindows windows, bool ishaRecorded, Reminders.ReminderDetail? folded)
    {
        var hours = UrduFormat.SleepHours(night.SleepPossible);
        var fajr = $"فجر کا وقت {Time(windows.Day.NextFajr)} سے ہے۔";
        var isha = ishaRecorded ? "" : "عشاء ابھی درج نہیں ہوئی۔ ";
        var body = night.IsShortNight
            ? $"{isha}آج رات فجر سے پہلے نیند کے لیے تقریباً {hours} ہیں، اس لیے {(ishaRecorded ? "" : "عشاء پڑھ کر ")}جلدی سو جائیں۔ {fajr}"
            : $"{isha}{(ishaRecorded ? "ابھی سو جائیں" : "عشاء پڑھ کر سو جائیں")} تو فجر سے پہلے {hours} کی نیند ہو جائے گی۔ {fajr}";
        if (folded is not null && FoldedLine(folded) is { } line)
            body += "\n" + line;
        return new NotificationContent("سونے کا وقت", body, ReferenceLines.For(ReferenceLines.Q6));
    }

    /// <summary>The Fajr wake alarm's text (M11, copy §4).</summary>
    /// <param name="fajr">The Fajr window it wakes for.</param>
    public static NotificationContent WakeAlarm(TimeWindow fajr) =>
        new("فجر کا وقت ہو گیا ہے", $"فجر کا وقت {Time(fajr.End)} تک ہے۔ اٹھ کر فجر پڑھ لیں۔", null);

    /// <summary>The one line a gentle reminder adds to bedtime (decision 19), or null when bedtime already says it.</summary>
    private static string? FoldedLine(Reminders.ReminderDetail detail) => detail.Rule switch
    {
        ReminderRule.MissedToday => detail.Prayers.Count == 1
            ? $"آج کی {UrduFormat.Name(detail.Prayers[0])} درج نہیں ہوئی، فجر سے پہلے قضا پڑھ کر درج کی جا سکتی ہے۔"
            : $"آج کی {Number(detail.Prayers.Count)} نمازیں درج نہیں ہوئیں، فجر سے پہلے قضا پڑھ کر درج کی جا سکتی ہیں۔",
        ReminderRule.OftenMissed when detail.Prayers[0] == Prayer.Isha => null,
        _ => Gentle(new PlannedNotification(NotificationKind.Gentle, "folded", default, default, default) { Reminder = detail },
            new Profile("", Gender.Male, default)).Title,
    };

    private static NotificationContent EndingSoon(PlannedNotification planned, DayWindows windows, DateTimeOffset now)
    {
        var prayer = planned.Prayer ?? throw new ArgumentException("An ending-soon notification names its prayer.", nameof(planned));
        var countdownTo = planned.CountdownTo ?? EndingSoonPlanner.CountdownTo(windows, prayer);
        var left = countdownTo > now ? countdownTo - now : TimeSpan.FromMinutes(1);
        var countdown = UrduFormat.Countdown(left);
        var name = UrduFormat.Name(prayer);

        if (prayer == Prayer.Asr)
        {
            return new NotificationContent(
                $"عصر کا مکروہ وقت {countdown} میں شروع ہو رہا ہے",
                $"عصر ابھی درج نہیں ہوئی۔ مکروہ وقت {Time(windows.EndOfAsrMakrooh.Start)} سے، اور عصر کا وقت {Time(windows.Asr.End)} تک ہے۔",
                null);
        }

        return new NotificationContent(
            $"{name} کا وقت {countdown} میں ختم ہو رہا ہے",
            $"{name} ابھی درج نہیں ہوئی۔ وقت {Time(windows[prayer].End)} تک ہے۔",
            null);
    }

    private static NotificationContent Gentle(PlannedNotification planned, Profile profile)
    {
        var detail = planned.Reminder ?? throw new ArgumentException("A gentle reminder carries its rule's detail.", nameof(planned));
        return detail.Rule switch
        {
            ReminderRule.MissedToday => new NotificationContent(
                detail.Prayers.Count == 1
                    ? $"آج کی {UrduFormat.Name(detail.Prayers[0])} درج نہیں ہوئی"
                    : $"آج کی {Number(detail.Prayers.Count)} نمازیں درج نہیں ہوئیں",
                "اگر رہ گئی ہوں تو فجر سے پہلے قضا پڑھ کر یہاں درج کی جا سکتی ہیں۔",
                ReferenceLines.For(ReferenceLines.Q1)),

            ReminderRule.OftenMissed when detail.Prayers[0] == Prayer.Fajr => new NotificationContent(
                "کل کی فجر",
                $"کل فجر کا وقت {Time(Window(detail).Start)} سے {Time(Window(detail).End)} تک ہے۔ اللہ آسانی فرمائے۔",
                ReferenceLines.For(ReferenceLines.Q2)),

            ReminderRule.OftenMissed => new NotificationContent(
                $"{UrduFormat.Name(detail.Prayers[0])} کا وقت شروع ہو گیا ہے",
                $"{UrduFormat.Name(detail.Prayers[0])} کا وقت {Time(Window(detail).End)} تک ہے۔",
                ReferenceLines.For(ReferenceLines.Q3)),

            ReminderRule.Streak => new NotificationContent(
                "ماشاءاللہ",
                $"مسلسل {Number(detail.StreakDays ?? 0)} دن پانچوں نمازیں وقت پر۔ اللہ قبول فرمائے۔",
                ReferenceLines.For(ReferenceLines.Q4)),

            ReminderRule.Idle => new NotificationContent(
                $"{profile.Name}، السلام علیکم",
                "کچھ دنوں سے کوئی نماز درج نہیں ہوئی۔ آج کی نمازیں درج کرتے رہیں تو حساب رکھنا آسان رہے گا۔",
                ReferenceLines.For(ReferenceLines.Q5)),

            _ => throw new ArgumentOutOfRangeException(nameof(planned), detail.Rule, null),
        };
    }

    private static TimeWindow Window(ReminderDetail detail) =>
        detail.Window ?? throw new ArgumentException("This reminder names a window.", nameof(detail));

    /// <summary>A time like "5:04", isolated so it keeps its order inside RTL text.</summary>
    private static string Time(DateTimeOffset instant) => UrduFormat.Isolate(UrduFormat.Time(instant));

    /// <summary>A count in Western digits whatever the culture, as everywhere in the app.</summary>
    private static string Number(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>
/// The fixed list of Quran and hadith lines a gentle reminder may show (decision 14), each with its
/// source. A line is shown only once it is <see cref="ReferenceLine.Checked"/> against its source by
/// Usama or someone he trusts; until then reminders go out without it.
/// </summary>
public static class ReferenceLines
{
    /// <summary>A reference line: the meaning (مفہوم) and its citation.</summary>
    /// <param name="Id">Q1 to Q6, as in <c>docs/notifications-copy.md</c>.</param>
    /// <param name="Text">The meaning in plain Urdu.</param>
    /// <param name="Source">Where it is from, with the number (sunnah.com numbering for hadith).</param>
    /// <param name="Checked">Whether it has been checked against its source and may ship.</param>
    public sealed record ReferenceLine(string Id, string Text, string Source, bool Checked)
    {
        /// <summary>The line as shown: the meaning, then the source in brackets.</summary>
        public string Display => $"{Text} ({Source})";
    }

    // NOT YET CHECKED (7 Dec 2026): Usama checks each line before it ships; set Checked to true per line then.
    public static readonly ReferenceLine Q1 = new("Q1",
        "جو نماز بھول جائے یا سوتا رہ جائے، تو جب یاد آئے پڑھ لے۔",
        "صحیح مسلم " + UrduFormat.Isolate("684"), Checked: false);

    public static readonly ReferenceLine Q2 = new("Q2",
        "جس نے فجر کی نماز پڑھی وہ اللہ کی حفاظت میں ہے۔",
        "صحیح مسلم " + UrduFormat.Isolate("657"), Checked: false);

    public static readonly ReferenceLine Q3 = new("Q3",
        "اللہ کو سب سے زیادہ پسند عمل نماز کو اس کے وقت پر پڑھنا ہے۔",
        "صحیح بخاری " + UrduFormat.Isolate("527"), Checked: false);

    public static readonly ReferenceLine Q4 = new("Q4",
        "اللہ کو وہ عمل سب سے زیادہ پسند ہے جو ہمیشہ کیا جائے، چاہے تھوڑا ہو۔",
        "صحیح بخاری " + UrduFormat.Isolate("6464"), Checked: false);

    public static readonly ReferenceLine Q5 = new("Q5",
        "بے شک نماز مومنوں پر مقررہ وقتوں میں فرض ہے۔",
        "سورۃ النساء " + UrduFormat.Isolate("4:103"), Checked: false);

    // M11 bedtime (SLP-1, 11 Dec 2026): sunnah.com/bukhari:568, narrated by Abu Barzah. NOT YET CHECKED.
    public static readonly ReferenceLine Q6 = new("Q6",
        "رسول اللہ ﷺ عشاء سے پہلے سونے اور عشاء کے بعد باتیں کرنے کو ناپسند فرماتے تھے۔",
        "صحیح بخاری " + UrduFormat.Isolate("568"), Checked: false);

    /// <summary>All six, in order: Q1–Q5 for gentle reminders, Q6 for bedtime.</summary>
    public static IReadOnlyList<ReferenceLine> All { get; } = [Q1, Q2, Q3, Q4, Q5, Q6];

    /// <summary>The line to show, or null while it is not checked.</summary>
    public static string? For(ReferenceLine line) => line.Checked ? line.Display : null;
}
