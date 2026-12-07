using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Tests;

/// <summary>CORE-8: prayer status evaluation.</summary>
public class StatusEvaluatorTests
{
    private static readonly DayWindows W = DayWindows.For(new DateOnly(2026, 11, 28));
    private static readonly DateTimeOffset InAsr = W.Asr.Start.AddMinutes(30);

    [Theory]
    [InlineData(Prayer.Maghrib, PrayerStatus.Upcoming)] // before its window
    [InlineData(Prayer.Isha, PrayerStatus.Upcoming)]
    [InlineData(Prayer.Asr, PrayerStatus.Current)]      // inside, no record
    [InlineData(Prayer.Zuhr, PrayerStatus.Missed)]      // window over, no record
    [InlineData(Prayer.Fajr, PrayerStatus.Missed)]
    public void Without_a_record_the_window_decides(Prayer prayer, PrayerStatus expected)
    {
        Assert.Equal(expected, StatusEvaluator.Evaluate(prayer, null, false, W, InAsr));
    }

    [Theory]
    [InlineData(Prayer.Fajr, PrayerStatus.OnTime)]
    [InlineData(Prayer.Zuhr, PrayerStatus.Qaza)]
    [InlineData(Prayer.Asr, PrayerStatus.OnTime)]
    public void A_record_wins_over_the_window(Prayer prayer, PrayerStatus recorded)
    {
        Assert.Equal(recorded, StatusEvaluator.Evaluate(prayer, recorded, false, W, InAsr));
    }

    [Theory]
    [InlineData(Prayer.Fajr, PrayerStatus.OnTime)]
    [InlineData(Prayer.Zuhr, null)]
    [InlineData(Prayer.Asr, null)]
    [InlineData(Prayer.Isha, PrayerStatus.Qaza)]
    public void An_excused_day_is_excused_for_all_five_whatever_was_recorded(Prayer prayer, PrayerStatus? recorded)
    {
        Assert.Equal(PrayerStatus.Excused, StatusEvaluator.Evaluate(prayer, recorded, true, W, InAsr));
    }

    [Fact]
    public void Window_boundaries_are_half_open()
    {
        Assert.Equal(PrayerStatus.Upcoming, StatusEvaluator.Evaluate(Prayer.Asr, null, false, W, W.Asr.Start.AddTicks(-1)));
        Assert.Equal(PrayerStatus.Current, StatusEvaluator.Evaluate(Prayer.Asr, null, false, W, W.Asr.Start));
        Assert.Equal(PrayerStatus.Current, StatusEvaluator.Evaluate(Prayer.Asr, null, false, W, W.Asr.End.AddTicks(-1)));
        Assert.Equal(PrayerStatus.Missed, StatusEvaluator.Evaluate(Prayer.Asr, null, false, W, W.Asr.End));
    }

    [Fact]
    public void After_midnight_an_unrecorded_Isha_is_missed()
    {
        Assert.Equal(PrayerStatus.Missed, StatusEvaluator.Evaluate(Prayer.Isha, null, false, W, W.AfterMidnight.Start.AddMinutes(30)));
    }

    [Theory]
    [InlineData(PrayerStatus.Upcoming)]
    [InlineData(PrayerStatus.Current)]
    [InlineData(PrayerStatus.Missed)]
    [InlineData(PrayerStatus.Excused)]
    public void Only_on_time_or_qaza_can_be_a_record(PrayerStatus bad)
    {
        Assert.Throws<ArgumentException>(() => StatusEvaluator.Evaluate(Prayer.Asr, bad, false, W, InAsr));
    }
}
