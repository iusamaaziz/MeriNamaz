using MeriNamaz.Core.Places;

namespace MeriNamaz.Core.Tests;

/// <summary>
/// The behaviour every <see cref="IDayService"/> must have, whatever its prayer times. The tests
/// find the windows from the service's own rows, so the same tests run against UI-2's fake
/// (<see cref="FakeDayServiceContractTests"/>) and, from DATA-3, the real DayService.
/// </summary>
public abstract class DayServiceContractTests
{
    /// <summary>A day on which every test starts, at noon in Okara (Pakistan time).</summary>
    protected static readonly DateOnly StartDay = new(2026, 11, 28);

    private readonly FakeClock _clock = new(PakistanTime.At(StartDay, new TimeOnly(12, 0)));
    private readonly IDayService _service;
    private int _changes;

    protected DayServiceContractTests()
    {
        _service = Create(_clock);
        _service.Changed += (_, _) => _changes++;
    }

    /// <summary>A service with no profile and no records, whose "now" is <paramref name="clock"/>.</summary>
    protected abstract IDayService Create(FakeClock clock);

    private TimeWindow Window(Prayer prayer) => _service.GetToday().Rows[(int)prayer].Window;
    private PrayerRow Row(Prayer prayer) => _service.GetToday().Rows[(int)prayer];
    private void At(DateTimeOffset instant) => _clock.Set(instant);
    private void Inside(Prayer prayer) => At(Window(prayer).Start.AddMinutes(1));
    private void After(Prayer prayer) => At(Window(prayer).End.AddMinutes(1));
    private void Onboard(Gender gender = Gender.Male) => _service.SaveProfile("احمد", gender);

    // ---- City (M12) ----

    [Fact]
    public void The_city_is_Okara_until_one_is_picked()
    {
        Assert.Equal("okara", _service.GetLocation().PlaceId);
        Assert.Equal("اوکاڑہ", _service.GetToday().PlaceName);
    }

    [Fact]
    public void SetLocation_changes_the_city_from_today_and_raises_Changed()
    {
        Onboard();
        _changes = 0;

        Assert.True(_service.SetLocation(PlaceCatalog.Find("lahore")!));

        Assert.Equal("lahore", _service.GetLocation().PlaceId);
        Assert.Equal(_service.GetToday().Date, _service.GetLocation().EffectiveFrom);
        Assert.Equal("لاہور", _service.GetToday().PlaceName);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void SetLocation_to_the_same_city_changes_nothing()
    {
        _service.SetLocation(PlaceCatalog.Find("multan")!);
        _changes = 0;

        Assert.False(_service.SetLocation(PlaceCatalog.Find("multan")!));
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void The_city_can_be_set_before_onboarding()
    {
        Assert.True(_service.SetLocation(PlaceCatalog.Find("sahiwal")!));
        Onboard();

        Assert.Equal("ساہیوال", _service.GetToday().PlaceName);
    }

    [Fact]
    public void A_past_day_keeps_the_city_it_had()
    {
        Onboard();
        _clock.Advance(TimeSpan.FromDays(2));
        _service.SetLocation(PlaceCatalog.Find("rawalpindi")!);

        Assert.Equal("راولپنڈی", _service.GetToday().PlaceName);
        Assert.Equal("اوکاڑہ", _service.GetDay(StartDay).PlaceName);
    }

    // ---- Profile ----

    [Fact]
    public void Starts_without_a_profile()
    {
        Assert.Null(_service.GetProfile());
        Assert.Null(_service.GetToday().Name);
    }

    [Fact]
    public void SaveProfile_trims_the_name_fixes_the_first_day_and_raises_Changed()
    {
        var profile = _service.SaveProfile("  احمد ", Gender.Male);

        Assert.Equal(new Profile("احمد", Gender.Male, StartDay), profile);
        Assert.Equal(profile, _service.GetProfile());
        Assert.Equal("احمد", _service.GetToday().Name);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void SaveProfile_can_change_the_name_but_not_the_gender()
    {
        Onboard(Gender.Female);
        _clock.Advance(TimeSpan.FromDays(3));

        var renamed = _service.SaveProfile("عائشہ", Gender.Female);

        Assert.Equal(new Profile("عائشہ", Gender.Female, StartDay), renamed);
        Assert.Throws<InvalidOperationException>(() => _service.SaveProfile("عائشہ", Gender.Male));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ایک بہت ہی لمبا نام جو تیس حروف سے زیادہ ہے")]
    public void SaveProfile_refuses_a_bad_name(string name)
    {
        Assert.Throws<ArgumentException>(() => _service.SaveProfile(name, Gender.Male));
        Assert.Null(_service.GetProfile());
        Assert.Equal(0, _changes);
    }

    // ---- The day's shape ----

    [Fact]
    public void Today_has_five_rows_in_order_and_windows_that_follow_each_other()
    {
        Onboard();
        var view = _service.GetToday();

        Assert.Equal(Enum.GetValues<Prayer>(), view.Rows.Select(r => r.Prayer));
        Assert.Equal(Enum.GetValues<Prayer>(), view.Progress.Nodes.Select(n => n.Prayer));
        for (var i = 1; i < 5; i++)
            Assert.True(view.Rows[i].Window.Start >= view.Rows[i - 1].Window.End);
        Assert.Equal(view.Rows[(int)Prayer.Zuhr].Window.End, view.Rows[(int)Prayer.Asr].Window.Start);
        Assert.Equal(view.Rows[(int)Prayer.Asr].Window.End, view.Rows[(int)Prayer.Maghrib].Window.Start);
    }

    [Fact]
    public void Today_is_editable_today_and_points_to_the_next_change()
    {
        Onboard();
        Inside(Prayer.Asr);
        var view = _service.GetToday();

        Assert.Equal(StartDay, view.Date);
        Assert.True(view.IsToday);
        Assert.True(view.IsEditable);
        Assert.False(view.IsExcused);
        Assert.False(view.CanGoBack);
        Assert.False(view.CanGoForward);
        Assert.Equal(_clock.UtcNow, view.AsOf);
        Assert.NotNull(view.NextRefreshAt);
        Assert.True(view.NextRefreshAt > view.AsOf);
        Assert.True(view.NextRefreshAt <= Window(Prayer.Asr).End);
    }

    // ---- Statuses and moments through the day ----

    [Fact]
    public void Inside_a_window_the_prayer_is_current_earlier_ones_missed_later_ones_upcoming()
    {
        Onboard();
        Inside(Prayer.Asr);
        var view = _service.GetToday();

        Assert.Equal(
            [PrayerStatus.Missed, PrayerStatus.Missed, PrayerStatus.Current, PrayerStatus.Upcoming, PrayerStatus.Upcoming],
            view.Rows.Select(r => r.Status));
        Assert.Equal(
            [RowAction.RecordLate, RowAction.RecordLate, RowAction.Record, RowAction.None, RowAction.None],
            view.Rows.Select(r => r.Action));
        Assert.Equal(Prayer.Asr, view.CurrentRow?.Prayer);
        Assert.Equal(Prayer.Asr, view.Progress.FillsTo);
        Assert.Equal([false, false, true, false, false], view.Progress.Nodes.Select(n => n.IsCurrent));

        var moment = Assert.IsType<Moment.InWindow>(view.Moment);
        Assert.Equal(Prayer.Asr, moment.Prayer);
        Assert.Equal(Window(Prayer.Asr), moment.Window);
        Assert.Equal(Window(Prayer.Asr).End - _clock.UtcNow, moment.EndsIn);
        Assert.False(moment.MakroohBadge);
    }

    [Fact]
    public void The_last_15_minutes_of_Asr_are_still_Asr_with_the_makrooh_badge()
    {
        Onboard();
        var asrEnd = Window(Prayer.Asr).End;

        At(asrEnd.AddMinutes(-15).AddSeconds(-1));
        Assert.False(Assert.IsType<Moment.InWindow>(_service.GetToday().Moment).MakroohBadge);

        At(asrEnd.AddMinutes(-15));
        var moment = Assert.IsType<Moment.InWindow>(_service.GetToday().Moment);
        Assert.Equal(Prayer.Asr, moment.Prayer);
        Assert.True(moment.MakroohBadge);
        Assert.Equal(PrayerStatus.Current, Row(Prayer.Asr).Status);
    }

    [Fact]
    public void After_sunrise_comes_the_sunrise_makrooh_period_then_the_gap_then_zawal()
    {
        Onboard();
        var sunrise = Window(Prayer.Fajr).End;
        var zuhr = Window(Prayer.Zuhr).Start;

        At(sunrise.AddMinutes(5));
        var sunrisePeriod = Assert.IsType<Moment.Makrooh>(_service.GetToday().Moment);
        Assert.Equal(MakroohKind.Sunrise, sunrisePeriod.Kind);
        Assert.Equal(TimeSpan.FromMinutes(10), sunrisePeriod.EndsIn);
        Assert.Null(_service.GetToday().CurrentRow);
        Assert.Equal(PrayerStatus.Missed, Row(Prayer.Fajr).Status);

        At(sunrise.AddMinutes(15));
        var gap = Assert.IsType<Moment.Gap>(_service.GetToday().Moment);
        Assert.Equal(Prayer.Zuhr, gap.Next);
        Assert.Equal(zuhr - _clock.UtcNow, gap.StartsIn);
        Assert.Equal(Prayer.Fajr, _service.GetToday().Progress.FillsTo);

        At(zuhr.AddMinutes(-15));
        var zawal = Assert.IsType<Moment.Makrooh>(_service.GetToday().Moment);
        Assert.Equal(MakroohKind.Zawal, zawal.Kind);
        Assert.Equal(TimeSpan.FromMinutes(15), zawal.EndsIn);

        At(zuhr);
        Assert.Equal(Prayer.Zuhr, Assert.IsType<Moment.InWindow>(_service.GetToday().Moment).Prayer);
    }

    [Fact]
    public void After_Islamic_midnight_it_is_still_the_same_prayer_day_with_Isha_in_focus()
    {
        Onboard();
        var isha = Window(Prayer.Isha);

        At(isha.End.AddMinutes(30));
        var view = _service.GetToday();

        Assert.Equal(StartDay, view.Date);
        var moment = Assert.IsType<Moment.AfterMidnight>(view.Moment);
        Assert.Equal(isha, moment.IshaWindow);
        Assert.Equal(PrayerStatus.Missed, view.Rows[(int)Prayer.Isha].Status);
        Assert.Equal(RowAction.RecordLate, view.Rows[(int)Prayer.Isha].Action);
        Assert.Equal(Prayer.Isha, view.CurrentRow?.Prayer);
        Assert.Equal(Prayer.Isha, view.Progress.FillsTo);

        Assert.Equal(RecordResult.NeedsOnTimeOrQazaAnswer, _service.Record(Prayer.Isha));
        Assert.Equal(RecordResult.RecordedQaza, _service.Record(Prayer.Isha, LateAnswer.Qaza));
        Assert.Equal(PrayerStatus.Qaza, Row(Prayer.Isha).Status);
    }

    [Fact]
    public void At_Fajr_a_new_day_starts_and_the_old_one_is_view_only()
    {
        Onboard();
        Inside(Prayer.Asr);
        _service.Record(Prayer.Asr);
        var nextFajr = _service.GetToday().Rows[0].Window.Start.AddDays(1);

        At(nextFajr.AddSeconds(-1));
        Assert.Equal(StartDay, _service.GetToday().Date);

        At(nextFajr.AddMinutes(30));
        var today = _service.GetToday();
        Assert.Equal(StartDay.AddDays(1), today.Date);
        Assert.Equal(PrayerStatus.Current, today.Rows[(int)Prayer.Fajr].Status);
        Assert.All(today.Rows.Skip(1), r => Assert.Equal(PrayerStatus.Upcoming, r.Status));
        Assert.True(today.CanGoBack);

        var yesterday = _service.GetDay(StartDay);
        Assert.False(yesterday.IsToday);
        Assert.False(yesterday.IsEditable);
        Assert.True(yesterday.CanGoForward);
        Assert.False(yesterday.CanGoBack);
        Assert.Null(yesterday.Moment);
        Assert.Null(yesterday.NextRefreshAt);
        Assert.Equal(PrayerStatus.OnTime, yesterday.Rows[(int)Prayer.Asr].Status);
        Assert.Equal(PrayerStatus.Missed, yesterday.Rows[(int)Prayer.Isha].Status);
        Assert.All(yesterday.Rows, r => Assert.Equal(RowAction.None, r.Action));
        Assert.All(yesterday.Rows, r => Assert.False(r.IsCurrent));
        Assert.Equal(Prayer.Isha, yesterday.Progress.FillsTo);
        Assert.Equal(1, yesterday.OnTimeCount);
    }

    [Fact]
    public void GetDay_refuses_days_after_today_and_before_the_first_day()
    {
        Onboard();

        Assert.Equal(_service.GetToday() with { AsOf = default }, _service.GetDay(StartDay) with { AsOf = default }, new DayViewComparer());
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.GetDay(StartDay.AddDays(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.GetDay(StartDay.AddDays(-1)));
    }

    // ---- Recording and undo ----

    [Fact]
    public void A_tap_inside_the_window_records_on_time_with_no_question()
    {
        Onboard();
        Inside(Prayer.Asr);
        _changes = 0;

        Assert.Equal(RecordResult.RecordedOnTime, _service.Record(Prayer.Asr));

        Assert.Equal(PrayerStatus.OnTime, Row(Prayer.Asr).Status);
        Assert.Equal(RowAction.Undo, Row(Prayer.Asr).Action);
        Assert.True(Row(Prayer.Asr).IsCurrent);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void An_answer_given_inside_the_window_is_ignored()
    {
        Onboard();
        Inside(Prayer.Asr);

        Assert.Equal(RecordResult.RecordedOnTime, _service.Record(Prayer.Asr, LateAnswer.Qaza));
        Assert.Equal(PrayerStatus.OnTime, Row(Prayer.Asr).Status);
    }

    [Fact]
    public void A_missed_prayer_needs_an_answer_before_anything_is_saved()
    {
        Onboard();
        After(Prayer.Zuhr);
        _changes = 0;

        Assert.Equal(RecordResult.NeedsOnTimeOrQazaAnswer, _service.Record(Prayer.Zuhr));
        Assert.Equal(PrayerStatus.Missed, Row(Prayer.Zuhr).Status);
        Assert.Equal(0, _changes);

        Assert.Equal(RecordResult.RecordedQaza, _service.Record(Prayer.Zuhr, LateAnswer.Qaza));
        Assert.Equal(PrayerStatus.Qaza, Row(Prayer.Zuhr).Status);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void A_missed_prayer_answered_on_time_turns_green()
    {
        Onboard();
        After(Prayer.Zuhr);

        Assert.Equal(RecordResult.RecordedOnTime, _service.Record(Prayer.Zuhr, LateAnswer.OnTime));
        Assert.Equal(PrayerStatus.OnTime, Row(Prayer.Zuhr).Status);
    }

    [Fact]
    public void Upcoming_or_already_recorded_prayers_cannot_be_recorded()
    {
        Onboard();
        Inside(Prayer.Asr);
        _service.Record(Prayer.Asr);
        _changes = 0;

        Assert.Equal(RecordResult.NotAllowed, _service.Record(Prayer.Maghrib));
        Assert.Equal(RecordResult.NotAllowed, _service.Record(Prayer.Maghrib, LateAnswer.OnTime));
        Assert.Equal(RecordResult.NotAllowed, _service.Record(Prayer.Asr));
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void Nothing_can_be_recorded_before_onboarding()
    {
        Inside(Prayer.Asr);

        Assert.Equal(RecordResult.NotAllowed, _service.Record(Prayer.Asr));
        Assert.False(_service.GetToday().IsEditable);
        Assert.All(_service.GetToday().Rows, r => Assert.Equal(RowAction.None, r.Action));
    }

    [Fact]
    public void Undo_returns_the_current_prayer_to_current_and_an_earlier_one_to_missed()
    {
        Onboard();
        After(Prayer.Zuhr);
        _service.Record(Prayer.Zuhr, LateAnswer.OnTime);
        Inside(Prayer.Asr);
        _service.Record(Prayer.Asr);
        _changes = 0;

        Assert.True(_service.Undo(Prayer.Asr));
        Assert.Equal(PrayerStatus.Current, Row(Prayer.Asr).Status);
        Assert.Equal(RowAction.Record, Row(Prayer.Asr).Action);

        Assert.True(_service.Undo(Prayer.Zuhr));
        Assert.Equal(PrayerStatus.Missed, Row(Prayer.Zuhr).Status);
        Assert.Equal(RowAction.RecordLate, Row(Prayer.Zuhr).Action);
        Assert.Equal(2, _changes);
    }

    [Fact]
    public void Undo_of_an_unrecorded_prayer_does_nothing()
    {
        Onboard();
        Inside(Prayer.Asr);
        _changes = 0;

        Assert.False(_service.Undo(Prayer.Asr));
        Assert.False(_service.Undo(Prayer.Isha));
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void A_record_stays_on_its_own_prayer_day()
    {
        Onboard();
        Inside(Prayer.Fajr);
        _service.Record(Prayer.Fajr);

        At(Window(Prayer.Fajr).Start.AddDays(1).AddMinutes(1));

        Assert.Equal(PrayerStatus.Current, Row(Prayer.Fajr).Status);
        Assert.Equal(PrayerStatus.OnTime, _service.GetDay(StartDay).Rows[(int)Prayer.Fajr].Status);
        Assert.False(_service.Undo(Prayer.Fajr));
    }

    // ---- Excused days ----

    [Fact]
    public void An_excused_day_is_grey_and_read_only_and_can_be_removed()
    {
        Onboard(Gender.Female);
        Inside(Prayer.Asr);
        _service.Record(Prayer.Asr);
        _changes = 0;

        Assert.True(_service.SetExcused(true));
        var view = _service.GetToday();
        Assert.True(view.IsExcused);
        Assert.False(view.IsEditable);
        Assert.All(view.Rows, r => Assert.Equal(PrayerStatus.Excused, r.Status));
        Assert.All(view.Rows, r => Assert.Equal(RowAction.None, r.Action));
        Assert.All(view.Progress.Nodes, n => Assert.Equal(PrayerStatus.Excused, n.Status));
        Assert.All(view.Progress.Nodes, n => Assert.False(n.IsCurrent));
        Assert.Equal(Prayer.Fajr, view.Progress.FillsTo);
        Assert.IsType<Moment.InWindow>(view.Moment);
        Assert.Equal(RecordResult.NotAllowed, _service.Record(Prayer.Zuhr, LateAnswer.OnTime));
        Assert.False(_service.Undo(Prayer.Asr));
        Assert.False(_service.SetExcused(true));

        Assert.True(_service.SetExcused(false));
        Assert.Equal(PrayerStatus.OnTime, Row(Prayer.Asr).Status);
        Assert.Equal(2, _changes);
    }

    [Fact]
    public void Men_cannot_mark_an_excused_day()
    {
        Onboard(Gender.Male);
        _changes = 0;

        Assert.False(_service.SetExcused(true));
        Assert.False(_service.GetToday().IsExcused);
        Assert.Equal(0, _changes);
    }

    /// <summary>Compares two views by value, including their lists.</summary>
    private sealed class DayViewComparer : IEqualityComparer<DayView>
    {
        public bool Equals(DayView? x, DayView? y) =>
            x is not null && y is not null
            && x with { Rows = [], Progress = x.Progress with { Nodes = [] } } == y with { Rows = [], Progress = y.Progress with { Nodes = [] } }
            && x.Rows.SequenceEqual(y.Rows)
            && x.Progress.Nodes.SequenceEqual(y.Progress.Nodes);

        public int GetHashCode(DayView obj) => obj.Date.GetHashCode();
    }
}

public sealed class FakeDayServiceContractTests : DayServiceContractTests
{
    protected override IDayService Create(FakeClock clock) => new FakeDayService(clock);
}
