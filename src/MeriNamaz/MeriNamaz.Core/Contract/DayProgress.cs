namespace MeriNamaz.Core;

/// <summary>
/// The five-checkpoint track (PRD, "Home-screen widget", bottom half), shared by the widgets,
/// the hero card and the past-day summary. Nodes are ordered Fajr to Isha; the screens draw
/// them right to left, Fajr on the right.
/// </summary>
/// <param name="Nodes">Exactly five, Fajr first.</param>
/// <param name="FillsTo">
/// The track is filled from Fajr up to this node, "like levels on a mission map". Fajr means
/// no fill. Asr current fills to Asr; the gap after sunrise fills nothing beyond Fajr; past days
/// and after midnight fill to Isha; an excused day fills nothing.
/// </param>
public sealed record DayProgress(IReadOnlyList<ProgressNode> Nodes, Prayer FillsTo)
{
    /// <summary>How far along the track the fill reaches, 0 (Fajr) to 1 (Isha).</summary>
    public float FillFraction => (int)FillsTo / 4f;
}

/// <summary>
/// One checkpoint. It takes its status colour; the current one is larger and ringed. On an
/// excused day every node is <see cref="PrayerStatus.Excused"/>: plain grey with no icon or
/// label, so nothing gives it away on the home screen.
/// </summary>
public sealed record ProgressNode(Prayer Prayer, PrayerStatus Status, bool IsCurrent);
