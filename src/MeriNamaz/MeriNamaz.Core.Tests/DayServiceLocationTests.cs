using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Places;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Tests;

/// <summary>
/// M12 on the real service: each prayer day is calculated at its own city from the location history
/// (decision 22), and a change never touches what was recorded.
/// </summary>
public sealed class DayServiceLocationTests
{
    private static readonly DateOnly Day = new(2026, 12, 8);
    private static readonly Place Rawalpindi = PlaceCatalog.Find("rawalpindi")!;

    private readonly FakeClock _clock = new(PakistanTime.At(Day, new TimeOnly(15, 0)));
    private readonly FakePrayerStore _store = new();
    private readonly InMemoryLocationStore _locations = new();
    private readonly DayService _service;

    public DayServiceLocationTests()
    {
        _service = new DayService(_clock, _store, _locations);
        _clock.Set(PakistanTime.At(Day.AddDays(-7), new TimeOnly(15, 0)));
        _service.SaveProfile("احمد", Gender.Male); // onboarded a week earlier, so past days can be read
        _clock.Set(PakistanTime.At(Day, new TimeOnly(15, 0)));
    }

    private static DayWindows WindowsAt(Place place, DateOnly date) =>
        DayWindows.For(date, new PrayerTimeCalculator(Location.Of(place)));

    private static TimeWindow[] Windows(DayView view) => view.Rows.Select(r => r.Window).ToArray();

    private static TimeWindow[] Windows(DayWindows windows) => Enum.GetValues<Prayer>().Select(p => windows[p]).ToArray();

    [Fact]
    public void With_no_history_the_times_are_v1s_Okara()
    {
        Assert.Equal(Windows(DayWindows.For(Day)), Windows(_service.GetToday()));
    }

    [Fact]
    public void After_a_change_today_uses_the_new_city_at_once()
    {
        _service.SetLocation(Rawalpindi);

        var today = _service.GetToday();
        Assert.Equal(Windows(WindowsAt(Rawalpindi, Day)), Windows(today));
        Assert.NotEqual(Windows(DayWindows.For(Day)), Windows(today));
        Assert.Equal(new LocationEntry(Day, "rawalpindi", "راولپنڈی", Location.Of(Rawalpindi)), _locations.GetCurrentLocation());
    }

    [Fact]
    public void A_history_spanning_a_change_evaluates_each_day_at_its_own_city()
    {
        _locations.AddLocation(LocationEntry.Okara(Day.AddDays(-5)));
        _locations.AddLocation(LocationEntry.Of(Rawalpindi, Day.AddDays(-2)));

        Assert.Equal(Windows(DayWindows.For(Day.AddDays(-3))), Windows(_service.GetDay(Day.AddDays(-3))));
        Assert.Equal("اوکاڑہ", _service.GetDay(Day.AddDays(-3)).PlaceName);
        Assert.Equal(Windows(WindowsAt(Rawalpindi, Day.AddDays(-2))), Windows(_service.GetDay(Day.AddDays(-2))));
        Assert.Equal(Windows(WindowsAt(Rawalpindi, Day)), Windows(_service.GetToday()));
    }

    [Fact]
    public void A_status_recorded_before_the_change_keeps_its_value()
    {
        // Zuhr late as qaza, Asr on time, then move to Rawalpindi on the same prayer day.
        _clock.Set(PakistanTime.At(Day, new TimeOnly(15, 0)));
        Assert.Equal(RecordResult.RecordedOnTime, _service.Record(Prayer.Asr));
        Assert.Equal(RecordResult.RecordedQaza, _service.Record(Prayer.Zuhr, LateAnswer.Qaza));
        var before = _store.GetRecords(Day);

        _service.SetLocation(Rawalpindi);

        Assert.Equal(before, _store.GetRecords(Day));
        var today = _service.GetToday();
        Assert.Equal(PrayerStatus.OnTime, today.Rows[(int)Prayer.Asr].Status);
        Assert.Equal(PrayerStatus.Qaza, today.Rows[(int)Prayer.Zuhr].Status);
    }

    [Fact]
    public void A_change_after_midnight_belongs_to_the_prayer_day_still_running()
    {
        // 00:30 on 9 Dec is still 8 Dec's prayer day (until Fajr), so the change applies from 8 Dec.
        _clock.Set(PakistanTime.At(Day.AddDays(1), new TimeOnly(0, 30)));

        _service.SetLocation(Rawalpindi);

        Assert.Equal(Day, _service.GetLocation().EffectiveFrom);
        Assert.Equal(Day, _service.GetToday().Date);
    }

    [Fact]
    public void The_first_change_keeps_Okara_for_the_days_before_it()
    {
        // No history at all (as before onboarding wrote one): the change writes Okara from the
        // onboarding day first, so the week before stays at Okara's times.
        _service.SetLocation(Rawalpindi);

        Assert.Equal([LocationEntry.Okara(Day.AddDays(-7)), LocationEntry.Of(Rawalpindi, Day)], _locations.GetLocationHistory());
        Assert.Equal(Windows(DayWindows.For(Day.AddDays(-1))), Windows(_service.GetDay(Day.AddDays(-1))));
    }

    [Fact]
    public void Times_survive_a_restart_through_the_store()
    {
        _service.SetLocation(Rawalpindi);

        var restarted = new DayService(_clock, _store, _locations);

        Assert.Equal("rawalpindi", restarted.GetLocation().PlaceId);
        Assert.Equal(Windows(WindowsAt(Rawalpindi, Day)), Windows(restarted.GetToday()));
    }
}
