namespace MeriNamaz.Core;

/// <summary>What happened after <see cref="IDayService.Record"/>.</summary>
public enum RecordResult
{
    /// <summary>Saved as on time (green): a tap inside the window, or "وقت پر" after it.</summary>
    RecordedOnTime = 0,

    /// <summary>Saved as qaza (yellow): "قضا" after the window.</summary>
    RecordedQaza = 1,

    /// <summary>
    /// Nothing saved yet: the window has ended, so the app must ask "وقت پر پڑھی یا قضا؟"
    /// and call <see cref="IDayService.Record"/> again with the answer.
    /// </summary>
    NeedsOnTimeOrQazaAnswer = 2,

    /// <summary>Nothing saved: the window hasn't started, it is already recorded, or the day is excused.</summary>
    NotAllowed = 3,
}

/// <summary>The answer to "وقت پر پڑھی یا قضا؟" for a prayer recorded after its window.</summary>
public enum LateAnswer
{
    /// <summary>"وقت پر پڑھی": prayed in time, recorded late. Green.</summary>
    OnTime = 0,

    /// <summary>"قضا پڑھی": prayed after the window. Yellow.</summary>
    Qaza = 1,
}
