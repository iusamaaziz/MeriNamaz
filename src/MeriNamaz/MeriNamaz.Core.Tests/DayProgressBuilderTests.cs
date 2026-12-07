using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Tests;

/// <summary>CORE-10: the checkpoint track model, from real windows and moments.</summary>
public class DayProgressBuilderTests
{
    private const PrayerStatus G = PrayerStatus.OnTime, R = PrayerStatus.Missed, C = PrayerStatus.Current,
        U = PrayerStatus.Upcoming, Y = PrayerStatus.Qaza, X = PrayerStatus.Excused;

    private static readonly DayWindows W = DayWindows.For(new DateOnly(2026, 11, 28));
    private static Moment At(DateTimeOffset now) => MomentResolver.Resolve(W, now);

    [Fact]
    public void Asr_current_with_Fajr_on_time_and_Zuhr_missed_fills_to_Asr()
    {
        var p = DayProgressBuilder.Build([G, R, C, U, U], At(W.Asr.Start.AddMinutes(30)), isExcused: false);

        Assert.Equal(Prayer.Asr, p.FillsTo);
        Assert.Equal([G, R, C, U, U], p.Nodes.Select(n => n.Status));
        Assert.Equal([false, false, true, false, false], p.Nodes.Select(n => n.IsCurrent));
        Assert.Equal(Enum.GetValues<Prayer>(), p.Nodes.Select(n => n.Prayer));
    }

    [Fact]
    public void The_gap_after_sunrise_has_no_current_and_no_fill_beyond_Fajr()
    {
        var p = DayProgressBuilder.Build([G, U, U, U, U], At(W.Gap.Start.AddMinutes(10)), isExcused: false);

        Assert.Equal(Prayer.Fajr, p.FillsTo);
        Assert.All(p.Nodes, n => Assert.False(n.IsCurrent));
        Assert.Equal(G, p.Nodes[0].Status);
    }

    [Fact]
    public void An_excused_day_is_all_excused_with_no_fill_and_no_current()
    {
        var p = DayProgressBuilder.Build([G, R, C, U, U], At(W.Asr.Start.AddMinutes(30)), isExcused: true);

        Assert.Equal(Prayer.Fajr, p.FillsTo);
        Assert.All(p.Nodes, n => Assert.Equal(X, n.Status));
        Assert.All(p.Nodes, n => Assert.False(n.IsCurrent));
    }

    [Theory]
    [InlineData(PrayerStatus.Missed)]
    [InlineData(PrayerStatus.OnTime)]
    public void After_midnight_Isha_is_current_and_the_track_is_full(PrayerStatus isha)
    {
        var p = DayProgressBuilder.Build([G, Y, G, G, isha], At(W.AfterMidnight.Start.AddMinutes(30)), isExcused: false);

        Assert.Equal(Prayer.Isha, p.FillsTo);
        Assert.True(p.Nodes[(int)Prayer.Isha].IsCurrent);
        Assert.Equal(isha, p.Nodes[(int)Prayer.Isha].Status);
    }

    [Fact]
    public void A_past_day_is_full_with_nothing_current()
    {
        var p = DayProgressBuilder.Build([G, Y, R, G, G], moment: null, isExcused: false);

        Assert.Equal(Prayer.Isha, p.FillsTo);
        Assert.All(p.Nodes, n => Assert.False(n.IsCurrent));
    }

    [Fact]
    public void Five_statuses_are_required()
    {
        Assert.Throws<ArgumentException>(() => DayProgressBuilder.Build([G, G], null, false));
    }
}
