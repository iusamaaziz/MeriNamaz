using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Tests;

/// <summary>CORE-7: one row per state per boundary, on 28 Nov 2026 (Fajr 5:19, sunrise 6:43, Zuhr 11:55, Asr 2:45, Maghrib 5:04, Isha 6:29, midnight 11:12).</summary>
public class MomentResolverTests
{
    private static readonly DateOnly Day = new(2026, 11, 28);
    private static readonly DayWindows W = DayWindows.For(Day);
    private static readonly MomentResolver Resolver = new();

    public enum Expect { InWindow, InWindowBadge, Sunrise, Zawal, Gap, AfterMidnight }

    /// <summary>(Where, minutes from it, expected kind, expected prayer, expected countdown in minutes)</summary>
    public static TheoryData<string, int, Expect, Prayer?, int> Cases => new()
    {
        { "fajr", 0, Expect.InWindow, Prayer.Fajr, 84 },
        { "sunrise", -1, Expect.InWindow, Prayer.Fajr, 1 },
        { "sunrise", 0, Expect.Sunrise, null, 15 },
        { "sunrise", 5, Expect.Sunrise, null, 10 },
        { "sunrise", 15, Expect.Gap, Prayer.Zuhr, 297 },
        { "zuhr", -16, Expect.Gap, Prayer.Zuhr, 16 },
        { "zuhr", -15, Expect.Zawal, null, 15 },
        { "zuhr", -1, Expect.Zawal, null, 1 },
        { "zuhr", 0, Expect.InWindow, Prayer.Zuhr, 170 },
        { "asr", -1, Expect.InWindow, Prayer.Zuhr, 1 },
        { "asr", 0, Expect.InWindow, Prayer.Asr, 139 },
        { "maghrib", -16, Expect.InWindow, Prayer.Asr, 16 },
        { "maghrib", -15, Expect.InWindowBadge, Prayer.Asr, 15 },
        { "maghrib", -1, Expect.InWindowBadge, Prayer.Asr, 1 },
        { "maghrib", 0, Expect.InWindow, Prayer.Maghrib, 85 },
        { "isha", 0, Expect.InWindow, Prayer.Isha, 283 },
        { "midnight", -1, Expect.InWindow, Prayer.Isha, 1 },
        { "midnight", 0, Expect.AfterMidnight, Prayer.Isha, 367 },
        { "nextfajr", -1, Expect.AfterMidnight, Prayer.Isha, 1 },
    };

    private static DateTimeOffset Point(string where) => where switch
    {
        "fajr" => W.Day.Times.Fajr,
        "sunrise" => W.Day.Times.Sunrise,
        "zuhr" => W.Day.Times.Zuhr,
        "asr" => W.Day.Times.Asr,
        "maghrib" => W.Day.Times.Maghrib,
        "isha" => W.Day.Times.Isha,
        "midnight" => W.Day.IslamicMidnight,
        "nextfajr" => W.Day.NextFajr,
        _ => throw new ArgumentOutOfRangeException(nameof(where)),
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Resolves_each_state_at_its_boundaries(string where, int minutes, Expect expect, Prayer? prayer, int countdownMinutes)
    {
        var now = Point(where).AddMinutes(minutes);
        var moment = Resolver.Resolve(now);

        switch (expect)
        {
            case Expect.InWindow or Expect.InWindowBadge:
                var w = Assert.IsType<Moment.InWindow>(moment);
                Assert.Equal(prayer, w.Prayer);
                Assert.Equal(expect == Expect.InWindowBadge, w.MakroohBadge);
                Assert.Equal(W[w.Prayer], w.Window);
                break;
            case Expect.Sunrise or Expect.Zawal:
                var m = Assert.IsType<Moment.Makrooh>(moment);
                Assert.Equal(expect == Expect.Sunrise ? MakroohKind.Sunrise : MakroohKind.Zawal, m.Kind);
                break;
            case Expect.Gap:
                var g = Assert.IsType<Moment.Gap>(moment);
                Assert.Equal(Prayer.Zuhr, g.Next);
                Assert.Equal(W.Zuhr, g.NextWindow);
                break;
            case Expect.AfterMidnight:
                var a = Assert.IsType<Moment.AfterMidnight>(moment);
                Assert.Equal(W.Isha, a.IshaWindow);
                break;
        }

        Assert.Equal(TimeSpan.FromMinutes(countdownMinutes), moment.Countdown);
    }

    [Fact]
    public void Half_past_midnight_is_after_midnight_on_the_previous_prayer_day()
    {
        var now = PakistanTime.At(Day.AddDays(1), new TimeOnly(0, 30));

        var moment = Assert.IsType<Moment.AfterMidnight>(Resolver.Resolve(now));

        Assert.Equal(W.Isha, moment.IshaWindow); // 28 Nov's Isha
        Assert.Equal(W.Day.NextFajr - now, moment.FajrStartsIn);
        Assert.Equal("4 گھنٹے 49 منٹ", moment.CountdownText); // to Fajr at 5:19 on 29 Nov
    }

    [Fact]
    public void Outside_the_given_prayer_day_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MomentResolver.Resolve(W, W.Day.End));
    }
}
