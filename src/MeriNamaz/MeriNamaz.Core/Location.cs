using MeriNamaz.Core.Places;

namespace MeriNamaz.Core;

/// <summary>
/// A place to calculate prayer times for, in decimal degrees (north and east are positive), with
/// its time zone and calculation method. Since M12 the person picks one from the Punjab places
/// (<see cref="PlaceCatalog"/>); <see cref="Okara"/> is the default and what everyone used before.
/// </summary>
/// <param name="Name">A label for logs and tests, such as "Okara". The app shows the place's Urdu name instead.</param>
/// <param name="Latitude">Degrees north.</param>
/// <param name="Longitude">Degrees east.</param>
/// <param name="TimeZoneId">IANA id. Only <see cref="PakistanTimeZoneId"/> is supported: every place in Punjab uses it.</param>
/// <param name="Method">How times are calculated.</param>
public readonly record struct Location(string Name, double Latitude, double Longitude, string TimeZoneId, CalculationMethod Method)
{
    /// <summary>Pakistan's IANA zone: a fixed UTC+05:00 with no daylight saving (<see cref="PakistanTime"/>).</summary>
    public const string PakistanTimeZoneId = "Asia/Karachi";

    /// <summary>A place in Pakistan, calculated with the Karachi method.</summary>
    public Location(string name, double latitude, double longitude)
        : this(name, latitude, longitude, PakistanTimeZoneId, CalculationMethod.Karachi)
    {
    }

    /// <summary>Okara, Punjab, Pakistan (PRD: about 30.81° N, 73.45° E). The default location.</summary>
    public static readonly Location Okara = new("Okara", 30.81, 73.45);

    /// <summary>Where times are calculated when nothing else is known: <see cref="Okara"/>.</summary>
    public static Location Default => Okara;

    /// <summary>The location of a place from the Punjab places file, with the Karachi method.</summary>
    public static Location Of(Place place) =>
        new(place.EnglishName, place.Latitude, place.Longitude, place.TimeZoneId, CalculationMethod.Karachi);
}
