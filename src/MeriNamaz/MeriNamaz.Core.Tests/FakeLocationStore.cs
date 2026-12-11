using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Tests;

/// <summary>An in-memory <see cref="ILocationStore"/>, for tests (LOC-3).</summary>
public sealed class FakeLocationStore : ILocationStore
{
    private readonly SortedDictionary<DateOnly, LocationEntry> _rows = [];

    public LocationEntry? GetLocation(DateOnly prayerDay) =>
        _rows.Values.LastOrDefault(r => r.EffectiveFrom <= prayerDay) ?? _rows.Values.FirstOrDefault();

    public LocationEntry? GetCurrentLocation() => _rows.Values.LastOrDefault();

    public IReadOnlyList<LocationEntry> GetLocationHistory() => _rows.Values.ToList();

    public void AddLocation(LocationEntry entry) => _rows[entry.EffectiveFrom] = entry;
}
