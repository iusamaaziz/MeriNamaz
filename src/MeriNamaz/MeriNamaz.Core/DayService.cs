using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Places;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core;

/// <summary>
/// The real <see cref="IDayService"/> (DATA-3): the prayer-time engine for "what is happening now"
/// and an <see cref="IPrayerStore"/> for what the person recorded. It holds no state of its own,
/// so Today and every widget read the same answer, and nothing is lost when Android kills the
/// process. Think of it as the application service between the API contract (UI-1) and the
/// domain (Engine) plus repository (Storage).
/// <para>
/// Every rule comes from the engine, so this class only assembles: windows from
/// <see cref="DayWindows"/>, the moment from <see cref="MomentResolver"/>, statuses from
/// <see cref="StatusEvaluator"/>, row actions and tap outcomes from <see cref="RecordingPolicy"/>,
/// the track from <see cref="DayProgressBuilder"/> and the next refresh from
/// <see cref="BoundaryCalculator"/>. It passes the same contract tests as UI-2's fake.
/// </para>
/// <para>
/// Prayer times come from each prayer day's own location in the history (M12, decision 22): today
/// from the current city, a past day from the city it had. Recorded statuses are stored, never
/// recomputed, so a change of city can't alter them.
/// </para>
/// </summary>
public sealed class DayService : IDayService
{
    private readonly IClock _clock;
    private readonly IPrayerStore _store;
    private readonly ILocationStore _locations;
    private readonly Dictionary<Location, PrayerTimeCalculator> _calculators = [];

    // Record, undo, the excused toggle and the city read, decide and write; the gate makes that one step.
    private readonly Lock _gate = new();

    /// <param name="clock">Where "now" comes from: the system clock in the app, a fake or shifted one in tests and Debug.</param>
    /// <param name="store">The person's data.</param>
    /// <param name="locations">The location history (LOC-3); an in-memory one when not given. Empty means Okara.</param>
    public DayService(IClock clock, IPrayerStore store, ILocationStore? locations = null)
    {
        _clock = clock;
        _store = store;
        _locations = locations ?? new InMemoryLocationStore();
    }

    public event EventHandler? Changed;

    public Profile? GetProfile() => _store.GetProfile();

    public Profile SaveProfile(string name, Gender gender)
    {
        if (!Profile.TryNormalizeName(name, out var normalized))
            throw new ArgumentException($"A name must be 1 to {Profile.MaxNameLength} characters after trimming.", nameof(name));

        Profile saved;
        lock (_gate)
        {
            var existing = _store.GetProfile();
            if (existing is not null && existing.Gender != gender)
                throw new InvalidOperationException("Gender is fixed after onboarding.");

            saved = existing is null
                ? new Profile(normalized, gender, Today(_clock.UtcNow).Day.Date)
                : existing with { Name = normalized };
            _store.SaveProfile(saved);
        }

        RaiseChanged();
        return saved;
    }

    public DayView GetToday()
    {
        var now = _clock.UtcNow;
        var today = Today(now);
        return BuildView(today, today.Day.Date, now, _store.GetProfile());
    }

    public DayView GetDay(DateOnly date)
    {
        var now = _clock.UtcNow;
        var today = Today(now);
        var profile = _store.GetProfile();
        var first = FirstVisibleDay(profile, today.Day.Date);
        if (date > today.Day.Date || date < first)
            throw new ArgumentOutOfRangeException(nameof(date), date, $"Days from {first} to {today.Day.Date} can be shown.");

        var windows = date == today.Day.Date ? today : DayWindows.For(date, CalculatorFor(date));
        return BuildView(windows, today.Day.Date, now, profile);
    }

    public RecordResult Record(Prayer prayer, LateAnswer? lateAnswer = null)
    {
        RecordResult result;
        lock (_gate)
        {
            var now = _clock.UtcNow;
            var windows = Today(now);
            var profile = _store.GetProfile();
            if (profile is null)
                return RecordResult.NotAllowed;

            var day = windows.Day.Date;
            var recorded = RecordedStatus(day, prayer);
            var outcome = RecordingPolicy.OnTap(prayer, recorded, IsExcused(profile, day), windows, now);

            result = (outcome, lateAnswer) switch
            {
                (TapOutcome.RecordOnTime, _) => RecordResult.RecordedOnTime,
                (TapOutcome.AskOnTimeOrQaza, null) => RecordResult.NeedsOnTimeOrQazaAnswer,
                (TapOutcome.AskOnTimeOrQaza, LateAnswer.OnTime) => RecordResult.RecordedOnTime,
                (TapOutcome.AskOnTimeOrQaza, LateAnswer.Qaza) => RecordResult.RecordedQaza,
                _ => RecordResult.NotAllowed,
            };

            var status = result switch
            {
                RecordResult.RecordedOnTime => PrayerStatus.OnTime,
                RecordResult.RecordedQaza => PrayerStatus.Qaza,
                _ => (PrayerStatus?)null,
            };
            if (status is null)
                return result;

            _store.SaveRecord(new PrayerRecord(day, prayer, status.Value, now));
        }

        RaiseChanged();
        return result;
    }

    public bool Undo(Prayer prayer)
    {
        lock (_gate)
        {
            var now = _clock.UtcNow;
            var windows = Today(now);
            var profile = _store.GetProfile();
            var day = windows.Day.Date;
            if (profile is null
                || !RecordingPolicy.CanUndo(RecordedStatus(day, prayer), IsExcused(profile, day), windows, now)
                || !_store.DeleteRecord(day, prayer))
                return false;
        }

        RaiseChanged();
        return true;
    }

    public bool SetExcused(bool excused)
    {
        lock (_gate)
        {
            if (_store.GetProfile()?.Gender != Gender.Female)
                return false;
            if (!_store.SetExcused(Today(_clock.UtcNow).Day.Date, excused))
                return false;
        }

        RaiseChanged();
        return true;
    }

    public LocationEntry GetLocation() => CurrentLocation(_clock.UtcNow);

    public bool SetLocation(Place place)
    {
        lock (_gate)
        {
            var now = _clock.UtcNow;
            if (CurrentLocation(now).PlaceId == place.Id)
                return false;

            var today = Today(now).Day.Date;
            // An empty history means Okara. Write that down from the onboarding day first, or the new
            // city's row (the only one) would answer for the past days too.
            if (_locations.GetCurrentLocation() is null && _store.GetProfile() is { } profile && profile.FirstDay < today)
                _locations.AddLocation(LocationEntry.Okara(profile.FirstDay));
            _locations.AddLocation(LocationEntry.Of(place, today));
        }

        RaiseChanged();
        return true;
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    /// <summary>The latest city, or Okara when none was ever picked.</summary>
    private LocationEntry CurrentLocation(DateTimeOffset now) =>
        _locations.GetCurrentLocation() ?? LocationEntry.Okara(PrayerDay.For(now).Date);

    /// <summary>A prayer day's own city, or Okara when none was ever picked.</summary>
    private LocationEntry LocationFor(DateOnly day) => _locations.GetLocation(day) ?? LocationEntry.Okara(day);

    private PrayerTimeCalculator CalculatorFor(DateOnly day) => CalculatorOf(LocationFor(day).Location);

    private PrayerTimeCalculator CalculatorOf(Location location)
    {
        lock (_calculators)
        {
            if (!_calculators.TryGetValue(location, out var calculator))
                _calculators[location] = calculator = new PrayerTimeCalculator(location);
            return calculator;
        }
    }

    /// <summary>
    /// The windows of the prayer day <paramref name="now"/> falls in (Fajr to the next Fajr), at that
    /// day's own city. Which day "now" is depends on Fajr, so it is found with the current city first;
    /// only if the history says that day had another city (the clock was moved back past a change) are
    /// its windows recalculated there.
    /// </summary>
    private DayWindows Today(DateTimeOffset now)
    {
        var current = CurrentLocation(now).Location;
        var windows = DayWindows.At(now, CalculatorOf(current));
        var own = LocationFor(windows.Day.Date).Location;
        return own == current ? windows : DayWindows.For(windows.Day.Date, CalculatorOf(own));
    }

    /// <summary>The past-day screen goes back to the onboarding day, and no further.</summary>
    private static DateOnly FirstVisibleDay(Profile? profile, DateOnly today) =>
        profile is { } p && p.FirstDay < today ? p.FirstDay : today;

    /// <summary>Excused days only count for a woman's profile (PRD: "Men never see it").</summary>
    private bool IsExcused(Profile? profile, DateOnly day) =>
        profile?.Gender == Gender.Female && _store.IsExcused(day);

    private PrayerStatus? RecordedStatus(DateOnly day, Prayer prayer) =>
        _store.GetRecords(day).FirstOrDefault(r => r.Prayer == prayer)?.Status;

    private DayView BuildView(DayWindows windows, DateOnly today, DateTimeOffset now, Profile? profile)
    {
        var day = windows.Day.Date;
        var isToday = day == today;
        var excused = IsExcused(profile, day);
        var records = _store.GetRecords(day).ToDictionary(r => r.Prayer, r => r.Status);
        var moment = isToday ? MomentResolver.Resolve(windows, now) : null;
        var current = excused ? null : DayProgressBuilder.CurrentPrayer(moment);

        var statuses = new List<PrayerStatus>(5);
        var rows = new List<PrayerRow>(5);
        foreach (var prayer in Enum.GetValues<Prayer>())
        {
            PrayerStatus? recorded = records.TryGetValue(prayer, out var s) ? s : null;
            var status = StatusEvaluator.Evaluate(prayer, recorded, excused, windows, now);
            // Before onboarding nothing can be recorded, so no row offers a control.
            var action = profile is null ? RowAction.None : RecordingPolicy.RowActionFor(prayer, recorded, excused, windows, now);
            statuses.Add(status);
            rows.Add(new PrayerRow(prayer, windows[prayer], status, prayer == current, action));
        }

        return new DayView
        {
            AsOf = now,
            Date = day,
            Name = profile?.Name,
            PlaceName = LocationFor(day).UrduName,
            IsToday = isToday,
            IsEditable = isToday && !excused && profile is not null,
            IsExcused = excused,
            CanGoBack = day > FirstVisibleDay(profile, today),
            Moment = moment,
            Rows = rows,
            Progress = DayProgressBuilder.Build(statuses, moment, excused),
            NextRefreshAt = isToday ? BoundaryCalculator.Next(windows, now) : null,
        };
    }
}
