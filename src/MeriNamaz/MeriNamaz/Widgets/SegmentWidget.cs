using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// Compact A, the segmented bar (WidgetCompact artboard, 4×2, 140 dp tall; TASKS.md WID-5): the
/// prayer and its range on the right, the countdown on the left, and five bars with names
/// underneath, Fajr on the right. The current bar is taller, white and ringed.
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.SegmentWidget", Label = "@string/widget_segment_name", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/widget_segment_info")]
public sealed class SegmentWidget : BitmapWidget
{
    protected override int Background => Resource.Drawable.bg_widget_compact;

    // Artboard sizes in dp and sp.
    private const float DesignHeight = 140, PadTop = 10, PadSide = 16, PadBottom = 8, TitleSp = 22, RangeSp = 12,
        CaptionSp = 11, CountdownSp = 17, ColumnGap = 12, TitleGap = 8, BarGap = 4, Bar = 8, CurrentBar = 10,
        Ring = 2, BarRadius = 5, NameSp = 11;

    protected override Bitmap Draw(Context context, DayView day, int width, int height, out string description)
    {
        var p = new CompactParts(context, day);
        var dp = p.Dp;
        var title = p.Moment is null ? null : p.TitleBeside(TitleSp, RangeSp, TitleGap);
        var end = p.CaptionOverCountdown(CaptionSp, CountdownSp);

        var name = p.Paint(NameSp, p.Excused ? Resource.Color.checkpoint_label_excused : Resource.Color.on_hero_muted);
        var current = p.Paint(NameSp, Resource.Color.on_hero, bold: true);
        var barsH = (CurrentBar + Ring) * dp + CompactParts.BoldNameBox.Height(current);

        var topH = Math.Max(title?.Height ?? 0, end?.Height ?? 0);
        var contentH = (PadTop + PadBottom) * dp + topH + barsH;
        var designH = Math.Max(DesignHeight * dp, contentH);
        var designW = 2 * PadSide * dp + (title?.Width ?? 0) + (end is null ? 0 : ColumnGap * dp + end.Value.Width);

        var bitmap = CompactParts.Frame(context, width, height, designW, designH, (canvas, w, h) =>
        {
            float right = w - PadSide * dp, left = PadSide * dp, top = PadTop * dp;
            // Top row, centred vertically against each other (align-items: center).
            title?.Draw(canvas, right, top + (topH - title.Height) / 2);
            end?.Draw(canvas, left, top + (topH - end.Value.Height) / 2);

            // Bars row at the bottom (justify-content: space-between).
            var barsTop = h - PadBottom * dp - barsH;
            var nodes = day.Progress.Nodes;
            var segment = (w - 2 * PadSide * dp - 4 * BarGap * dp) / 5;
            using var fill = new Paint(PaintFlags.AntiAlias);
            using var ring = new Paint(PaintFlags.AntiAlias) { Color = p.C(Resource.Color.ring), StrokeWidth = Ring * dp };
            ring.SetStyle(Paint.Style.Stroke);
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var segRight = right - i * (segment + BarGap * dp);          // Fajr on the right
                var ringed = p.Ringed(node);
                var barH = (ringed ? CurrentBar : Bar) * dp;
                var barTop = barsTop + Ring * dp + (CurrentBar * dp - barH) / 2;
                var rect = new RectF(segRight - segment, barTop, segRight, barTop + barH);
                fill.Color = p.Fill(node);
                canvas.DrawRoundRect(rect, BarRadius * dp, BarRadius * dp, fill);
                if (ringed)
                {
                    rect.Inset(-Ring * dp / 2, -Ring * dp / 2);              // CSS box-shadow ring, outside the bar
                    canvas.DrawRoundRect(rect, BarRadius * dp + Ring * dp / 2, BarRadius * dp + Ring * dp / 2, ring);
                }

                var paint = ringed ? current : name;
                var label = p.Name(node.Prayer);
                var labelTop = barsTop + (CurrentBar + Ring) * dp;
                WidgetText.Draw(canvas, paint, label, segRight - segment / 2 - WidgetText.Width(paint, label) / 2,
                    (ringed ? CompactParts.BoldNameBox : CompactParts.NameBox).Baseline(paint, labelTop));
            }
        });

        description = p.Moment?.Describe(context, day.Progress) ?? p.S(Resource.String.app_name);
        return bitmap;
    }
}
