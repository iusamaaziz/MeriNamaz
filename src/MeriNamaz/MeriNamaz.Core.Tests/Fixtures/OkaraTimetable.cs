using System.Globalization;

namespace MeriNamaz.Core.Tests.Fixtures;

/// <summary>One day of the Okara reference timetable (<c>okara-timetable.csv</c>), in Pakistan time.</summary>
public sealed record TimetableRow(
    DateOnly Date, TimeOnly Fajr, TimeOnly Sunrise, TimeOnly Dhuhr, TimeOnly Asr, TimeOnly Maghrib, TimeOnly Isha, TimeOnly Midnight)
{
    /// <summary>For xUnit's test explorer, so each row shows up by its date.</summary>
    public override string ToString() => Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

/// <summary>
/// Loads the reference timetable that CORE-4's calculation is checked against. The source and the
/// differences to expect are in the CSV's header comment.
/// </summary>
public static class OkaraTimetable
{
    public static readonly string Path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "okara-timetable.csv");

    public static IReadOnlyList<TimetableRow> Load() => LoadFrom(Path);

    /// <summary>Any timetable in the same format, such as LOC-2's city fixtures.</summary>
    public static IReadOnlyList<TimetableRow> LoadFrom(string path)
    {
        var rows = new List<TimetableRow>();
        foreach (var line in File.ReadLines(path))
        {
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("date,", StringComparison.Ordinal))
                continue;

            var f = line.Split(',');
            if (f.Length != 8)
                throw new FormatException($"Expected 8 fields, got {f.Length}: {line}");

            static TimeOnly T(string s) => TimeOnly.ParseExact(s, "HH:mm", CultureInfo.InvariantCulture);
            rows.Add(new TimetableRow(
                DateOnly.ParseExact(f[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                T(f[1]), T(f[2]), T(f[3]), T(f[4]), T(f[5]), T(f[6]), T(f[7])));
        }
        return rows;
    }

    /// <summary>Every row, for <c>[MemberData]</c> theories in CORE-4.</summary>
    public static TheoryData<TimetableRow> Rows => new(Load());
}
