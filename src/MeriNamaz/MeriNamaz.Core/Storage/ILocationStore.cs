using MeriNamaz.Core.Places;

namespace MeriNamaz.Core.Storage;

/// <summary>
/// One row of the location history (LOC-3): from <see cref="EffectiveFrom"/> on, prayer times are
/// calculated for <see cref="Location"/>, until a later row takes over. Past days keep the location
/// they had (decision 22), so the history is append-only in practice.
/// </summary>
/// <param name="EffectiveFrom">The first prayer day (by its Fajr's date) this location applies to.</param>
/// <param name="PlaceId">The <see cref="Place.Id"/> it was picked as, such as <c>okara</c>.</param>
/// <param name="UrduName">The name shown in the app, kept with the row so it reads the same if the places file changes.</param>
/// <param name="Location">Coordinates, time zone and method, as they were when picked.</param>
public sealed record LocationEntry(DateOnly EffectiveFrom, string PlaceId, string UrduName, Location Location)
{
    /// <summary>A place from the places file, from a prayer day on.</summary>
    public static LocationEntry Of(Place place, DateOnly effectiveFrom) =>
        new(effectiveFrom, place.Id, place.UrduName, Core.Location.Of(place));

    /// <summary>
    /// Okara with v1's exact constants, as schema v3's migration writes it for people who used the
    /// app before M12, and the answer when the history is empty.
    /// </summary>
    public static LocationEntry Okara(DateOnly effectiveFrom) =>
        new(effectiveFrom, PlaceCatalog.OkaraId, "اوکاڑہ", Core.Location.Okara);
}

/// <summary>
/// Where the location history lives (LOC-3), beside <see cref="IPrayerStore"/> in the same SQLite
/// file. Like a slowly changing dimension in a warehouse: each row is valid from its date until the
/// next row's date.
/// </summary>
public interface ILocationStore
{
    /// <summary>
    /// The location for a prayer day: the latest row on or before it. A day before the first row gets
    /// the first row (the person wasn't using the app then, so their first place is the best answer).
    /// Null only when the history is empty.
    /// </summary>
    LocationEntry? GetLocation(DateOnly prayerDay);

    /// <summary>The latest row, or null when the history is empty.</summary>
    LocationEntry? GetCurrentLocation();

    /// <summary>Every row, oldest first.</summary>
    IReadOnlyList<LocationEntry> GetLocationHistory();

    /// <summary>Adds a row. A row with the same <see cref="LocationEntry.EffectiveFrom"/> is replaced.</summary>
    void AddLocation(LocationEntry entry);
}
