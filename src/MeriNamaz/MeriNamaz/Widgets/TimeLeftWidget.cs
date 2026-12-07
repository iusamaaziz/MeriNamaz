using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using Android.Text;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// The 1×1 time-left ring (WidgetSmall artboard, option E3, 84 dp; TASKS.md WID-10): one ring that
/// empties as the current window runs out, with the prayer name and a short countdown ("1:12", or
/// "9 منٹ" under an hour) inside. It shows how urgent things are, not the day's five prayers.
/// <para>
/// Geometry is the artboard's: a 74 dp ring box, radius 32, a 5 dp stroke; the white arc is the
/// share of the window left (<see cref="Moment.FractionLeft"/>), starting at twelve o'clock and
/// running anticlockwise, so its end moves clockwise towards the top like a clock hand.
/// States: in the last 15 minutes of Asr the arc and countdown are amber; in a sunrise or zawal
/// period the title is "مکروہ وقت" with an amber arc; on an excused day the arc is grey. In the gap
/// nothing is running out, so the ring is empty and the countdown (to Zuhr's start) is muted.
/// After midnight the ring is empty, the name عشاء is light red if Isha was missed, and
/// "وقت ختم" replaces the countdown.
/// </para>
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.TimeLeftWidget", Label = "@string/widget_time_left_name", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/widget_time_left_info")]
public sealed class TimeLeftWidget : BitmapWidget
{
    // Artboard sizes in dp and sp.
    private const float Design = 84, Radius = 32, Stroke = 5, TitleSp = 15, CountdownSp = 11, CaptionSp = 10,
        LineGap = 3, Margin = 4;

    // A 1×1 cell is rarely square (Pixel: about 60 × 92 dp), and a teal card stretched to it
    // reads as a pill. So the widget's own background is clear and the bitmap draws a square card
    // (20 dp corners, as on the artboard) that the image view centres.
    protected override int Background => Resource.Drawable.bg_widget_clear;

    protected override int PlaceholderBackground => Resource.Drawable.bg_widget_compact;

    protected override Bitmap Draw(Context context, DayView day, int width, int height, out string description)
    {
        var p = new CompactParts(context, day);

        // A square bitmap on the cell's short side; the design is scaled to fill it, up or down,
        // so the card always meets the cell's edges (CompactParts.Frame only scales down).
        var side = Math.Max(1, Math.Min(width, height));
        var bitmap = Bitmap.CreateBitmap(side, side, Bitmap.Config.Argb8888!)!;
        bitmap.Density = (int)context.Resources!.DisplayMetrics!.DensityDpi;
        using (var canvas = new Canvas(bitmap))
        {
            var scale = side / (Design * p.Dp);
            canvas.Scale(scale, scale);
            DrawDesign(context, canvas, p, day);
        }

        description = p.Moment?.Describe(context, day.Progress) ?? p.S(Resource.String.app_name);
        return bitmap;
    }

    /// <summary>Draws the 84 dp design: card, ring, then the title and countdown.</summary>
    private static void DrawDesign(Context context, Canvas canvas, CompactParts p, DayView day)
    {
        var dp = p.Dp;
        var m = p.Moment;
        var moment = day.Moment;
        float w = Design * dp, h = Design * dp, cx = w / 2, cy = h / 2, r = Radius * dp;

        using var card = new Paint(PaintFlags.AntiAlias) { Color = p.C(Resource.Color.hero) };
        var corner = context.Resources!.GetDimension(Resource.Dimension.corner_widget_small);
        canvas.DrawRoundRect(0, 0, w, h, corner, corner, card);

        using var ring = new Paint(PaintFlags.AntiAlias) { StrokeWidth = Stroke * dp, StrokeCap = Paint.Cap.Round };
        ring.SetStyle(Paint.Style.Stroke);
        ring.Color = p.C(Resource.Color.track);
        canvas.DrawCircle(cx, cy, r, ring);

        var amber = m?.Badge == true || moment is Moment.Makrooh;
        if (moment?.FractionLeft is { } left and > 0)
        {
            ring.Color = amber ? p.C(Resource.Color.makrooh)
                : day.IsExcused ? p.C(Resource.Color.status_excused_checkpoint)
                : p.C(Resource.Color.on_hero);
            canvas.DrawArc(new RectF(cx - r, cy - r, cx + r, cy + r), -90, -360f * (float)left, false, ring);
        }

        if (m is null) return;

        // The title, then the countdown (or "وقت ختم" after midnight), centred in the hole by ink.
        var ishaMissed = moment is Moment.AfterMidnight
            && day.Progress.Nodes.Any(n => n.Prayer == Prayer.Isha && n.Status == PrayerStatus.Missed);
        var title = p.Paint(TitleSp, ishaMissed ? Resource.Color.widget_title_missed : Resource.Color.on_hero, bold: true);
        string? sub;
        TextPaint subPaint;
        if (moment is Moment.AfterMidnight)
        {
            sub = m.Label;  // "وقت ختم"
            subPaint = p.Paint(CaptionSp, Resource.Color.on_hero_muted);
        }
        else
        {
            sub = moment?.Countdown is { } c ? UrduFormat.ShortCountdown(c) : null;
            subPaint = p.Paint(CountdownSp,
                amber ? Resource.Color.makrooh : p.CountsDownToEnd ? Resource.Color.on_hero : Resource.Color.on_hero_muted,
                bold: true);
        }

        // Keep each line inside the ring's hole: a line may be as wide as the hole's chord at its ink's far edge.
        var hole = r - Stroke / 2 * dp - Margin * dp;
        float Chord(float y) => Math.Abs(y - cy) >= hole ? 0 : 2 * MathF.Sqrt(hole * hole - (y - cy) * (y - cy));
        float BlockHeight(Rect titleInk, Rect? subInk) =>
            titleInk.Height() + (subInk is null ? 0 : LineGap * dp + subInk.Height());

        // Fit the block to the hole: a title too wide for its chord shrinks on its own (only
        // "مکروہ وقت" at normal sizes); a block too tall, or a countdown too wide, shrinks both
        // lines together (large system font sizes, since text sizes are in sp).
        for (var i = 0; i < 12; i++)
        {
            var titleInk = Ink(title, m.Title);
            var subInk = sub is null ? null : Ink(subPaint, sub);
            var blockH = BlockHeight(titleInk, subInk);
            var top = cy - blockH / 2;
            var both = Math.Min(1f, 2 * hole * 0.92f / blockH);
            if (subInk is not null)
                both = Math.Min(both, Fit(Math.Max(subInk.Width(), WidgetText.Width(subPaint, sub!)), Chord(top + blockH)));
            var titleOnly = Fit(Math.Max(titleInk.Width(), WidgetText.Width(title, m.Title)),
                Math.Min(Chord(top), Chord(top + titleInk.Height())));
            if (both >= 0.99f && titleOnly >= 0.99f) break;
            if (both < 0.99f)
            {
                both = Math.Max(0.7f, both);
                title.TextSize *= both;
                subPaint.TextSize *= both;
            }
            else
                title.TextSize *= Math.Max(0.7f, titleOnly);
        }

        static float Fit(float inkWidth, float allowed) => allowed <= 0 ? 0.7f : Math.Min(1f, allowed / inkWidth);

        var tInk = Ink(title, m.Title);
        var sInk = sub is null ? null : Ink(subPaint, sub);
        var y = cy - BlockHeight(tInk, sInk) / 2;
        Centred(title, m.Title, y - tInk.Top);
        if (sub is not null && sInk is not null)
            Centred(subPaint, sub, y + tInk.Height() + LineGap * dp - sInk.Top);

        void Centred(TextPaint paint, string text, float baseline) =>
            WidgetText.Draw(canvas, paint, text, cx - WidgetText.Width(paint, text) / 2, baseline);
    }

    /// <summary>The ink bounds of one RTL line, relative to its baseline.</summary>
    private static Rect Ink(TextPaint paint, string text)
    {
        var s = '\u200F' + text;
        var bounds = new Rect();
        paint.GetTextBounds(s, 0, s.Length, bounds);
        return bounds;
    }
}
