namespace MeriNamaz.Core.Tests.Fixtures;

/// <summary>
/// LOC-2's reference timetables for five more Punjab cities, in the Okara fixture's format
/// (<c>&lt;place id&gt;-timetable.csv</c>, built by <c>scripts/places/fetch_timetables.py</c>).
/// </summary>
public static class CityTimetables
{
    /// <summary>The cities LOC-2 names: north, east, centre, south and west of Punjab.</summary>
    public static readonly string[] PlaceIds = ["lahore", "rawalpindi", "multan", "bahawalpur", "dera-ghazi-khan"];

    public static IReadOnlyList<TimetableRow> Load(string placeId) =>
        OkaraTimetable.LoadFrom(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{placeId}-timetable.csv"));

    /// <summary>Every (city, day) pair, for <c>[MemberData]</c>.</summary>
    public static TheoryData<string, TimetableRow> Rows
    {
        get
        {
            var data = new TheoryData<string, TimetableRow>();
            foreach (var id in PlaceIds)
                foreach (var row in Load(id))
                    data.Add(id, row);
            return data;
        }
    }
}
