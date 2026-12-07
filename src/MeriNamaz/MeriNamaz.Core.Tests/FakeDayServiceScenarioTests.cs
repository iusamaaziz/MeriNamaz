namespace MeriNamaz.Core.Tests;

/// <summary>
/// Each UI-2 scenario puts the fake into the state its name promises, matching the artboards'
/// sample texts where there is one.
/// </summary>
public class FakeDayServiceScenarioTests
{
    private const PrayerStatus U = PrayerStatus.Upcoming, C = PrayerStatus.Current, G = PrayerStatus.OnTime,
        Y = PrayerStatus.Qaza, R = PrayerStatus.Missed, X = PrayerStatus.Excused;

    private readonly FakeClock _source = new(new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeDayService _service;

    public FakeDayServiceScenarioTests() => _service = new FakeDayService(_source);

    private DayView Load(string scenario)
    {
        _service.LoadScenario(scenario);
        return _service.GetToday();
    }

    [Fact]
    public void Asr_current_matches_the_main_artboard()
    {
        var view = Load("asr-current");

        Assert.Equal("احمد", view.Name);
        Assert.Equal("ہفتہ، 28 نومبر", view.DateText);
        Assert.Equal([G, R, C, U, U], view.Rows.Select(r => r.Status));
        var moment = Assert.IsType<Moment.InWindow>(view.Moment);
        Assert.Equal(Prayer.Asr, moment.Prayer);
        Assert.Equal("⁦2:45 – 5:03⁩", moment.Window.Text);
        Assert.Equal("1 گھنٹہ 12 منٹ", moment.CountdownText);
        Assert.False(moment.MakroohBadge);
        Assert.Equal(Prayer.Asr, view.Progress.FillsTo);
    }

    [Fact]
    public void Asr_makrooh_has_the_badge_and_9_minutes()
    {
        var moment = Assert.IsType<Moment.InWindow>(Load("asr-makrooh").Moment);

        Assert.True(moment.MakroohBadge);
        Assert.Equal("9 منٹ", moment.CountdownText);
    }

    [Theory]
    [InlineData("sunrise-makrooh", MakroohKind.Sunrise, "10 منٹ")]
    [InlineData("zawal-makrooh", MakroohKind.Zawal, "8 منٹ")]
    public void Sunrise_and_zawal_makrooh(string scenario, MakroohKind kind, string countdown)
    {
        var view = Load(scenario);

        var moment = Assert.IsType<Moment.Makrooh>(view.Moment);
        Assert.Equal(kind, moment.Kind);
        Assert.Equal(countdown, moment.CountdownText);
        Assert.Equal([G, U, U, U, U], view.Rows.Select(r => r.Status));
        Assert.Null(view.CurrentRow);
    }

    [Fact]
    public void Gap_matches_the_widget_artboard()
    {
        var view = Load("gap");

        var moment = Assert.IsType<Moment.Gap>(view.Moment);
        Assert.Equal(Prayer.Zuhr, moment.Next);
        Assert.Equal("⁦11:58 – 2:45⁩", moment.NextWindow.Text);
        Assert.Equal("3 گھنٹے 20 منٹ", moment.CountdownText);
        Assert.Equal([G, U, U, U, U], view.Rows.Select(r => r.Status));
        Assert.Equal(Prayer.Fajr, view.Progress.FillsTo);
    }

    [Fact]
    public void After_midnight_shows_the_previous_day_with_Isha_red()
    {
        var view = Load("after-midnight");

        Assert.Equal(FakeDayService.SampleDay, view.Date);
        Assert.Equal([G, Y, G, G, R], view.Rows.Select(r => r.Status));
        Assert.Equal(RowAction.RecordLate, view.Rows[4].Action);
        var moment = Assert.IsType<Moment.AfterMidnight>(view.Moment);
        Assert.Equal("4 گھنٹے 42 منٹ", moment.CountdownText); // 00:30 to Fajr at 5:12
        Assert.Equal(Prayer.Isha, view.Progress.FillsTo);
    }

    [Fact]
    public void Isha_recorded_after_midnight()
    {
        var view = Load("isha-recorded");

        Assert.IsType<Moment.AfterMidnight>(view.Moment);
        Assert.Equal([G, Y, G, G, G], view.Rows.Select(r => r.Status));
        Assert.Equal(RowAction.Undo, view.Rows[4].Action);
    }

    [Fact]
    public void All_done()
    {
        var view = Load("all-done");

        Assert.Equal([G, Y, G, G, G], view.Rows.Select(r => r.Status));
        Assert.Equal(Prayer.Isha, Assert.IsType<Moment.InWindow>(view.Moment).Prayer);
        Assert.All(view.Rows, r => Assert.Equal(RowAction.Undo, r.Action));
    }

    [Fact]
    public void Excused_matches_the_excused_artboard()
    {
        var view = Load("excused");

        Assert.Equal("عائشہ", view.Name);
        Assert.True(view.IsExcused);
        Assert.Equal([X, X, X, X, X], view.Rows.Select(r => r.Status));
        Assert.Equal("1 گھنٹہ 12 منٹ", view.Moment?.CountdownText);
        Assert.Equal(Prayer.Fajr, view.Progress.FillsTo);
    }

    [Fact]
    public void Week_has_seven_past_days_back_to_the_first_day()
    {
        var today = Load("week");
        var first = FakeDayService.SampleDay.AddDays(-7);

        Assert.True(today.CanGoBack);
        Assert.Equal(first, _service.GetProfile()?.FirstDay);
        Assert.False(_service.GetDay(first).CanGoBack);
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.GetDay(first.AddDays(-1)));

        int[] onTime = [5, 3, 3, 1, 0, 4, 5];
        for (var i = 0; i < 7; i++)
        {
            var day = _service.GetDay(first.AddDays(i));
            Assert.False(day.IsEditable);
            Assert.Equal(onTime[i], day.OnTimeCount);
        }

        Assert.False(_service.GetDay(first.AddDays(3)).IsExcused);
        _service.LoadScenario("female");
        var excused = _service.GetDay(first.AddDays(3));
        Assert.True(excused.IsExcused);
        Assert.Equal([X, X, X, X, X], excused.Rows.Select(r => r.Status));
    }

    [Fact]
    public void A_debug_excused_day_shows_for_a_woman_only()
    {
        Load("asr-current");
        var changes = 0;
        _service.Changed += (_, _) => changes++;

        _service.SetExcusedDay(null, true);
        Assert.False(_service.GetToday().IsExcused);   // a man's profile: no effect

        _service.LoadScenario("female");
        Assert.True(_service.GetToday().IsExcused);

        _service.SetExcusedDay(null, false);
        Assert.False(_service.GetToday().IsExcused);
        Assert.Equal(3, changes);
    }

    [Fact]
    public void No_profile()
    {
        var view = Load("no-profile");

        Assert.Null(_service.GetProfile());
        Assert.Null(view.Name);
        Assert.False(view.IsEditable);
    }

    [Fact]
    public void Male_and_female_switch_only_the_profile()
    {
        Load("asr-current");
        var asOf = _service.Clock.UtcNow;

        _service.LoadScenario("female");
        Assert.Equal(new Profile("عائشہ", Gender.Female, FakeDayService.SampleDay), _service.GetProfile());
        Assert.Equal([G, R, C, U, U], _service.GetToday().Rows.Select(r => r.Status));
        Assert.Equal(asOf, _service.Clock.UtcNow);

        _service.LoadScenario("male");
        Assert.Equal(Gender.Male, _service.GetProfile()?.Gender);
    }

    [Fact]
    public void Every_named_scenario_loads_and_raises_Changed()
    {
        var changes = 0;
        _service.Changed += (_, _) => changes++;

        foreach (var name in FakeDayService.ScenarioNames)
        {
            _service.LoadScenario(name);
            _ = _service.GetToday();
        }

        Assert.Equal(FakeDayService.ScenarioNames.Count, changes);
        Assert.Throws<ArgumentException>(() => _service.LoadScenario("no-such-scenario"));
    }

    [Fact]
    public void The_scenario_clock_keeps_running()
    {
        Load("asr-current");

        _source.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal("1 گھنٹہ 11 منٹ", _service.GetToday().Moment?.CountdownText);

        _service.Clock.Advance(TimeSpan.FromMinutes(10));
        Assert.Equal("1 گھنٹہ 1 منٹ", _service.GetToday().Moment?.CountdownText);
    }

    [Fact]
    public void Live_refresh_crosses_sunset_without_a_reload()
    {
        var view = Load("asr-makrooh");
        Assert.Equal(PakistanTime.At(FakeDayService.SampleDay, FakeTimetable.Sunset), view.NextRefreshAt);

        _source.Set(view.NextRefreshAt!.Value - _service.Clock.Offset);
        var after = _service.GetToday();

        Assert.Equal([G, R, R, C, U], after.Rows.Select(r => r.Status));
        Assert.Equal(Prayer.Maghrib, Assert.IsType<Moment.InWindow>(after.Moment).Prayer);
    }

    [Fact]
    public void Next_refresh_follows_every_boundary_of_the_day()
    {
        Load("asr-current");
        _service.Clock.Set(PakistanTime.At(FakeDayService.SampleDay, new TimeOnly(5, 12)));
        var seen = new List<TimeOnly>();
        var guard = 0;

        while (_service.GetToday().Date == FakeDayService.SampleDay && guard++ < 20)
        {
            var next = _service.GetToday().NextRefreshAt!.Value;
            seen.Add(TimeOnly.FromDateTime(PakistanTime.ToLocal(next).DateTime));
            _service.Clock.Set(next);
        }

        Assert.Equal(
            ["06:38", "06:53", "11:43", "11:58", "14:45", "16:48", "17:03", "18:29", "23:07", "05:12"],
            seen.Select(t => t.ToString("HH:mm")));
    }
}
