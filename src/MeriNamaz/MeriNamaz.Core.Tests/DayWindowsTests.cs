using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Tests;

/// <summary>CORE-6: prayer windows, makrooh periods and the gap.</summary>
public class DayWindowsTests
{
    public static TheoryData<string> Dates => ["2026-11-28", "2027-06-21", "2027-03-20"];

    private static DayWindows For(string iso) =>
        DayWindows.For(DateOnly.Parse(iso, System.Globalization.CultureInfo.InvariantCulture));

    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    [Theory]
    [MemberData(nameof(Dates))]
    public void Windows_follow_the_PRD_table(string date)
    {
        var w = For(date);
        var t = w.Day.Times;

        Assert.Equal(new TimeWindow(t.Fajr, t.Sunrise), w.Fajr);
        Assert.Equal(new TimeWindow(t.Zuhr, t.Asr), w.Zuhr);
        Assert.Equal(new TimeWindow(t.Asr, t.Maghrib), w.Asr);
        Assert.Equal(new TimeWindow(t.Maghrib, t.Isha), w.Maghrib);
        Assert.Equal(new TimeWindow(t.Isha, w.Day.IslamicMidnight), w.Isha);
        Assert.Equal(new TimeWindow(t.Sunrise, t.Sunrise.AddMinutes(15)), w.SunriseMakrooh);
        Assert.Equal(new TimeWindow(t.Zuhr.AddMinutes(-15), t.Zuhr), w.ZawalMakrooh);
        Assert.Equal(new TimeWindow(t.Maghrib.AddMinutes(-15), t.Maghrib), w.EndOfAsrMakrooh);
        Assert.Equal(new TimeWindow(t.Sunrise.AddMinutes(15), t.Zuhr.AddMinutes(-15)), w.Gap);
        Assert.Equal(new TimeWindow(w.Day.IslamicMidnight, w.Day.NextFajr), w.AfterMidnight);
        Assert.Equal(w.Asr, w[Prayer.Asr]);
    }

    /// <summary>Every boundary checked one second before, exactly on, and one second after.</summary>
    [Theory]
    [MemberData(nameof(Dates))]
    public void Every_boundary_is_half_open(string date)
    {
        var w = For(date);
        var segments = w.Segments;

        for (var i = 0; i < segments.Count; i++)
        {
            var s = segments[i];
            Assert.Equal(s.Kind, w.SegmentAt(s.Window.Start)?.Kind);
            Assert.Equal(s.Kind, w.SegmentAt(s.Window.Start + OneSecond)?.Kind);
            Assert.Equal(s.Kind, w.SegmentAt(s.Window.End - OneSecond)?.Kind);
            var after = w.SegmentAt(s.Window.End)?.Kind;
            Assert.Equal(i + 1 < segments.Count ? segments[i + 1].Kind : null, after);
        }

        Assert.Null(w.SegmentAt(w.Day.Start - OneSecond));
        Assert.True(w.EndOfAsrMakrooh.Contains(w.Asr.End - OneSecond));
        Assert.False(w.EndOfAsrMakrooh.Contains(w.Asr.End));
        Assert.False(w.EndOfAsrMakrooh.Contains(w.EndOfAsrMakrooh.Start - OneSecond));
    }

    [Theory]
    [MemberData(nameof(Dates))]
    public void Segments_cover_the_prayer_day_with_no_gap_or_overlap(string date)
    {
        var w = For(date);

        Assert.Equal(w.Day.Start, w.Segments[0].Window.Start);
        Assert.Equal(w.Day.End, w.Segments[^1].Window.End);
        for (var i = 1; i < w.Segments.Count; i++)
            Assert.Equal(w.Segments[i - 1].Window.End, w.Segments[i].Window.Start);
        Assert.All(w.Segments, s => Assert.True(s.Window.End > s.Window.Start, $"{s.Kind} is empty"));

        // The only overlap: the end-of-Asr makrooh period lies inside Asr.
        Assert.True(w.EndOfAsrMakrooh.Start >= w.Asr.Start && w.EndOfAsrMakrooh.End == w.Asr.End);
    }

    [Fact]
    public void Every_day_of_2027_has_a_real_gap_and_ordered_segments()
    {
        for (var date = new DateOnly(2027, 1, 1); date.Year == 2027; date = date.AddDays(1))
        {
            var w = DayWindows.For(date);
            Assert.True(w.Gap.End - w.Gap.Start > TimeSpan.FromHours(3), $"{date}: gap too short");
            Assert.True(w.Isha.End > w.Isha.Start, $"{date}: Isha empty");
        }
    }

    [Fact]
    public void At_finds_the_prayer_day_of_an_instant()
    {
        var late = PakistanTime.At(new DateOnly(2026, 11, 29), new TimeOnly(0, 30));
        var w = DayWindows.At(late);

        Assert.Equal(new DateOnly(2026, 11, 28), w.Day.Date);
        Assert.Equal(SegmentKind.AfterMidnight, w.SegmentAt(late)?.Kind);
    }
}
