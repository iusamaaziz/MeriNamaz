using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// Compact B, the name pills (WidgetCompact artboard, 4×2, 128 dp tall; TASKS.md WID-6): the
/// prayer and its range on the right, "1 گھنٹہ 12 منٹ باقی" on the left, and five 30 dp pills
/// with the names inside, Fajr on the right. Finished prayers are filled with their status
/// colour, the current one is white with a mint ring, upcoming ones are outlined.
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.PillsWidget", Label = "@string/widget_pills_name", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/widget_pills_info")]
public sealed class PillsWidget : BitmapWidget
{
    protected override int Background => Resource.Drawable.bg_widget_compact;

    // Artboard sizes in dp and sp.
    private const float DesignHeight = 128, PadTop = 10, PadSide = 14, PadBottom = 12, RowInset = 2, TitleSp = 22,
        RangeSp = 12, CountdownSp = 15, CaptionSp = 11, CaptionGap = 4, ColumnGap = 12, TitleGap = 8, PillGap = 6, Pill = 30, Ring = 3, Outline = 1, NameSp = 12;

    protected override Bitmap Draw(Context context, DayView day, int width, int height, out string description)
    {
        var p = new CompactParts(context, day);
        var dp = p.Dp;
        var title = p.Moment is null ? null : p.TitleBeside(TitleSp, RangeSp, TitleGap);

        // The end of the top row: "… باقی" when time is running out. Otherwise the caption stays,
        // smaller and muted before the countdown ("شروع ہونے میں 3 گھنٹے 20 منٹ"), so it can't be
        // read as time left.
        var endPaint = p.Paint(CountdownSp, Resource.Color.on_hero, bold: true);
        var captionPaint = p.Paint(CaptionSp, Resource.Color.on_hero_muted);
        string? endText = p.CountdownText is not { } countdown ? null
            : p.CountsDownToEnd ? $"{countdown} {p.S(Resource.String.remaining)}"
            : countdown;
        string? endCaption = endText is not null && !p.CountsDownToEnd ? p.Moment!.Caption : null;
        var captionW = endCaption is null ? 0 : WidgetText.Width(captionPaint, endCaption) + CaptionGap * p.Dp;
        var endW = endText is null ? 0 : WidgetText.Width(endPaint, endText) + captionW;
        var endH = endText is null ? 0 : CompactParts.Countdown.Height(endPaint);

        var topH = Math.Max(title?.Height ?? 0, endH);
        var pillsH = (Pill + 2 * Ring) * dp;
        var contentH = (PadTop + PadBottom) * dp + topH + pillsH;
        var designH = Math.Max(DesignHeight * dp, contentH);
        var designW = 2 * (PadSide + RowInset) * dp + (title?.Width ?? 0) + (endText is null ? 0 : ColumnGap * dp + endW);

        var regular = p.Paint(NameSp, Resource.Color.on_hero);
        var bold = p.Paint(NameSp, Resource.Color.hero, bold: true);

        var bitmap = CompactParts.Frame(context, width, height, designW, designH, (canvas, w, h) =>
        {
            float right = w - (PadSide + RowInset) * dp, left = (PadSide + RowInset) * dp, top = PadTop * dp;
            title?.Draw(canvas, right, top + (topH - title.Height) / 2);
            if (endText is not null)
            {
                // RTL: the caption reads first, so it sits to the right of the countdown, on the same baseline.
                var baseline = CompactParts.Countdown.Baseline(endPaint, top + (topH - endH) / 2);
                var countdownW = WidgetText.Width(endPaint, endText);
                WidgetText.Draw(canvas, endPaint, endText, left, baseline);
                if (endCaption is not null)
                    WidgetText.Draw(canvas, captionPaint, endCaption, left + countdownW + CaptionGap * dp, baseline);
            }

            // Pills at the bottom (justify-content: space-between), Fajr on the right.
            var rowRight = w - PadSide * dp;
            var pill = (w - 2 * PadSide * dp - 4 * PillGap * dp) / 5;
            var pillTop = h - PadBottom * dp - Ring * dp - Pill * dp;
            var radius = Pill * dp / 2;
            using var fill = new Paint(PaintFlags.AntiAlias);
            using var stroke = new Paint(PaintFlags.AntiAlias);
            stroke.SetStyle(Paint.Style.Stroke);

            foreach (var (node, i) in day.Progress.Nodes.Select((n, i) => (n, i)))
            {
                var pillRight = rowRight - i * (pill + PillGap * dp);
                var rect = new RectF(pillRight - pill, pillTop, pillRight, pillTop + Pill * dp);
                var ringed = p.Ringed(node);
                var upcoming = node.Status == PrayerStatus.Upcoming;
                TextPaintFor(node, ringed, out var paint);

                if (upcoming)
                {
                    // Transparent with a 1 dp outline at white 35%, like the artboard.
                    stroke.Color = p.C(Resource.Color.pill_upcoming_outline);
                    stroke.StrokeWidth = Outline * dp;
                    var inner = new RectF(rect);
                    inner.Inset(Outline * dp / 2, Outline * dp / 2);
                    canvas.DrawRoundRect(inner, radius, radius, stroke);
                }
                else
                {
                    fill.Color = p.Fill(node);
                    canvas.DrawRoundRect(rect, radius, radius, fill);
                }
                if (ringed)
                {
                    // CSS box-shadow 0 0 0 3px: a ring outside the pill.
                    stroke.Color = p.C(Resource.Color.ring);
                    stroke.StrokeWidth = Ring * dp;
                    var outer = new RectF(rect);
                    outer.Inset(-Ring * dp / 2, -Ring * dp / 2);
                    canvas.DrawRoundRect(outer, radius + Ring * dp / 2, radius + Ring * dp / 2, stroke);
                }

                var name = p.Name(node.Prayer);
                WidgetText.Draw(canvas, paint, name, rect.CenterX() - WidgetText.Width(paint, name) / 2,
                    WidgetText.Baseline(paint, rect.Top, rect.Height()));
            }

            void TextPaintFor(ProgressNode node, bool ringed, out Android.Text.TextPaint paint)
            {
                // The current, unrecorded prayer: teal bold on white. Finished ones: white on their colour.
                if (node.Status == PrayerStatus.Current) { paint = bold; return; }
                paint = p.Paint(NameSp, node.Status switch
                {
                    PrayerStatus.Upcoming => Resource.Color.on_hero_muted,
                    PrayerStatus.Excused => Resource.Color.checkpoint_label,
                    _ => Resource.Color.on_hero,
                }, bold: ringed);
            }
        });

        description = p.Moment?.Describe(context, day.Progress) ?? p.S(Resource.String.app_name);
        return bitmap;
    }
}
