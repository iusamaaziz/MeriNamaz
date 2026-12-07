namespace MeriNamaz.Core;

/// <summary>
/// What a prayer row shows (PRD, "Prayer statuses and colours"). Status depends on when the
/// person prayed, not when they tapped, and Missed applies on its own once the window ends.
/// </summary>
public enum PrayerStatus
{
    /// <summary>The window has not started. Neutral outline.</summary>
    Upcoming = 0,

    /// <summary>Inside the window and not yet recorded. Highlighted outline.</summary>
    Current = 1,

    /// <summary>Recorded inside the window, or recorded later and answered "وقت پر". Soft green.</summary>
    OnTime = 2,

    /// <summary>Recorded after the window and answered "قضا". Soft yellow.</summary>
    Qaza = 3,

    /// <summary>The window ended with nothing recorded. Soft red.</summary>
    Missed = 4,

    /// <summary>The whole day is marked excused (women only). Grey.</summary>
    Excused = 5,
}
