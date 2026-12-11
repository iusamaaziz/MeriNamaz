using System.Globalization;
using System.Reflection;

namespace MeriNamaz.Core.Places;

/// <summary>
/// The fixed list of Punjab places (decision 21), read once from <c>punjab-places.csv</c>, an
/// embedded resource of Core built by <c>scripts/places/build_places.py</c> from GeoNames. Think of
/// it as a read-only lookup table compiled into the assembly: no file system, no network, no
/// reflection over types, so it is safe under <c>TrimMode=full</c>.
/// </summary>
public static class PlaceCatalog
{
    internal const string ResourceName = "MeriNamaz.Core.Places.punjab-places.csv";

    /// <summary>The id of Okara, the place everyone used before M12 and the default.</summary>
    public const string OkaraId = "okara";

    private static readonly Lazy<Catalog> Loaded = new(() => Parse(ReadResource()));

    /// <summary>Every place, in file order (pinned first, then the rest).</summary>
    public static IReadOnlyList<Place> All => Loaded.Value.Places;

    /// <summary>Okara.</summary>
    public static Place Okara => Find(OkaraId)!;

    /// <summary>The place with this id, or null if the file has no such place.</summary>
    public static Place? Find(string id) => Loaded.Value.ById.GetValueOrDefault(id);

    private sealed record Catalog(IReadOnlyList<Place> Places, IReadOnlyDictionary<string, Place> ById);

    private static string ReadResource()
    {
        using var stream = typeof(PlaceCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing from Core.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// Parses the places file: <c>#</c> comment lines, a header row, then one place per line. No field
    /// holds a comma or a quote (the build script guarantees it), so a plain split is enough.
    /// </summary>
    internal static IReadOnlyList<Place> ParseCsv(string text) => Parse(text).Places;

    private static Catalog Parse(string text)
    {
        var places = new List<Place>();
        var byId = new Dictionary<string, Place>(StringComparer.Ordinal);
        string[]? header = null;

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            var fields = line.Split(',');
            if (header is null)
            {
                header = fields;
                continue;
            }

            if (fields.Length != header.Length)
                throw new FormatException($"Places file: expected {header.Length} fields, got {fields.Length}: {line}");

            string Field(string name)
            {
                var index = Array.IndexOf(header, name);
                return index >= 0 ? fields[index] : throw new FormatException($"Places file: no column {name}.");
            }

            var place = new Place(
                Id: Field("id"),
                GeoNameId: long.Parse(Field("geonameid"), CultureInfo.InvariantCulture),
                EnglishName: Field("name_en"),
                Spellings: Field("spellings").Split('|', StringSplitOptions.RemoveEmptyEntries),
                UrduName: Field("name_ur"),
                Latitude: double.Parse(Field("latitude"), CultureInfo.InvariantCulture),
                Longitude: double.Parse(Field("longitude"), CultureInfo.InvariantCulture),
                TimeZoneId: Field("timezone"),
                Province: Field("province"),
                Pinned: int.Parse(Field("pinned"), CultureInfo.InvariantCulture));

            if (!byId.TryAdd(place.Id, place))
                throw new FormatException($"Places file: duplicate id {place.Id}.");
            places.Add(place);
        }

        return new Catalog(places, byId);
    }
}
