namespace MeriNamaz.Core.Storage;

/// <summary>
/// One recorded prayer (PRD, "Data and privacy": "one record per prayer per day"). Only what the
/// person did is stored; prayer times are always recalculated, never stored.
/// </summary>
/// <param name="PrayerDay">The prayer day (Fajr to Fajr) the prayer belongs to, by its Fajr's date.</param>
/// <param name="Prayer">Which prayer.</param>
/// <param name="Status"><see cref="PrayerStatus.OnTime"/> or <see cref="PrayerStatus.Qaza"/>; nothing else is stored.</param>
/// <param name="RecordedAt">When it was recorded (the tap), as an instant.</param>
public sealed record PrayerRecord(DateOnly PrayerDay, Prayer Prayer, PrayerStatus Status, DateTimeOffset RecordedAt)
{
    /// <summary>Throws unless <see cref="Status"/> is OnTime or Qaza.</summary>
    public PrayerRecord Validated() => Status is PrayerStatus.OnTime or PrayerStatus.Qaza
        ? this
        : throw new ArgumentException($"A record is OnTime or Qaza, not {Status}.");
}

/// <summary>
/// Where the person's data lives: the profile, prayer records and excused days. Like a repository
/// over a tiny database, with no prayer times in it. The real one is SQLite (DATA-2); tests use an
/// in-memory one; both pass the same contract tests. Synchronous, as the data is tiny and local.
/// </summary>
public interface IPrayerStore
{
    /// <summary>The profile, or null before onboarding.</summary>
    Profile? GetProfile();

    /// <summary>Creates or replaces the profile (there is only ever one).</summary>
    void SaveProfile(Profile profile);

    /// <summary>The records of one prayer day, in prayer order (Fajr first); empty if none.</summary>
    IReadOnlyList<PrayerRecord> GetRecords(DateOnly prayerDay);

    /// <summary>Records of every prayer day from <paramref name="from"/> to <paramref name="to"/>, inclusive.</summary>
    IReadOnlyList<PrayerRecord> GetRecords(DateOnly from, DateOnly to);

    /// <summary>Saves a record. A second record for the same prayer day and prayer replaces the first.</summary>
    /// <exception cref="ArgumentException">The status is not OnTime or Qaza.</exception>
    void SaveRecord(PrayerRecord record);

    /// <summary>Removes a record (undo). Returns false if there was none.</summary>
    bool DeleteRecord(DateOnly prayerDay, Prayer prayer);

    /// <summary>Whether a prayer day is marked excused (عذر).</summary>
    bool IsExcused(DateOnly prayerDay);

    /// <summary>Marks or clears an excused day. Returns false if it was already in that state.</summary>
    bool SetExcused(DateOnly prayerDay, bool excused);
}
