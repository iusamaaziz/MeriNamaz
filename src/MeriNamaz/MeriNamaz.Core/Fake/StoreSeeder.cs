using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core;

/// <summary>
/// Debug data for the real engine (TASKS.md WIRE-3, <c>--es seed week</c>): the same week of
/// history as the fake's <c>week</c> scenario, written into an <see cref="IPrayerStore"/> and
/// dated back from the real prayer day, so the past-day screens read it from SQLite.
/// </summary>
public static class StoreSeeder
{
    /// <summary>The seven past days' statuses, oldest first; null means not recorded.</summary>
    private static readonly PrayerStatus?[][] Week =
    [
        [PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.OnTime],
        [PrayerStatus.OnTime, PrayerStatus.Qaza, PrayerStatus.OnTime, PrayerStatus.OnTime, null],
        [PrayerStatus.Qaza, PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.Qaza],
        [PrayerStatus.OnTime, null, null, null, null], // excused for a woman
        [null, null, null, null, null],
        [PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.Qaza, PrayerStatus.OnTime, PrayerStatus.OnTime],
        [PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.OnTime, PrayerStatus.OnTime],
    ];

    /// <summary>On-time counts of the seeded days, oldest first, for checks.</summary>
    public static IReadOnlyList<int> OnTimeCounts { get; } =
        Week.Select(day => day.Count(s => s == PrayerStatus.OnTime)).ToList();

    /// <summary>
    /// Writes a profile that started 7 days before <paramref name="today"/> (the current prayer
    /// day), the seven past days' records, and the 4th of them excused (shown only for a woman).
    /// Today itself is left empty. Records are stamped <paramref name="recordedAt"/>.
    /// </summary>
    public static void SeedWeek(IPrayerStore store, DateOnly today, DateTimeOffset recordedAt, Gender gender = Gender.Male)
    {
        var first = today.AddDays(-7);
        store.SaveProfile(new Profile(gender == Gender.Female ? "عائشہ" : "احمد", gender, first));
        for (var i = 0; i < Week.Length; i++)
        {
            var day = first.AddDays(i);
            for (var p = 0; p < 5; p++)
            {
                if (Week[i][p] is { } status)
                    store.SaveRecord(new PrayerRecord(day, (Prayer)p, status, recordedAt));
                else
                    store.DeleteRecord(day, (Prayer)p);
            }
        }
        store.SetExcused(first.AddDays(3), true);
    }
}
