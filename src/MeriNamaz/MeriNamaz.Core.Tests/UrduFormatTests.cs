using System.Globalization;

namespace MeriNamaz.Core.Tests;

public class UrduFormatTests
{
    private const string Lri = "⁦";
    private const string Pdi = "⁩";

    [Theory]
    [InlineData("0:59:30", "1 گھنٹہ")]
    [InlineData("1:00:00", "1 گھنٹہ")]
    [InlineData("2:05:00", "2 گھنٹے 5 منٹ")]
    [InlineData("0:45:00", "45 منٹ")]
    [InlineData("0:00:20", "1 منٹ")]
    [InlineData("0:00:00", "1 منٹ")]
    [InlineData("0:00:00.001", "1 منٹ")]
    [InlineData("0:01:00", "1 منٹ")]
    [InlineData("0:01:01", "2 منٹ")]
    [InlineData("1:22:00", "1 گھنٹہ 22 منٹ")]
    [InlineData("1:21:01", "1 گھنٹہ 22 منٹ")]
    [InlineData("1:12:00", "1 گھنٹہ 12 منٹ")]
    [InlineData("3:20:00", "3 گھنٹے 20 منٹ")]
    [InlineData("0:09:00", "9 منٹ")]
    [InlineData("1:59:30", "2 گھنٹے")]
    [InlineData("13:00:00", "13 گھنٹے")]
    public void Countdown_rounds_up_to_the_minute_and_pluralises_hours(string remaining, string expected)
    {
        Assert.Equal(expected, UrduFormat.Countdown(TimeSpan.Parse(remaining, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Countdown_refuses_a_boundary_that_has_passed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UrduFormat.Countdown(TimeSpan.FromSeconds(-1)));
    }

    [Theory]
    [InlineData("01:12:00", "1:12")]
    [InlineData("01:00:00", "1:00")]
    [InlineData("00:59:01", "1:00")]
    [InlineData("04:05:00", "4:05")]
    [InlineData("00:09:00", "9 منٹ")]
    [InlineData("00:00:20", "1 منٹ")]
    [InlineData("00:00:00", "1 منٹ")]
    public void ShortCountdown_is_hours_colon_minutes_or_minutes_under_an_hour(string remaining, string expected)
    {
        Assert.Equal(expected, UrduFormat.ShortCountdown(TimeSpan.Parse(remaining, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void ShortCountdown_refuses_a_boundary_that_has_passed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UrduFormat.ShortCountdown(TimeSpan.FromSeconds(-1)));
    }

    [Theory]
    [InlineData(13, 5, "1:05")]
    [InlineData(5, 12, "5:12")]
    [InlineData(17, 3, "5:03")]
    [InlineData(11, 58, "11:58")]
    [InlineData(12, 0, "12:00")]
    [InlineData(0, 30, "12:30")]
    [InlineData(23, 59, "11:59")]
    public void Time_is_twelve_hour_without_am_pm(int hour, int minute, string expected)
    {
        Assert.Equal(expected, UrduFormat.Time(new TimeOnly(hour, minute)));
    }

    [Fact]
    public void Time_drops_seconds()
    {
        Assert.Equal("5:12", UrduFormat.Time(new TimeOnly(5, 12, 59)));
    }

    [Fact]
    public void Time_of_an_instant_is_in_Pakistan_time()
    {
        // 09:45 UTC is 14:45 in Okara.
        Assert.Equal("2:45", UrduFormat.Time(new DateTimeOffset(2026, 11, 28, 9, 45, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Range_is_wrapped_in_a_left_to_right_isolate()
    {
        var range = UrduFormat.Range(new TimeOnly(5, 12), new TimeOnly(6, 38));

        Assert.Equal($"{Lri}5:12 – 6:38{Pdi}", range);
    }

    [Fact]
    public void Range_of_instants_is_in_Pakistan_time()
    {
        var start = PakistanTime.At(new DateOnly(2026, 11, 28), new TimeOnly(14, 45));
        var end = start.AddHours(2).AddMinutes(18);

        Assert.Equal($"{Lri}2:45 – 5:03{Pdi}", UrduFormat.Range(start.ToUniversalTime(), end.ToUniversalTime()));
    }

    [Fact]
    public void Date_matches_the_design_sample()
    {
        Assert.Equal("ہفتہ، 28 نومبر", UrduFormat.Date(new DateOnly(2026, 11, 28)));
    }

    [Theory]
    [InlineData(22, "اتوار")]
    [InlineData(23, "پیر")]
    [InlineData(24, "منگل")]
    [InlineData(25, "بدھ")]
    [InlineData(26, "جمعرات")]
    [InlineData(27, "جمعہ")]
    [InlineData(28, "ہفتہ")]
    public void Date_names_all_seven_weekdays(int novemberDay, string dayName)
    {
        Assert.Equal($"{dayName}، {novemberDay} نومبر", UrduFormat.Date(new DateOnly(2026, 11, novemberDay)));
    }

    [Theory]
    [InlineData(1, "جنوری")]
    [InlineData(2, "فروری")]
    [InlineData(3, "مارچ")]
    [InlineData(4, "اپریل")]
    [InlineData(5, "مئی")]
    [InlineData(6, "جون")]
    [InlineData(7, "جولائی")]
    [InlineData(8, "اگست")]
    [InlineData(9, "ستمبر")]
    [InlineData(10, "اکتوبر")]
    [InlineData(11, "نومبر")]
    [InlineData(12, "دسمبر")]
    public void Date_names_all_twelve_months(int month, string monthName)
    {
        Assert.Equal(monthName, UrduFormat.MonthName(month));
        Assert.EndsWith($" 1 {monthName}", UrduFormat.Date(new DateOnly(2027, month, 1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void MonthName_refuses_an_invalid_month(int month)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UrduFormat.MonthName(month));
    }

    [Theory]
    [InlineData(Prayer.Fajr, "فجر")]
    [InlineData(Prayer.Zuhr, "ظہر")]
    [InlineData(Prayer.Asr, "عصر")]
    [InlineData(Prayer.Maghrib, "مغرب")]
    [InlineData(Prayer.Isha, "عشاء")]
    public void Prayer_names(Prayer prayer, string expected)
    {
        Assert.Equal(expected, UrduFormat.Name(prayer));
    }

    [Theory]
    [InlineData(PrayerStatus.Upcoming, "باقی")]
    [InlineData(PrayerStatus.Current, "جاری")]
    [InlineData(PrayerStatus.OnTime, "وقت پر")]
    [InlineData(PrayerStatus.Qaza, "قضا")]
    [InlineData(PrayerStatus.Missed, "چھوٹ گئی")]
    [InlineData(PrayerStatus.Excused, "عذر")]
    public void Status_names(PrayerStatus status, string expected)
    {
        Assert.Equal(expected, UrduFormat.Name(status));
    }

    /// <summary>
    /// Arabic letters that look like Urdu ones but are different code points (ه, ي, ى, ك).
    /// Nastaliq shapes them differently and they break search and comparison, so none may appear.
    /// </summary>
    [Fact]
    public void Output_uses_Urdu_letters_not_Arabic_lookalikes()
    {
        char[] arabicOnly = ['ه', 'ي', 'ى', 'ك'];
        var all = Enum.GetValues<Prayer>().Select(UrduFormat.Name)
            .Concat(Enum.GetValues<PrayerStatus>().Select(UrduFormat.Name))
            .Concat(Enum.GetValues<DayOfWeek>().Select(UrduFormat.DayName))
            .Concat(Enumerable.Range(1, 12).Select(UrduFormat.MonthName))
            .Append(UrduFormat.Countdown(TimeSpan.FromMinutes(62)))
            .Append(UrduFormat.Countdown(TimeSpan.FromMinutes(122)));

        Assert.All(all, text => Assert.Equal(-1, text.IndexOfAny(arabicOnly)));
    }

    [Fact]
    public void Digits_are_western_whatever_the_current_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            Assert.Equal("1 گھنٹہ 22 منٹ", UrduFormat.Countdown(TimeSpan.FromMinutes(82)));
            Assert.Equal("5:12", UrduFormat.Time(new TimeOnly(5, 12)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
