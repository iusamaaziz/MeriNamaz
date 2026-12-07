using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// Compact D, the square ring (WidgetCompact artboard, 2×2, 170 dp; TASKS.md WID-8): five arcs
/// around a ring, clockwise from the top starting with Fajr, coloured by status with the current
/// one white, and the prayer name and countdown in the centre (no range).
/// <para>
/// Arc geometry is the artboard's SVG: a 150 dp ring (r 64 in a 160 viewBox), 9-unit round-capped
/// strokes, each arc 62 units of the 402-unit circumference (about 55.5°), starting at −82°,
/// −10°, 62°, 134° and 206° (0° is three o'clock, clockwise, the same on an Android canvas).
/// Derived where the artboard shows only Asr: in the last 15 minutes of Asr the current arc is
/// amber; in the gap and after midnight a small caption sits above the countdown.
/// </para>
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.RingWidget", Label = "@string/widget_ring_name", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/widget_ring_info")]
public sealed class RingWidget : BitmapWidget
{
    // Artboard sizes in dp and sp; ring units are the SVG's 160-unit viewBox drawn at 150 dp.
    private const float Design = 170, RingBox = 150, ViewBox = 160, Radius = 64, Stroke = 9, ArcUnits = 62,
        TitleSp = 22, CountdownSp = 12, CaptionSp = 10, Margin = 6;

    private static readonly float[] Starts = [-82, -10, 62, 134, 206];

    protected override Bitmap Draw(Context context, DayView day, int width, int height, out string description)
    {
        var p = new CompactParts(context, day);
        var dp = p.Dp;
        var m = p.Moment;

        // A square bitmap is all the square design needs; the image view centres it (smaller to send).
        var side = Math.Min(width, height);
        var bitmap = CompactParts.Frame(context, side, side, Design * dp, Design * dp, (canvas, w, h) =>
        {
            float cx = w / 2, cy = h / 2, unit = RingBox * dp / ViewBox;
            using var arc = new Paint(PaintFlags.AntiAlias) { StrokeWidth = Stroke * unit, StrokeCap = Paint.Cap.Round };
            arc.SetStyle(Paint.Style.Stroke);
            var oval = new RectF(cx - Radius * unit, cy - Radius * unit, cx + Radius * unit, cy + Radius * unit);
            var sweep = 360f * ArcUnits / (2 * MathF.PI * Radius);
            var nodes = day.Progress.Nodes;
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                arc.Color = m?.Badge == true && node.Status == PrayerStatus.Current ? p.C(Resource.Color.makrooh) : p.Fill(node);
                canvas.DrawArc(oval, Starts[i], sweep, false, arc);
            }

            if (m is null) return;

            // Centre text: the title, then the countdown (with its caption when it counts to a start).
            var title = p.Paint(TitleSp, Resource.Color.on_hero, bold: true);
            var countdown = p.Paint(CountdownSp, Resource.Color.on_hero, bold: true);
            var caption = p.Paint(CaptionSp, Resource.Color.on_hero_muted);
            var showCaption = m.Countdown is not null && !p.CountsDownToEnd && m.Caption is not null;

            var box = p.TitleBox;
            float titleH = box.Height(title),
                captionH = showCaption ? CompactParts.Caption.Height(caption) : 0,
                countdownH = m.Countdown is null ? 0 : CompactParts.Countdown.Height(countdown);
            var top = cy - (titleH + captionH + countdownH) / 2;

            // Keep every line inside the ring's hole: a line may be as wide as the hole's chord at
            // the height of its ink. The title's ink fills its box (tall letters at its ends, as in
            // "مکروہ وقت"), so its far edge counts; the small lines' boxes are mostly empty, so their middle does.
            var hole = (Radius - Stroke / 2 - Margin) * unit;
            float Chord(float y) => Math.Abs(y - cy) >= hole ? 0 : 2 * MathF.Sqrt(hole * hole - (y - cy) * (y - cy));
            void FitWidth(Android.Text.TextPaint paint, string text, float lineTop, float lineHeight, bool edge = false)
            {
                var y = !edge ? lineTop + lineHeight / 2
                    : Math.Abs(lineTop - cy) > Math.Abs(lineTop + lineHeight - cy) ? lineTop : lineTop + lineHeight;
                var allowed = Chord(y);
                var textW = WidgetText.InkWidth(paint, text);
                if (allowed > 0 && textW > allowed) paint.TextSize *= allowed / textW;
            }
            FitWidth(title, m.Title, top, titleH, edge: true);
            if (showCaption) FitWidth(caption, m.Caption!, top + titleH, captionH);
            if (m.Countdown is not null) FitWidth(countdown, m.Countdown, top + titleH + captionH, countdownH);

            Centred(title, m.Title, box.Baseline(title, top));
            top += titleH;
            if (showCaption)
            {
                Centred(caption, m.Caption!, CompactParts.Caption.Baseline(caption, top));
                top += captionH;
            }
            if (m.Countdown is not null)
                Centred(countdown, m.Countdown, CompactParts.Countdown.Baseline(countdown, top));

            void Centred(Android.Text.TextPaint paint, string text, float baseline) =>
                WidgetText.Draw(canvas, paint, text, cx - WidgetText.Width(paint, text) / 2, baseline);
        });

        description = m?.Describe(context, day.Progress) ?? p.S(Resource.String.app_name);
        return bitmap;
    }
}
