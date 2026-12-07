namespace MeriNamaz.Core;

/// <summary>
/// The five daily fard prayers, in the order they fall in a prayer day (Fajr to the next Fajr).
/// The numbers are stored in SQLite, so never renumber them.
/// </summary>
public enum Prayer
{
    Fajr = 0,
    Zuhr = 1,
    Asr = 2,
    Maghrib = 3,
    Isha = 4,
}
