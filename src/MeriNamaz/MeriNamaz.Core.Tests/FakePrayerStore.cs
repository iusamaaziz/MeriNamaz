using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core.Tests;

/// <summary>An in-memory <see cref="IPrayerStore"/>, for tests (DATA-1).</summary>
public sealed class FakePrayerStore : IPrayerStore
{
    private readonly Dictionary<(DateOnly, Prayer), PrayerRecord> _records = [];
    private readonly HashSet<DateOnly> _excused = [];
    private Profile? _profile;

    public Profile? GetProfile() => _profile;

    public void SaveProfile(Profile profile) => _profile = profile;

    public IReadOnlyList<PrayerRecord> GetRecords(DateOnly prayerDay) => GetRecords(prayerDay, prayerDay);

    public IReadOnlyList<PrayerRecord> GetRecords(DateOnly from, DateOnly to) =>
        _records.Values.Where(r => r.PrayerDay >= from && r.PrayerDay <= to)
            .OrderBy(r => r.PrayerDay).ThenBy(r => r.Prayer).ToList();

    public void SaveRecord(PrayerRecord record) => _records[(record.PrayerDay, record.Prayer)] = record.Validated();

    public bool DeleteRecord(DateOnly prayerDay, Prayer prayer) => _records.Remove((prayerDay, prayer));

    public bool IsExcused(DateOnly prayerDay) => _excused.Contains(prayerDay);

    public bool SetExcused(DateOnly prayerDay, bool excused) => excused ? _excused.Add(prayerDay) : _excused.Remove(prayerDay);
}
