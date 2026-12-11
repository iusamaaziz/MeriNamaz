using MeriNamaz.Core.Engine;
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

    /// <summary>The histories for the gentle reminder rules (NTF-10), by <c>--es seed</c> name.</summary>
    public static IReadOnlyList<string> ReminderSeeds { get; } = ["fajr-misses", "missed-today", "streak-7", "idle"];

    /// <summary>
    /// Writes a history that makes one reminder rule fire on <paramref name="today"/> (NTF-10), after
    /// clearing nothing: wipe the store first. Days are patterns, newest first from yesterday, as in
    /// the rule tests: "o" on time, "q" qaza, "-" not recorded. Records are stamped 10 minutes into
    /// their window.
    /// <list type="bullet">
    /// <item><c>fajr-misses</c>: Fajr missed on 3 of the last 7 days (R2, the evening slot, about 19:00); today's Fajr to Maghrib recorded, so R1 stays quiet. R2's Fajr nudge only fires with the bedtime switch off (M11).</item>
    /// <item><c>missed-today</c>: a good week with no streak; today Zuhr and Maghrib not recorded (R1 with two prayers, evening slot).</item>
    /// <item><c>streak-7</c>: seven days all on time (R3 at 08:00).</item>
    /// <item><c>idle</c>: nothing recorded yesterday or the day before (R4 at 08:00).</item>
    /// </list>
    /// </summary>
    public static void SeedReminder(IPrayerStore store, string name, DateOnly today)
    {
        var (days, todayPattern) = name switch
        {
            "fajr-misses" => (new[] { "-oooo", "ooooo", "-oooo", "ooooo", "-oooo", "ooooo", "ooooo" }, "oooo-"),
            "missed-today" => (new[] { "ooooq", "ooooo", "ooooo", "ooooo", "ooooo", "ooooo", "ooooo" }, "o-o--"),
            "streak-7" => (new[] { "ooooo", "ooooo", "ooooo", "ooooo", "ooooo", "ooooo", "ooooo", "oo-oo" }, "-----"),
            "idle" => (new[] { "-----", "-----", "ooooo", "ooooo", "ooooo", "ooooo", "ooooo", "ooooo" }, "-----"),
            _ => throw new ArgumentException($"no reminder seed '{name}'; use {string.Join(", ", ReminderSeeds)}"),
        };

        store.SaveProfile(new Profile("احمد", Gender.Male, today.AddDays(-days.Length)));
        for (var i = 0; i < days.Length; i++)
            WriteDay(store, today.AddDays(-(i + 1)), days[i]);
        WriteDay(store, today, todayPattern);
    }

    private static void WriteDay(IPrayerStore store, DateOnly day, string pattern)
    {
        var windows = DayWindows.For(day);
        for (var p = 0; p < 5; p++)
        {
            var status = pattern[p] switch { 'o' => PrayerStatus.OnTime, 'q' => PrayerStatus.Qaza, _ => (PrayerStatus?)null };
            if (status is { } s)
                store.SaveRecord(new PrayerRecord(day, (Prayer)p, s, windows[(Prayer)p].Start.AddMinutes(10)));
        }
    }
}
