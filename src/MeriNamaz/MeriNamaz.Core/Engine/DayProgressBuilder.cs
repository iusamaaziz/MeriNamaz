namespace MeriNamaz.Core.Engine;

/// <summary>
/// Builds the UI-1 <see cref="DayProgress"/>, the five-checkpoint track (PRD, "Home-screen widget",
/// bottom half), ordered Fajr to Isha; the screens draw it right to left.
/// </summary>
public static class DayProgressBuilder
{
    /// <summary>
    /// <list type="bullet">
    /// <item>An excused day: every node excused, none current, no fill (nothing gives it away).</item>
    /// <item>A past day (<paramref name="moment"/> null): no current node, filled to Isha.</item>
    /// <item>Today: the current node is the prayer in its window, or Isha after midnight; the track
    /// fills from Fajr up to it. In the gap or a sunrise/zawal period nothing is current and the
    /// fill stays at Fajr.</item>
    /// </list>
    /// </summary>
    /// <param name="statuses">The five statuses, Fajr first (from <see cref="StatusEvaluator"/>).</param>
    /// <param name="moment">What is happening now on the current prayer day; null for a past day.</param>
    public static DayProgress Build(IReadOnlyList<PrayerStatus> statuses, Moment? moment, bool isExcused)
    {
        if (statuses.Count != 5)
            throw new ArgumentException("Exactly five statuses, Fajr first.", nameof(statuses));

        Prayer? current = isExcused ? null : CurrentPrayer(moment);
        var fillsTo = isExcused ? Prayer.Fajr
            : moment is null ? Prayer.Isha
            : current ?? Prayer.Fajr;

        var nodes = Enum.GetValues<Prayer>()
            .Select(p => new ProgressNode(p, isExcused ? PrayerStatus.Excused : statuses[(int)p], p == current))
            .ToList();
        return new DayProgress(nodes, fillsTo);
    }

    /// <summary>The prayer in focus at a moment: the one in its window, or Isha after midnight.</summary>
    public static Prayer? CurrentPrayer(Moment? moment) => moment switch
    {
        Moment.InWindow w => w.Prayer,
        Moment.AfterMidnight => Prayer.Isha,
        _ => null,
    };
}
