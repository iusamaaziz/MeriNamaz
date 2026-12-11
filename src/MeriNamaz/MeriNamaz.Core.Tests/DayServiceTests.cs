using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Places;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Tests;

/// <summary>UI-2's <see cref="IDayService"/> contract, now against the real service (DATA-3).</summary>
public sealed class DayServiceContractTestsOnRealService : DayServiceContractTests
{
    protected override IDayService Create(FakeClock clock) => new DayService(clock, new FakePrayerStore());
}

/// <summary>The same contract with the real store underneath, as the app will run it (WIRE-1).</summary>
public sealed class DayServiceContractTestsOnSqlite : DayServiceContractTests, IDisposable
{
    private TempDatabase? _db;

    protected override IDayService Create(FakeClock clock)
    {
        _db = new TempDatabase();
        var store = _db.Open();
        return new DayService(clock, store, store);
    }

    public void Dispose() => _db?.Dispose();
}

/// <summary>
/// What only the real service has to get right: real Okara times, and that every change goes to
/// the store (and nothing else holds state), so it survives the process being killed.
/// </summary>
public sealed class DayServiceTests
{
    private static readonly DateOnly Day = new(2026, 11, 28);

    private readonly FakeClock _clock = new(PakistanTime.At(Day, new TimeOnly(15, 51)));
    private readonly FakePrayerStore _store = new();
    private readonly DayService _service;
    private int _changes;

    public DayServiceTests()
    {
        _service = new DayService(_clock, _store);
        _service.Changed += (_, _) => _changes++;
    }

    private static DateTimeOffset At(DateOnly date, int hour, int minute) => PakistanTime.At(date, new TimeOnly(hour, minute));
    private static TimeOnly Local(DateTimeOffset instant) => TimeOnly.FromDateTime(PakistanTime.ToLocal(instant).DateTime);
    private PrayerRow Row(Prayer prayer) => _service.GetToday().Rows[(int)prayer];

    [Fact]
    public void Today_uses_the_real_Okara_times()
    {
        _service.SaveProfile("احمد", Gender.Male);
        var view = _service.GetToday();

        // 28 Nov 2026 as CORE-4 computes it (PrayerTimeCalculatorTests): 5:19, 6:43, 11:55, 14:45, 17:04, 18:29.
        Assert.Equal(
            [(new TimeOnly(5, 19), new TimeOnly(6, 43)), (new TimeOnly(11, 55), new TimeOnly(14, 45)),
             (new TimeOnly(14, 45), new TimeOnly(17, 4)), (new TimeOnly(17, 4), new TimeOnly(18, 29))],
            view.Rows.Take(4).Select(r => (Local(r.Window.Start), Local(r.Window.End))));
        Assert.Equal(PrayerDay.For(Day).IslamicMidnight, view.Rows[(int)Prayer.Isha].Window.End);

        var moment = Assert.IsType<Moment.InWindow>(view.Moment);
        Assert.Equal(Prayer.Asr, moment.Prayer);
        Assert.Equal(TimeSpan.FromMinutes(73), moment.EndsIn); // 15:51 → 17:04
        Assert.Equal(BoundaryCalculator.Next(DayWindows.For(Day), _clock.UtcNow), view.NextRefreshAt);
        Assert.Equal(At(Day, 16, 49), view.NextRefreshAt); // the end-of-Asr makrooh badge
    }

    [Fact]
    public void Recording_inside_the_window_saves_an_on_time_record_with_the_tap_time()
    {
        _service.SaveProfile("احمد", Gender.Male);

        Assert.Equal(RecordResult.RecordedOnTime, _service.Record(Prayer.Asr));

        Assert.Equal([new PrayerRecord(Day, Prayer.Asr, PrayerStatus.OnTime, _clock.UtcNow)], _store.GetRecords(Day));
        Assert.Equal(PrayerStatus.OnTime, Row(Prayer.Asr).Status);
    }

    [Fact]
    public void The_late_question_answered_qaza_saves_qaza_and_nothing_before_the_answer()
    {
        _service.SaveProfile("احمد", Gender.Male);

        Assert.Equal(RecordResult.NeedsOnTimeOrQazaAnswer, _service.Record(Prayer.Zuhr));
        Assert.Empty(_store.GetRecords(Day));

        Assert.Equal(RecordResult.RecordedQaza, _service.Record(Prayer.Zuhr, LateAnswer.Qaza));
        Assert.Equal(PrayerStatus.Qaza, Assert.Single(_store.GetRecords(Day)).Status);
        Assert.Equal(PrayerStatus.Qaza, Row(Prayer.Zuhr).Status);
    }

    [Fact]
    public void Undo_deletes_the_record_and_the_prayer_goes_back_to_current_or_missed()
    {
        _service.SaveProfile("احمد", Gender.Male);
        _service.Record(Prayer.Asr);
        _service.Record(Prayer.Fajr, LateAnswer.OnTime);

        Assert.True(_service.Undo(Prayer.Asr));
        Assert.True(_service.Undo(Prayer.Fajr));

        Assert.Empty(_store.GetRecords(Day));
        Assert.Equal(PrayerStatus.Current, Row(Prayer.Asr).Status);
        Assert.Equal(PrayerStatus.Missed, Row(Prayer.Fajr).Status);
    }

    [Fact]
    public void Past_Fajr_a_new_day_starts_and_the_old_records_are_untouched()
    {
        _service.SaveProfile("احمد", Gender.Male);
        _service.Record(Prayer.Asr);
        _clock.Set(At(Day, 23, 59).AddHours(1)); // 00:59 on 29 Nov: still 28 Nov's prayer day
        _service.Record(Prayer.Isha, LateAnswer.Qaza);
        var before = _store.GetRecords(Day);

        _clock.Set(At(Day.AddDays(1), 6, 0)); // after 29 Nov's Fajr (5:19)
        var today = _service.GetToday();

        Assert.Equal(Day.AddDays(1), today.Date);
        Assert.Equal(PrayerStatus.Current, today.Rows[(int)Prayer.Fajr].Status);
        Assert.Equal(RecordResult.NotAllowed, _service.Record(Prayer.Isha));
        Assert.False(_service.Undo(Prayer.Asr));
        Assert.Equal(before, _store.GetRecords(Day));
        Assert.Equal(
            [PrayerStatus.Missed, PrayerStatus.Missed, PrayerStatus.OnTime, PrayerStatus.Missed, PrayerStatus.Qaza],
            _service.GetDay(Day).Rows.Select(r => r.Status));
    }

    [Fact]
    public void After_midnight_it_shows_Isha_and_the_previous_date()
    {
        _service.SaveProfile("احمد", Gender.Male);
        _clock.Set(At(Day.AddDays(1), 0, 30));

        var view = _service.GetToday();

        Assert.Equal(Day, view.Date);
        var moment = Assert.IsType<Moment.AfterMidnight>(view.Moment);
        Assert.Equal(PrayerDay.For(Day).NextFajr - _clock.UtcNow, moment.FajrStartsIn);
        Assert.Equal(new TimeOnly(5, 19), Local(PrayerDay.For(Day).NextFajr)); // 29 Nov's Fajr
        Assert.Equal(PrayerStatus.Missed, view.Rows[(int)Prayer.Isha].Status);
        Assert.Equal(RowAction.RecordLate, view.Rows[(int)Prayer.Isha].Action);
    }

    [Fact]
    public void A_new_service_on_the_same_store_shows_the_same_day()
    {
        // What happens when Android kills the process and the widget wakes it again.
        _service.SaveProfile("فاطمہ", Gender.Female);
        _service.Record(Prayer.Asr);
        _service.Record(Prayer.Zuhr, LateAnswer.Qaza);
        var before = _service.GetToday();

        var restarted = new DayService(_clock, _store);

        Assert.Equal(_service.GetProfile(), restarted.GetProfile());
        Assert.Equal(before.Rows, restarted.GetToday().Rows);
        Assert.True(restarted.SetExcused(true));
        Assert.True(_service.GetToday().IsExcused);
    }

    [Fact]
    public void Past_days_come_from_the_store_back_to_the_first_day()
    {
        _store.SaveProfile(new Profile("احمد", Gender.Male, Day.AddDays(-2)));
        _store.SaveRecord(new PrayerRecord(Day.AddDays(-2), Prayer.Fajr, PrayerStatus.OnTime, At(Day.AddDays(-2), 5, 30)));
        _store.SaveRecord(new PrayerRecord(Day.AddDays(-1), Prayer.Maghrib, PrayerStatus.Qaza, At(Day.AddDays(-1), 20, 0)));

        var first = _service.GetDay(Day.AddDays(-2));
        var second = _service.GetDay(Day.AddDays(-1));

        Assert.False(first.CanGoBack);
        Assert.True(second.CanGoBack);
        Assert.Equal(PrayerStatus.OnTime, first.Rows[(int)Prayer.Fajr].Status);
        Assert.Equal(1, first.OnTimeCount);
        Assert.Equal(PrayerStatus.Qaza, second.Rows[(int)Prayer.Maghrib].Status);
        Assert.Equal(0, second.OnTimeCount);
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.GetDay(Day.AddDays(-3)));
    }

    [Fact]
    public void An_excused_day_in_the_store_shows_for_a_woman_only()
    {
        _store.SetExcused(Day, true);

        _store.SaveProfile(new Profile("احمد", Gender.Male, Day));
        Assert.False(_service.GetToday().IsExcused);
        Assert.Equal(RowAction.Record, Row(Prayer.Asr).Action);

        _store.SaveProfile(new Profile("فاطمہ", Gender.Female, Day));
        Assert.True(_service.GetToday().IsExcused);
        Assert.Equal(RecordResult.NotAllowed, _service.Record(Prayer.Asr));
    }

    [Fact]
    public void Reading_and_time_passing_never_raise_Changed()
    {
        _service.SaveProfile("احمد", Gender.Male);
        _changes = 0;

        _service.GetToday();
        _clock.Advance(TimeSpan.FromHours(3));
        _service.GetToday();
        _service.GetDay(Day);
        _service.GetProfile();

        Assert.Equal(0, _changes);
    }

    [Fact]
    public void The_profile_is_written_to_the_store_with_the_prayer_day_it_was_made_on()
    {
        _clock.Set(At(Day.AddDays(1), 2, 0)); // 2 AM on 29 Nov is still 28 Nov's prayer day

        _service.SaveProfile(" احمد ", Gender.Male);

        Assert.Equal(new Profile("احمد", Gender.Male, Day), _store.GetProfile());
    }
}
