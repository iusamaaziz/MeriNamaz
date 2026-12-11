using MeriNamaz.Core.Places;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core;

/// <summary>
/// An in-memory <see cref="IDayService"/> for building the screens and widgets before the
/// prayer-time engine exists (TASKS.md UI-2). Every day has the same hand-written times
/// (<see cref="FakeTimetable"/>, Okara's on 28 Nov, the design sample), and the named
/// scenarios in <see cref="LoadScenario"/> put it into every state the UI has to draw.
/// <para>
/// Its clock is a <see cref="ShiftedClock"/>: a scenario jumps it to, say, 15:51 and it keeps
/// running at real speed from there, so the countdown moves on the device. Record, undo,
/// profile and excused changes apply in memory and raise <see cref="Changed"/>. The real
/// <c>DayService</c> (DATA-3) must pass the same contract tests.
/// </para>
/// </summary>
public sealed partial class FakeDayService : IDayService
{
    /// <summary>
    /// The plan's default for the open question on Islamic midnight to Fajr: show the
    /// "فجر شروع ہونے میں …" countdown (TASKS.md open decision 1).
    /// </summary>
    public const bool ShowFajrCountdownAfterMidnight = Engine.MomentResolver.ShowFajrCountdownAfterMidnight;

    private static readonly TimeSpan MakroohLength = TimeSpan.FromMinutes(15);

    private readonly Lock _gate = new();
    private readonly Dictionary<(DateOnly Day, Prayer Prayer), PrayerStatus> _records = [];
    private readonly HashSet<DateOnly> _excusedDays = [];
    private Profile? _profile;

    // The city is kept and shown, but the fake's times are always FakeTimetable's (Okara, 28 Nov).
    private readonly InMemoryLocationStore _locations = new();

    /// <summary>
    /// Starts empty: no profile, no records, and "now" is <paramref name="source"/>'s time
    /// (the system clock by default) until a scenario moves it.
    /// </summary>
    public FakeDayService(IClock? source = null)
    {
        Clock = new ShiftedClock(source ?? SystemClock.Instance);
    }

    /// <summary>The service's clock. UI-3's <c>--es advance 10m</c> moves it.</summary>
    public ShiftedClock Clock { get; }

    public event EventHandler? Changed;

    /// <summary>
    /// Moves the clock by <paramref name="by"/> (UI-3's <c>--es advance 10m</c>) and raises
    /// <see cref="Changed"/>. Time passing on its own never raises it; a debug jump does, so every
    /// screen and widget redraws at once.
    /// </summary>
    public void AdvanceClock(TimeSpan by)
    {
        Clock.Advance(by);
        RaiseChanged();
    }

    public Profile? GetProfile()
    {
        lock (_gate)
            return _profile;
    }

    public LocationEntry GetLocation() =>
        _locations.GetCurrentLocation() ?? LocationEntry.Okara(PrayerDayOf(Clock.UtcNow));

    public bool SetLocation(Place place)
    {
        lock (_gate)
        {
            if (GetLocation().PlaceId == place.Id)
                return false;
            var today = PrayerDayOf(Clock.UtcNow);
            if (_locations.GetCurrentLocation() is null && _profile is { } profile && profile.FirstDay < today)
                _locations.AddLocation(LocationEntry.Okara(profile.FirstDay)); // as the real service does
            _locations.AddLocation(LocationEntry.Of(place, today));
        }

        RaiseChanged();
        return true;
    }

    public Profile SaveProfile(string name, Gender gender)
    {
        if (!Profile.TryNormalizeName(name, out var normalized))
            throw new ArgumentException($"A name must be 1 to {Profile.MaxNameLength} characters after trimming.", nameof(name));

        Profile saved;
        lock (_gate)
        {
            if (_profile is { } existing && existing.Gender != gender)
                throw new InvalidOperationException("Gender is fixed after onboarding.");

            saved = _profile = _profile is null
                ? new Profile(normalized, gender, PrayerDayOf(Clock.UtcNow))
                : _profile with { Name = normalized };
        }

        RaiseChanged();
        return saved;
    }

    public DayView GetToday()
    {
        lock (_gate)
        {
            var now = Clock.UtcNow;
            return BuildView(PrayerDayOf(now), now);
        }
    }

    public DayView GetDay(DateOnly date)
    {
        lock (_gate)
        {
            var now = Clock.UtcNow;
            var today = PrayerDayOf(now);
            var first = FirstVisibleDay(today);
            if (date > today || date < first)
                throw new ArgumentOutOfRangeException(nameof(date), date, $"Days from {first} to {today} can be shown.");
            return BuildView(date, now);
        }
    }

    public RecordResult Record(Prayer prayer, LateAnswer? lateAnswer = null)
    {
        RecordResult result;
        lock (_gate)
        {
            var now = Clock.UtcNow;
            var today = PrayerDayOf(now);
            if (_profile is null || IsExcused(today))
                return RecordResult.NotAllowed;

            var status = StatusOf(prayer, today, now);
            result = status switch
            {
                PrayerStatus.Current => RecordResult.RecordedOnTime,
                PrayerStatus.Missed when lateAnswer is null => RecordResult.NeedsOnTimeOrQazaAnswer,
                PrayerStatus.Missed when lateAnswer == LateAnswer.OnTime => RecordResult.RecordedOnTime,
                PrayerStatus.Missed => RecordResult.RecordedQaza,
                _ => RecordResult.NotAllowed, // upcoming, or already recorded
            };

            if (result is RecordResult.RecordedOnTime)
                _records[(today, prayer)] = PrayerStatus.OnTime;
            else if (result is RecordResult.RecordedQaza)
                _records[(today, prayer)] = PrayerStatus.Qaza;
            else
                return result;
        }

        RaiseChanged();
        return result;
    }

    public bool Undo(Prayer prayer)
    {
        lock (_gate)
        {
            var today = PrayerDayOf(Clock.UtcNow);
            if (IsExcused(today) || !_records.Remove((today, prayer)))
                return false;
        }

        RaiseChanged();
        return true;
    }

    public bool SetExcused(bool excused)
    {
        lock (_gate)
        {
            if (_profile?.Gender != Gender.Female)
                return false;

            var today = PrayerDayOf(Clock.UtcNow);
            var changed = excused ? _excusedDays.Add(today) : _excusedDays.Remove(today);
            if (!changed)
                return false;
        }

        RaiseChanged();
        return true;
    }

    /// <summary>
    /// Debug only (TASKS.md TODAY-10, UI-3's <c>--es excused</c>): marks or clears any day as
    /// excused, bypassing the rules of <see cref="SetExcused"/>. As always, an excused day only
    /// shows for a woman's profile. Null means the current prayer day. Raises <see cref="Changed"/>.
    /// </summary>
    public void SetExcusedDay(DateOnly? day, bool excused)
    {
        lock (_gate)
        {
            var date = day ?? PrayerDayOf(Clock.UtcNow);
            if (excused)
                _excusedDays.Add(date);
            else
                _excusedDays.Remove(date);
        }

        RaiseChanged();
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    // ---- Day logic, on the fixed timetable. The real engine replaces all of this in M6. ----

    private static DateOnly PrayerDayOf(DateTimeOffset instant)
    {
        var local = PakistanTime.ToLocal(instant);
        var date = DateOnly.FromDateTime(local.DateTime);
        return instant < FakeTimetable.For(date).Fajr.Start ? date.AddDays(-1) : date;
    }

    private DateOnly FirstVisibleDay(DateOnly today) =>
        _profile is { } p && p.FirstDay < today ? p.FirstDay : today;

    /// <summary>Excused days only count for a woman's profile (PRD: "Men never see it").</summary>
    private bool IsExcused(DateOnly day) => _profile?.Gender == Gender.Female && _excusedDays.Contains(day);

    private PrayerStatus StatusOf(Prayer prayer, DateOnly day, DateTimeOffset now)
    {
        if (IsExcused(day))
            return PrayerStatus.Excused;
        if (_records.TryGetValue((day, prayer), out var recorded))
            return recorded;

        var window = FakeTimetable.For(day)[prayer];
        if (now < window.Start)
            return PrayerStatus.Upcoming;
        return window.Contains(now) ? PrayerStatus.Current : PrayerStatus.Missed;
    }

    private static Moment MomentAt(DateOnly day, DateTimeOffset now)
    {
        var t = FakeTimetable.For(day);
        var sunrisePeriod = new TimeWindow(t.Fajr.End, t.Fajr.End + MakroohLength);
        var zawalPeriod = new TimeWindow(t.Zuhr.Start - MakroohLength, t.Zuhr.Start);

        if (t.Fajr.Contains(now))
            return new Moment.InWindow(Prayer.Fajr, t.Fajr, t.Fajr.End - now, false);
        if (sunrisePeriod.Contains(now))
            return new Moment.Makrooh(MakroohKind.Sunrise, sunrisePeriod, sunrisePeriod.End - now);
        if (now < zawalPeriod.Start)
            return new Moment.Gap(Prayer.Zuhr, t.Zuhr, t.Zuhr.Start - now);
        if (zawalPeriod.Contains(now))
            return new Moment.Makrooh(MakroohKind.Zawal, zawalPeriod, zawalPeriod.End - now);

        foreach (var prayer in (ReadOnlySpan<Prayer>)[Prayer.Zuhr, Prayer.Asr, Prayer.Maghrib, Prayer.Isha])
        {
            var window = t[prayer];
            if (window.Contains(now))
            {
                var badge = prayer == Prayer.Asr && now >= window.End - MakroohLength;
                return new Moment.InWindow(prayer, window, window.End - now, badge);
            }
        }

        var nextFajr = FakeTimetable.For(day.AddDays(1)).Fajr.Start;
        return new Moment.AfterMidnight(t.Isha, ShowFajrCountdownAfterMidnight ? nextFajr - now : null);
    }

    /// <summary>Every instant the day's state changes, in order, ending at the next Fajr.</summary>
    private static IEnumerable<DateTimeOffset> Boundaries(DateOnly day)
    {
        var t = FakeTimetable.For(day);
        yield return t.Fajr.Start;
        yield return t.Fajr.End;                       // sunrise: Fajr ends, makrooh starts
        yield return t.Fajr.End + MakroohLength;       // gap starts
        yield return t.Zuhr.Start - MakroohLength;     // zawal makrooh starts
        yield return t.Zuhr.Start;
        yield return t.Asr.Start;
        yield return t.Asr.End - MakroohLength;        // end-of-Asr badge
        yield return t.Maghrib.Start;
        yield return t.Isha.Start;
        yield return t.Isha.End;                       // Islamic midnight
        yield return FakeTimetable.For(day.AddDays(1)).Fajr.Start;
    }

    private DayView BuildView(DateOnly day, DateTimeOffset now)
    {
        var today = PrayerDayOf(now);
        var isToday = day == today;
        var excused = IsExcused(day);
        var editable = isToday && !excused && _profile is not null;
        var moment = isToday ? MomentAt(day, now) : null;

        Prayer? current = excused ? null : moment switch
        {
            Moment.InWindow w => w.Prayer,
            Moment.AfterMidnight => Prayer.Isha,
            _ => null,
        };

        var timetable = FakeTimetable.For(day);
        var rows = Enum.GetValues<Prayer>().Select(prayer =>
        {
            var status = StatusOf(prayer, day, now);
            var action = !editable ? RowAction.None : status switch
            {
                PrayerStatus.Current => RowAction.Record,
                PrayerStatus.Missed => RowAction.RecordLate,
                PrayerStatus.OnTime or PrayerStatus.Qaza => RowAction.Undo,
                _ => RowAction.None,
            };
            return new PrayerRow(prayer, timetable[prayer], status, prayer == current, action);
        }).ToList();

        var fillsTo = excused ? Prayer.Fajr
            : !isToday ? Prayer.Isha
            : current ?? Prayer.Fajr;

        return new DayView
        {
            AsOf = now,
            Date = day,
            Name = _profile?.Name,
            PlaceName = (_locations.GetLocation(day) ?? LocationEntry.Okara(day)).UrduName,
            IsToday = isToday,
            IsEditable = editable,
            IsExcused = excused,
            CanGoBack = day > FirstVisibleDay(today),
            Moment = moment,
            Rows = rows,
            Progress = new DayProgress(rows.Select(r => new ProgressNode(r.Prayer, r.Status, r.IsCurrent)).ToList(), fillsTo),
            NextRefreshAt = isToday ? Boundaries(day).First(b => b > now) : null,
        };
    }
}
