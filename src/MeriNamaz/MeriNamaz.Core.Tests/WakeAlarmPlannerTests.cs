using System.Globalization;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;

namespace MeriNamaz.Core.Tests;

/// <summary>SLP-6: when the Fajr wake alarm rings, snoozes and stays silent (decision 20, Usama's answers 11 Dec).</summary>
public class WakeAlarmPlannerTests
{
    private static readonly Profile Man = new("احمد", Gender.Male, new DateOnly(2026, 1, 1));
    private static readonly Profile Woman = new("فاطمہ", Gender.Female, new DateOnly(2026, 1, 1));
    private static readonly NotificationSettings On = NotificationSettings.Default with { WakeAlarm = true };
    private static readonly DateOnly Dec11 = new(2026, 12, 11);
    private static readonly DayWindows W11 = DayWindows.For(Dec11);
    private static readonly DayWindows W12 = DayWindows.For(Dec11.AddDays(1));

    private static DateTimeOffset At(DateOnly day, string hhmm) => PakistanTime.At(day, TimeOnly.Parse(hhmm, CultureInfo.InvariantCulture));

    [Fact]
    public void Off_by_default()
    {
        Assert.False(NotificationSettings.Default.WakeAlarm);
        Assert.Null(WakeAlarmPlanner.Plan(At(Dec11, "21:00"), Man, NotificationSettings.Default, _ => false));
        Assert.Null(WakeAlarmPlanner.Plan(At(Dec11, "21:00"), null, On, _ => false));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(45)]
    public void In_the_evening_it_rings_at_the_next_Fajr_plus_the_offset(int offset)
    {
        var ring = WakeAlarmPlanner.Plan(At(Dec11, "21:00"), Man, On with { WakeOffsetMinutes = offset }, _ => false)!;

        Assert.Equal(W12.Fajr.Start.AddMinutes(offset), ring.At);
        Assert.Equal(W12.Day.Date, ring.PrayerDay);
        Assert.Equal(W12.Fajr, ring.Fajr);
    }

    [Fact]
    public void After_midnight_it_is_the_same_coming_Fajr()
    {
        Assert.Equal(W12.Fajr.Start.AddMinutes(15), WakeAlarmPlanner.Plan(At(Dec11.AddDays(1), "02:00"), Man, On, _ => false)!.At);
    }

    [Fact]
    public void Between_Fajr_start_and_the_wake_time_it_is_this_mornings_after_it_tomorrows()
    {
        var justAfterFajr = W11.Fajr.Start.AddMinutes(5);
        Assert.Equal(W11.Fajr.Start.AddMinutes(15), WakeAlarmPlanner.Plan(justAfterFajr, Man, On, _ => false)!.At);
        Assert.Equal(W12.Fajr.Start.AddMinutes(15), WakeAlarmPlanner.Plan(W11.Fajr.Start.AddMinutes(15), Man, On, _ => false)!.At);
    }

    [Fact]
    public void A_silent_day_books_the_next_one()
    {
        var ring = WakeAlarmPlanner.Plan(At(Dec11, "21:00"), Woman, On, d => d == W12.Day.Date)!;

        Assert.Equal(Dec11.AddDays(2), ring.PrayerDay);
    }

    [Fact]
    public void Silent_on_a_womans_excused_day_once_Fajr_is_recorded_or_with_the_switch_off()
    {
        var at = W12.Fajr.Start.AddMinutes(15);

        Assert.True(WakeAlarmPlanner.ShouldRing(W12.Day.Date, W12.Fajr, Woman, On, isExcused: false, fajrRecorded: false, at));
        Assert.False(WakeAlarmPlanner.ShouldRing(W12.Day.Date, W12.Fajr, Woman, On, isExcused: true, fajrRecorded: false, at));
        Assert.True(WakeAlarmPlanner.ShouldRing(W12.Day.Date, W12.Fajr, Man, On, isExcused: true, fajrRecorded: false, at));
        Assert.False(WakeAlarmPlanner.ShouldRing(W12.Day.Date, W12.Fajr, Man, On, false, fajrRecorded: true, at));
        Assert.False(WakeAlarmPlanner.ShouldRing(W12.Day.Date, W12.Fajr, Man, On with { WakeAlarm = false }, false, false, at));
        Assert.False(WakeAlarmPlanner.ShouldRing(W12.Day.Date, W12.Fajr, null, On, false, false, at));
    }

    [Fact]
    public void Never_rings_after_Fajrs_window_ends()
    {
        Assert.False(WakeAlarmPlanner.ShouldRing(W12.Day.Date, W12.Fajr, Man, On, false, false, W12.Fajr.End));
        Assert.True(WakeAlarmPlanner.ShouldRing(W12.Day.Date, W12.Fajr, Man, On, false, false, W12.Fajr.End.AddMinutes(-1)));
    }

    [Fact]
    public void Snooze_is_5_minutes_and_never_past_the_window()
    {
        Assert.Equal(TimeSpan.FromMinutes(5), WakeAlarmPlanner.Snooze);
        Assert.Equal(TimeSpan.FromMinutes(10), WakeAlarmPlanner.RingFor);
        var at = W12.Fajr.Start.AddMinutes(15);
        Assert.Equal(at.AddMinutes(5), WakeAlarmPlanner.SnoozeUntil(W12.Fajr, at));
        Assert.Equal(W12.Fajr.End.AddMinutes(-1), WakeAlarmPlanner.SnoozeUntil(W12.Fajr, W12.Fajr.End.AddMinutes(-6)));
        Assert.Null(WakeAlarmPlanner.SnoozeUntil(W12.Fajr, W12.Fajr.End.AddMinutes(-5)));
    }

    [Fact]
    public void Across_a_year_the_alarm_is_inside_Fajrs_window()
    {
        for (var day = new DateOnly(2026, 1, 1); day.Year == 2026; day = day.AddDays(1))
        {
            foreach (var offset in NotificationSettings.WakeOffsetChoices)
            {
                var ring = WakeAlarmPlanner.NextWake(DayWindows.For(day).Isha.Start, On with { WakeOffsetMinutes = offset });
                Assert.True(ring.Fajr.Contains(ring.At), $"{day} +{offset}: {ring.At} outside Fajr");
            }
        }
    }
}
