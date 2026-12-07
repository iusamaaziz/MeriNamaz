using Android.Content;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// The top half of a widget as text, for every <see cref="Moment"/>: the same mapping as Today's
/// hero card (<see cref="Views.HeroCardView"/>), so the widget and the app always agree.
/// <list type="table">
/// <item><term>In a window</term><description>"موجودہ نماز" (or "موجودہ وقت" on an excused day), the prayer, its range, "ختم ہونے میں …"; the "مکروہ وقت" badge in the last 15 minutes of Asr (not on an excused day).</description></item>
/// <item><term>Sunrise or zawal</term><description>"طلوعِ آفتاب" or "زوال", "مکروہ وقت", the period's range, "ختم ہونے میں …".</description></item>
/// <item><term>Gap</term><description>"اگلی نماز", ظہر, its range, "شروع ہونے میں …".</description></item>
/// <item><term>After midnight</term><description>"وقت ختم", عشاء, its range, "فجر شروع ہونے میں …".</description></item>
/// </list>
/// </summary>
/// <param name="Label">The small line above the title.</param>
/// <param name="Title">The prayer name, or "مکروہ وقت" in a sunrise or zawal period.</param>
/// <param name="Range">The window or period, already wrapped in an LTR isolate.</param>
/// <param name="Caption">"ختم ہونے میں" and the like, or null when there is no countdown.</param>
/// <param name="Countdown">"1 گھنٹہ 12 منٹ", or null.</param>
/// <param name="Badge">Show the amber "مکروہ وقت" badge next to the title.</param>
public sealed record WidgetMoment(string Label, string Title, string Range, string? Caption, string? Countdown, bool Badge)
{
    /// <summary>The widget's text for today, or null when there is nothing happening to show (a past day).</summary>
    public static WidgetMoment? From(Context context, DayView day)
    {
        string S(int id) => context.GetString(id);
        var countdown = day.Moment?.CountdownText;
        return day.Moment switch
        {
            Moment.InWindow w => new(
                S(day.IsExcused ? Resource.String.hero_current_excused : Resource.String.hero_current),
                UrduFormat.Name(w.Prayer), w.Window.Text, S(Resource.String.ends_in), countdown,
                w.MakroohBadge && !day.IsExcused),
            Moment.Makrooh m => new(
                S(m.Kind == MakroohKind.Sunrise ? Resource.String.makrooh_sunrise : Resource.String.makrooh_zawal),
                S(Resource.String.makrooh_time), m.Period.Text, S(Resource.String.ends_in), countdown, false),
            Moment.Gap g => new(
                S(Resource.String.hero_next), UrduFormat.Name(g.Next), g.NextWindow.Text,
                S(Resource.String.starts_in), countdown, false),
            Moment.AfterMidnight a => new(
                S(Resource.String.hero_after_midnight), UrduFormat.Name(Prayer.Isha), a.IshaWindow.Text,
                a.FajrStartsIn is null ? null : S(Resource.String.fajr_starts_in), countdown, false),
            _ => null,
        };
    }

    /// <summary>What a screen reader says for the widget: the moment, then each prayer's status.</summary>
    public string Describe(Context context, DayProgress progress)
    {
        var parts = new List<string> { $"{Label}: {Title}" };
        if (Badge) parts.Add(context.GetString(Resource.String.makrooh_time));
        parts.Add(Range);
        if (Caption is not null) parts.Add($"{Caption} {Countdown}");
        parts.Add(string.Join("، ", progress.Nodes.Select(n => $"{UrduFormat.Name(n.Prayer)} {UrduFormat.Name(n.Status)}")));
        return string.Join("۔ ", parts);
    }
}
