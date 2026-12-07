using MeriNamaz.Core.Engine;

namespace MeriNamaz.Core.Tests;

/// <summary>CORE-9: recording and undo rules on 28 Nov 2026 (Zuhr 11:55, Asr 2:45, Maghrib 5:04, Isha 6:29, Fajr next day 5:19).</summary>
public class RecordingPolicyTests
{
    private static readonly DateOnly Day = new(2026, 11, 28);
    private static readonly DayWindows W = DayWindows.For(Day);

    private static DateTimeOffset At(int hh, int mm, int dayOffset = 0) => PakistanTime.At(Day.AddDays(dayOffset), new TimeOnly(hh, mm));

    [Fact]
    public void A_tap_inside_the_window_records_on_time()
    {
        Assert.Equal(TapOutcome.RecordOnTime, RecordingPolicy.OnTap(Prayer.Asr, null, false, W, At(15, 30)));
    }

    [Fact]
    public void A_tap_on_Zuhr_at_8pm_asks_on_time_or_qaza()
    {
        Assert.Equal(TapOutcome.AskOnTimeOrQaza, RecordingPolicy.OnTap(Prayer.Zuhr, null, false, W, At(20, 0)));
    }

    [Fact]
    public void A_tap_on_Isha_at_half_past_midnight_asks_because_it_is_still_the_previous_day()
    {
        Assert.Equal(TapOutcome.AskOnTimeOrQaza, RecordingPolicy.OnTap(Prayer.Isha, null, false, W, At(0, 30, dayOffset: 1)));
    }

    [Fact]
    public void After_Fajr_yesterday_can_no_longer_be_recorded()
    {
        Assert.Equal(TapOutcome.NotAllowed, RecordingPolicy.OnTap(Prayer.Zuhr, null, false, W, At(5, 30, dayOffset: 1)));
        Assert.Equal(TapOutcome.NotAllowed, RecordingPolicy.OnTap(Prayer.Isha, null, false, W, W.Day.End));
        Assert.Equal(TapOutcome.AskOnTimeOrQaza, RecordingPolicy.OnTap(Prayer.Isha, null, false, W, W.Day.End.AddTicks(-1)));
    }

    [Fact]
    public void A_tap_on_Maghrib_before_sunset_is_not_allowed()
    {
        Assert.Equal(TapOutcome.NotAllowed, RecordingPolicy.OnTap(Prayer.Maghrib, null, false, W, At(16, 0)));
    }

    [Theory]
    [InlineData(PrayerStatus.OnTime)]
    [InlineData(PrayerStatus.Qaza)]
    public void An_already_recorded_prayer_is_not_recorded_again(PrayerStatus recorded)
    {
        Assert.Equal(TapOutcome.NotAllowed, RecordingPolicy.OnTap(Prayer.Zuhr, recorded, false, W, At(20, 0)));
    }

    [Fact]
    public void Nothing_is_recorded_on_an_excused_day()
    {
        Assert.Equal(TapOutcome.NotAllowed, RecordingPolicy.OnTap(Prayer.Asr, null, true, W, At(15, 30)));
        Assert.False(RecordingPolicy.CanUndo(PrayerStatus.OnTime, true, W, At(15, 30)));
    }

    [Fact]
    public void Undo_of_the_current_prayer_returns_it_to_current_and_an_earlier_one_to_missed()
    {
        var now = At(15, 30);

        Assert.True(RecordingPolicy.CanUndo(PrayerStatus.OnTime, false, W, now));
        Assert.Equal(PrayerStatus.Current, RecordingPolicy.AfterUndo(Prayer.Asr, W, now));
        Assert.Equal(PrayerStatus.Missed, RecordingPolicy.AfterUndo(Prayer.Zuhr, W, now));
    }

    [Fact]
    public void Undo_works_until_the_next_Fajr_and_not_after()
    {
        Assert.True(RecordingPolicy.CanUndo(PrayerStatus.Qaza, false, W, At(0, 30, dayOffset: 1)));
        Assert.False(RecordingPolicy.CanUndo(PrayerStatus.Qaza, false, W, W.Day.End));
        Assert.False(RecordingPolicy.CanUndo(null, false, W, At(15, 30)));
    }

    [Theory]
    [InlineData(Prayer.Fajr, PrayerStatus.OnTime, RowAction.Undo)]
    [InlineData(Prayer.Zuhr, null, RowAction.RecordLate)]
    [InlineData(Prayer.Asr, null, RowAction.Record)]
    [InlineData(Prayer.Maghrib, null, RowAction.None)]
    public void Row_actions_follow_the_same_rules(Prayer prayer, PrayerStatus? recorded, RowAction expected)
    {
        Assert.Equal(expected, RecordingPolicy.RowActionFor(prayer, recorded, false, W, At(15, 30)));
    }

    [Fact]
    public void A_past_day_has_no_row_actions()
    {
        var tomorrow = At(15, 30, dayOffset: 1);

        Assert.All(Enum.GetValues<Prayer>(), p =>
        {
            Assert.Equal(RowAction.None, RecordingPolicy.RowActionFor(p, null, false, W, tomorrow));
            Assert.Equal(RowAction.None, RecordingPolicy.RowActionFor(p, PrayerStatus.OnTime, false, W, tomorrow));
        });
    }
}
