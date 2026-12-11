namespace MeriNamaz.Core.Storage;

/// <summary>
/// An in-memory <see cref="ILocationStore"/> (LOC-3): for tests, the fake scenarios, and a
/// <see cref="DayService"/> built without a store.
/// </summary>
public sealed class InMemoryLocationStore : ILocationStore
{
    private readonly SortedDictionary<DateOnly, LocationEntry> _rows = [];
    private readonly Lock _gate = new();

    public LocationEntry? GetLocation(DateOnly prayerDay)
    {
        lock (_gate)
            return _rows.Values.LastOrDefault(r => r.EffectiveFrom <= prayerDay) ?? _rows.Values.FirstOrDefault();
    }

    public LocationEntry? GetCurrentLocation()
    {
        lock (_gate)
            return _rows.Values.LastOrDefault();
    }

    public IReadOnlyList<LocationEntry> GetLocationHistory()
    {
        lock (_gate)
            return _rows.Values.ToList();
    }

    public void AddLocation(LocationEntry entry)
    {
        lock (_gate)
            _rows[entry.EffectiveFrom] = entry;
    }

    /// <summary>Empties the history.</summary>
    public void Clear()
    {
        lock (_gate)
            _rows.Clear();
    }
}
