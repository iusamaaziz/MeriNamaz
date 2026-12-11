namespace MeriNamaz.Core;

/// <summary>
/// How prayer times are calculated for a <see cref="Location"/>: the twilight angles for Fajr and
/// Isha, the Asr shadow rule and Zuhr's safety minutes. Only <see cref="Karachi"/> is used (PRD), but
/// it travels with each location so a stored location says how its times were made.
/// </summary>
/// <param name="Id">Stable id, stored with the location history (LOC-3): <c>karachi</c>.</param>
/// <param name="FajrAngle">Degrees below the horizon at true dawn.</param>
/// <param name="IshaAngle">Degrees below the horizon when twilight ends.</param>
/// <param name="AsrShadowFactor">1 for Standard Asr (shadow = length + noon shadow), 2 for Hanafi.</param>
/// <param name="ZuhrAdjustment">Added to solar noon for Zuhr's start.</param>
public sealed record CalculationMethod(string Id, double FajrAngle, double IshaAngle, double AsrShadowFactor, TimeSpan ZuhrAdjustment)
{
    /// <summary>
    /// University of Islamic Sciences, Karachi: Fajr and Isha at 18°, with Standard Asr (the PRD) and
    /// Adhan's one-minute Zuhr adjustment for this method (open decision 5).
    /// </summary>
    public static readonly CalculationMethod Karachi = new("karachi", 18.0, 18.0, 1.0, TimeSpan.FromMinutes(1));

    /// <summary>The method with this id, or null if the app doesn't know it.</summary>
    public static CalculationMethod? Find(string id) => id == Karachi.Id ? Karachi : null;
}
