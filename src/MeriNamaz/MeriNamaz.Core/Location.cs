namespace MeriNamaz.Core;

/// <summary>
/// A place to calculate prayer times for, in decimal degrees (north and east are positive).
/// v1 only ever uses <see cref="Okara"/>; there is no GPS and no city picker.
/// </summary>
public readonly record struct Location(string Name, double Latitude, double Longitude)
{
    /// <summary>Okara, Punjab, Pakistan (PRD: about 30.81° N, 73.45° E).</summary>
    public static readonly Location Okara = new("Okara", 30.81, 73.45);
}
