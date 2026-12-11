namespace MeriNamaz.Core.Places;

/// <summary>
/// One place the person can pick as their city (M12, LOC-1): a row of the Punjab places file
/// shipped inside Core. Coordinates are decimal degrees, north and east positive.
/// </summary>
/// <param name="Id">Stable id, such as <c>okara</c> or <c>rahim-yar-khan</c>. Stored in the location history, so never renamed.</param>
/// <param name="GeoNameId">The GeoNames id the coordinates came from.</param>
/// <param name="EnglishName">The usual English spelling, such as "Sahiwal".</param>
/// <param name="Spellings">Other spellings people type ("Sahiwaal", "Montgomery"), for the picker's search.</param>
/// <param name="UrduName">The Urdu name shown everywhere in the app, such as "ساہیوال".</param>
/// <param name="Latitude">Degrees north.</param>
/// <param name="Longitude">Degrees east.</param>
/// <param name="TimeZoneId">IANA time zone; <c>Asia/Karachi</c> for every place in Punjab.</param>
/// <param name="Province">"Punjab" for now; kept so other provinces can be added later.</param>
/// <param name="Pinned">Above 0: shown on top of the picker's empty list, in this order. 0: not pinned.</param>
public sealed record Place(
    string Id,
    long GeoNameId,
    string EnglishName,
    IReadOnlyList<string> Spellings,
    string UrduName,
    double Latitude,
    double Longitude,
    string TimeZoneId,
    string Province,
    int Pinned);
