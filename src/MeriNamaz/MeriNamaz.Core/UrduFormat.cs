using System.Globalization;

namespace MeriNamaz.Core;

/// <summary>
/// Every piece of Urdu text the screens and widgets build from data: countdowns, times, time
/// ranges, dates, and prayer and status names. Digits are always Western (0–9), as in the design;
/// the app's <c>@font/urdu</c> draws them in Inter.
/// <para>
/// Fixed labels that never contain data ("ختم ہونے میں", "اگلی نماز" and so on) live in the app's
/// string resources, not here.
/// </para>
/// </summary>
public static class UrduFormat
{
    /// <summary>Left-to-right isolate (U+2066). Starts a run that keeps its digits in order inside RTL text.</summary>
    public const char LeftToRightIsolate = '⁦';

    /// <summary>Pop directional isolate (U+2069). Ends a run started by <see cref="LeftToRightIsolate"/>.</summary>
    public const char PopDirectionalIsolate = '⁩';

    private const string Hour = "گھنٹہ";
    private const string Hours = "گھنٹے";
    private const string Minutes = "منٹ";
    private const string EnDash = "–";
    private const string UrduComma = "،";

    private static readonly string[] DayNames =
    [
        "اتوار",  // Sunday
        "پیر",    // Monday
        "منگل",   // Tuesday
        "بدھ",    // Wednesday
        "جمعرات", // Thursday
        "جمعہ",   // Friday
        "ہفتہ",   // Saturday
    ];

    private static readonly string[] MonthNames =
    [
        "جنوری", "فروری", "مارچ", "اپریل", "مئی", "جون",
        "جولائی", "اگست", "ستمبر", "اکتوبر", "نومبر", "دسمبر",
    ];

    /// <summary>
    /// Time left until a window boundary: "1 گھنٹہ 22 منٹ", "3 گھنٹے 20 منٹ", "1 گھنٹہ", and
    /// minutes only under an hour ("45 منٹ"). Rounds <b>up</b> to the next whole minute, so the
    /// shortest text is "1 منٹ" and "0 منٹ" never shows (TASKS.md open decision 3). Seconds are
    /// never shown because the countdown refreshes once a minute.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The boundary has already passed.</exception>
    public static string Countdown(TimeSpan remaining)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(remaining, TimeSpan.Zero);

        var totalMinutes = Math.Max(1, (remaining.Ticks + TimeSpan.TicksPerMinute - 1) / TimeSpan.TicksPerMinute);
        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;

        if (hours == 0)
            return $"{Number(minutes)} {Minutes}";

        var hourText = $"{Number(hours)} {(hours == 1 ? Hour : Hours)}";
        return minutes == 0 ? hourText : $"{hourText} {Number(minutes)} {Minutes}";
    }

    /// <summary>
    /// A length of sleep for the bedtime text (M11): "7 گھنٹے", "ساڑھے 6 گھنٹے", "1 گھنٹہ", rounded
    /// down to the half hour. Never "ساڑھے 1" ("ڈیڑھ" would be needed): sleep that short is said as "1 گھنٹہ".
    /// </summary>
    public static string SleepHours(TimeSpan sleep)
    {
        var halfHours = Math.Max(0, (int)(sleep.TotalMinutes / 30));
        var hours = halfHours / 2;
        if (hours <= 1)
            return $"{Number(Math.Max(1, hours))} {Hour}";
        var text = $"{Number(hours)} {Hours}";
        return halfHours % 2 == 1 ? $"ساڑھے {text}" : text;
    }

    /// <summary>
    /// The countdown for a widget too small for <see cref="Countdown"/> (the 1×1, TASKS.md WID-10):
    /// "1:12" (hours:minutes) from an hour up, and "45 منٹ" under an hour. Rounds up to the next
    /// whole minute like <see cref="Countdown"/>, so the two always agree.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The boundary has already passed.</exception>
    public static string ShortCountdown(TimeSpan remaining)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(remaining, TimeSpan.Zero);

        var totalMinutes = Math.Max(1, (remaining.Ticks + TimeSpan.TicksPerMinute - 1) / TimeSpan.TicksPerMinute);
        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;

        return hours == 0
            ? $"{Number(minutes)} {Minutes}"
            : $"{Number(hours)}:{minutes.ToString("00", CultureInfo.InvariantCulture)}";
    }

    /// <summary>A 12-hour time with no AM/PM: 13:05 → "1:05", 00:30 → "12:30". Seconds are dropped.</summary>
    public static string Time(TimeOnly time)
    {
        var hour = time.Hour % 12;
        if (hour == 0)
            hour = 12;
        return $"{Number(hour)}:{time.Minute.ToString("00", CultureInfo.InvariantCulture)}";
    }

    /// <summary>An instant as Pakistan wall-clock time, 12-hour, no AM/PM.</summary>
    public static string Time(DateTimeOffset instant) =>
        Time(TimeOnly.FromDateTime(PakistanTime.ToLocal(instant).DateTime));

    /// <summary>
    /// A window such as "5:12 – 6:38", wrapped in a left-to-right isolate so it reads start to end,
    /// left to right, inside RTL text (as in the design), instead of the bidi algorithm reordering it.
    /// </summary>
    public static string Range(TimeOnly start, TimeOnly end) => Isolate($"{Time(start)} {EnDash} {Time(end)}");

    /// <summary>A window between two instants, in Pakistan time. See <see cref="Range(TimeOnly, TimeOnly)"/>.</summary>
    public static string Range(DateTimeOffset start, DateTimeOffset end) => Isolate($"{Time(start)} {EnDash} {Time(end)}");

    /// <summary>Wraps text in a left-to-right isolate (U+2066 … U+2069).</summary>
    public static string Isolate(string text) => $"{LeftToRightIsolate}{text}{PopDirectionalIsolate}";

    /// <summary>The day bar's date: "ہفتہ، 28 نومبر". No year, as in the design.</summary>
    public static string Date(DateOnly date) =>
        $"{DayName(date.DayOfWeek)}{UrduComma} {Number(date.Day)} {MonthName(date.Month)}";

    /// <summary>Urdu weekday name: Saturday → "ہفتہ".</summary>
    public static string DayName(DayOfWeek day) => DayNames[(int)day];

    /// <summary>Urdu name of a Gregorian month, 1–12: 11 → "نومبر".</summary>
    public static string MonthName(int month)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(month, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(month, 12);
        return MonthNames[month - 1];
    }

    /// <summary>The prayer's Urdu name: فجر، ظہر، عصر، مغرب، عشاء.</summary>
    public static string Name(Prayer prayer) => prayer switch
    {
        Prayer.Fajr => "فجر",
        Prayer.Zuhr => "ظہر",
        Prayer.Asr => "عصر",
        Prayer.Maghrib => "مغرب",
        Prayer.Isha => "عشاء",
        _ => throw new ArgumentOutOfRangeException(nameof(prayer), prayer, null),
    };

    /// <summary>
    /// The status chip's label, as in the artboards: باقی (upcoming), جاری (current), وقت پر,
    /// قضا, چھوٹ گئی (missed) and عذر (excused).
    /// </summary>
    public static string Name(PrayerStatus status) => status switch
    {
        PrayerStatus.Upcoming => "باقی",
        PrayerStatus.Current => "جاری",
        PrayerStatus.OnTime => "وقت پر",
        PrayerStatus.Qaza => "قضا",
        PrayerStatus.Missed => "چھوٹ گئی",
        PrayerStatus.Excused => "عذر",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
}
