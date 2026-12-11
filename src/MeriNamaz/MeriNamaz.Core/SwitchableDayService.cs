using MeriNamaz.Core.Places;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core;

/// <summary>
/// An <see cref="IDayService"/> that forwards to another one which can be swapped at run time,
/// like a decorator over a hot-swappable registration. Debug builds use it so the adb switch can put
/// the fake scenarios (UI-2) in front of the real engine and back (WIRE-1) while screens and widgets
/// keep the one instance they subscribed to. <see cref="Changed"/> is re-raised from whichever
/// service is current, and raised once more on every swap so everything redraws.
/// </summary>
public sealed class SwitchableDayService : IDayService
{
    private readonly Lock _gate = new();
    private IDayService _current;

    public SwitchableDayService(IDayService initial)
    {
        _current = initial;
        _current.Changed += OnInnerChanged;
    }

    /// <summary>The service calls go to now.</summary>
    public IDayService Current
    {
        get
        {
            lock (_gate)
                return _current;
        }
    }

    public event EventHandler? Changed;

    /// <summary>Makes <paramref name="next"/> the current service and raises <see cref="Changed"/>.</summary>
    public void SwitchTo(IDayService next)
    {
        lock (_gate)
        {
            if (ReferenceEquals(next, _current))
                return;
            _current.Changed -= OnInnerChanged;
            _current = next;
            _current.Changed += OnInnerChanged;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Raises <see cref="Changed"/> without a change in the service, for a debug clock jump or a
    /// debug edit made straight to the store, so screens and widgets redraw at once.
    /// </summary>
    public void NotifyChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private void OnInnerChanged(object? sender, EventArgs e) => Changed?.Invoke(this, e);

    public Profile? GetProfile() => Current.GetProfile();

    public Profile SaveProfile(string name, Gender gender) => Current.SaveProfile(name, gender);

    public DayView GetToday() => Current.GetToday();

    public DayView GetDay(DateOnly date) => Current.GetDay(date);

    public RecordResult Record(Prayer prayer, LateAnswer? lateAnswer = null) => Current.Record(prayer, lateAnswer);

    public bool Undo(Prayer prayer) => Current.Undo(prayer);

    public bool SetExcused(bool excused) => Current.SetExcused(excused);

    public LocationEntry GetLocation() => Current.GetLocation();

    public bool SetLocation(Place place) => Current.SetLocation(place);
}
