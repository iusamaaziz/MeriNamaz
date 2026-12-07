namespace MeriNamaz.Core;

/// <summary>Asked once at onboarding and fixed after (PRD, "Onboarding"). Stored as a number, so never renumber.</summary>
public enum Gender
{
    /// <summary>مرد</summary>
    Male = 0,

    /// <summary>عورت. Only women have the excused-day (عذر) option.</summary>
    Female = 1,
}

/// <summary>
/// The one person who uses this phone (PRD, "Onboarding").
/// </summary>
/// <param name="Name">Shown in the header's greeting. Trimmed, 1 to <see cref="MaxNameLength"/> characters.</param>
/// <param name="Gender">Fixed after onboarding.</param>
/// <param name="FirstDay">The prayer day onboarding happened on: the earliest day the past-day screen goes back to (TASKS.md open decision 6).</param>
public sealed record Profile(string Name, Gender Gender, DateOnly FirstDay)
{
    /// <summary>The longest name accepted, after trimming. It has to fit the header's greeting on one line.</summary>
    public const int MaxNameLength = 30;

    /// <summary>
    /// Trims a typed name and checks it is 1 to <see cref="MaxNameLength"/> characters.
    /// The onboarding screen uses this to enable "شروع کریں"; <see cref="IDayService.SaveProfile"/> enforces it.
    /// </summary>
    public static bool TryNormalizeName(string? typed, out string name)
    {
        name = typed?.Trim() ?? "";
        return name.Length is > 0 and <= MaxNameLength;
    }
}
