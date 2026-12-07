using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// Compact C, the mini dots (WidgetCompact artboard, 4×1, 84 dp tall; TASKS.md WID-7): one row
/// with the prayer and its range on the right, five 12 dp dots on a thin line in the middle
/// (Fajr on the right; the current dot is 16 dp, white, mint-ringed; no names), and the
/// countdown under its caption on the left. The line fills white from Fajr up to the current prayer.
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.DotsWidget", Label = "@string/widget_dots_name", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/widget_dots_info")]
public sealed class DotsWidget : BitmapWidget
{
    protected override int Background => Resource.Drawable.bg_widget_compact;

    // Artboard sizes in dp and sp.
    private const float DesignHeight = 84, PadVertical = 6, PadSide = 18, Gap = 12, TitleSp = 20, RangeSp = 11,
        CaptionSp = 11, CountdownSp = 15, MinDotsWidth = 100, LineInset = 6, Line = 2, Dot = 12, CurrentDot = 16,
        Ring = 3, Border = 2;

    protected override Bitmap Draw(Context context, DayView day, int width, int height, out string description)
    {
        var p = new CompactParts(context, day);
        var dp = p.Dp;
        var title = p.Moment is null ? null : p.TitleAbove(TitleSp, RangeSp);
        var end = p.CaptionOverCountdown(CaptionSp, CountdownSp);

        var contentH = 2 * PadVertical * dp + Math.Max(Math.Max(title?.Height ?? 0, end?.Height ?? 0), CurrentDot * dp);
        var designH = Math.Max(DesignHeight * dp, contentH);
        var designW = 2 * PadSide * dp + (title?.Width ?? 0) + (end?.Width ?? 0) + (MinDotsWidth + 2 * Gap) * dp;

        var bitmap = CompactParts.Frame(context, width, height, designW, designH, (canvas, w, h) =>
        {
            float right = w - PadSide * dp, left = PadSide * dp, mid = h / 2;
            title?.Draw(canvas, right, mid - title.Height / 2);
            end?.Draw(canvas, left, mid - end.Value.Height / 2);

            // The dots fill the space between the two text blocks.
            var dotsRight = right - (title?.Width ?? 0) - Gap * dp;
            var dotsLeft = left + (end?.Width ?? 0) + Gap * dp;
            using var paint = new Paint(PaintFlags.AntiAlias);

            // Thin line, then the white fill from Fajr (right) up to FillsTo.
            var lineRight = dotsRight - LineInset * dp;
            var lineLeft = dotsLeft + LineInset * dp;
            paint.Color = p.C(Resource.Color.track);
            canvas.DrawRect(lineLeft, mid - Line * dp / 2, lineRight, mid + Line * dp / 2, paint);
            var fraction = day.IsExcused ? 0 : day.Progress.FillFraction;
            if (fraction > 0)
            {
                paint.Color = p.C(Resource.Color.on_hero);
                canvas.DrawRect(lineRight - (lineRight - lineLeft) * fraction, mid - Line * dp / 2, lineRight, mid + Line * dp / 2, paint);
            }

            // Dots, spread edge to edge (justify-content: space-between), Fajr on the right.
            var nodes = day.Progress.Nodes;
            var span = dotsRight - dotsLeft - CurrentDot * dp;
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var cx = dotsRight - CurrentDot * dp / 2 - span * i / 4f;
                if (p.Ringed(node))
                {
                    // 16 dp: the ring is the outer 3 dp, the fill (white, or the status colour once recorded) inside.
                    paint.Color = p.C(Resource.Color.ring);
                    canvas.DrawCircle(cx, mid, CurrentDot * dp / 2, paint);
                    paint.Color = p.Fill(node);
                    canvas.DrawCircle(cx, mid, (CurrentDot / 2 - Ring) * dp, paint);
                }
                else if (node.Status == PrayerStatus.Upcoming)
                {
                    // Hero-coloured with a 2 dp border at white 45%, so the line doesn't show through.
                    paint.Color = p.C(Resource.Color.status_upcoming_checkpoint_outline);
                    canvas.DrawCircle(cx, mid, Dot * dp / 2, paint);
                    paint.Color = p.C(Resource.Color.hero);
                    canvas.DrawCircle(cx, mid, (Dot / 2 - Border) * dp, paint);
                }
                else
                {
                    paint.Color = p.Fill(node);
                    canvas.DrawCircle(cx, mid, Dot * dp / 2, paint);
                }
            }
        });

        description = p.Moment?.Describe(context, day.Progress) ?? p.S(Resource.String.app_name);
        return bitmap;
    }
}
