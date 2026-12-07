using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MeriNamaz.Core;

/// <summary>
/// Helpers for the Debug-only scenario switch (TASKS.md UI-3). They live in Core so they are
/// unit-tested; the app's <c>DebugReceiver</c> only passes strings in and logs strings out.
/// </summary>
public static partial class FakeDebug
{
    /// <summary>
    /// Parses a clock jump such as <c>10m</c>, <c>2h</c>, <c>1h30m</c>, <c>45s</c>, <c>1d</c> or
    /// <c>-5m</c> (back in time). Units: d, h, m, s.
    /// </summary>
    public static bool TryParseDuration(string? text, out TimeSpan duration)
    {
        duration = TimeSpan.Zero;
        var match = DurationPattern().Match(text?.Trim() ?? "");
        if (!match.Success)
            return false;

        foreach (Capture part in match.Groups["part"].Captures)
        {
            var amount = int.Parse(part.Value[..^1], CultureInfo.InvariantCulture);
            duration += char.ToLowerInvariant(part.Value[^1]) switch
            {
                'd' => TimeSpan.FromDays(amount),
                'h' => TimeSpan.FromHours(amount),
                'm' => TimeSpan.FromMinutes(amount),
                _ => TimeSpan.FromSeconds(amount),
            };
        }

        if (match.Groups["sign"].Value == "-")
            duration = -duration;
        return true;
    }

    /// <summary>
    /// A one-line, ASCII-only summary of a view for <c>am broadcast</c>'s output and logcat, e.g.
    /// <c>2026-11-28 15:51 | InWindow Asr 72m left | Fajr=OnTime Zuhr=Missed Asr=Current* Maghrib=Upcoming Isha=Upcoming | احمد</c>.
    /// The current row is starred.
    /// </summary>
    public static string Describe(DayView view)
    {
        var local = PakistanTime.ToLocal(view.AsOf);
        var text = new StringBuilder()
            .Append(view.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .Append(view.IsToday ? "" : " (past)")
            .Append(" @ ").Append(local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
            .Append(" | ").Append(Describe(view.Moment))
            .Append(" |");

        foreach (var row in view.Rows)
            text.Append(' ').Append(row.Prayer).Append('=').Append(row.Status).Append(row.IsCurrent ? "*" : "");

        if (view.IsExcused)
            text.Append(" | excused");
        text.Append(" | profile: ").Append(view.Name is null ? "none" : "set");
        return text.ToString();
    }

    private static string Describe(Moment? moment) => moment switch
    {
        null => "past day",
        Moment.InWindow w => $"InWindow {w.Prayer} {Minutes(w.EndsIn)}m left{(w.MakroohBadge ? " +makrooh" : "")}",
        Moment.Makrooh m => $"Makrooh {m.Kind} {Minutes(m.EndsIn)}m left",
        Moment.Gap g => $"Gap, {g.Next} in {Minutes(g.StartsIn)}m",
        Moment.AfterMidnight a => $"AfterMidnight Isha{(a.FajrStartsIn is { } f ? $", Fajr in {Minutes(f)}m" : "")}",
        _ => moment.GetType().Name,
    };

    private static long Minutes(TimeSpan span) => (long)Math.Ceiling(span.TotalMinutes);

    [GeneratedRegex(@"^(?<sign>[+-]?)(?<part>\d+[dhmsDHMS])+$")]
    private static partial Regex DurationPattern();
}
