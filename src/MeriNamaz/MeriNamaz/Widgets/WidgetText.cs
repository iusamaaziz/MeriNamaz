using Android.Content;
using Android.Graphics;
using Android.Text;
using Android.Util;

namespace MeriNamaz.Widgets;

/// <summary>
/// Text for widget bitmaps. A widget layout can't use our bundled font (the launcher ignores
/// <c>@font</c> and falls back to the system Naskh; SPK-1, docs/spikes/nastaliq-widget.md), so
/// widgets draw their text into a bitmap in our own process, where Nastaliq loads fine.
/// <para>
/// Sizes are in sp, so they follow the phone's font-size setting (non-linearly on Android 14+);
/// the widget then scales its whole drawing down if that no longer fits.
/// </para>
/// </summary>
public static class WidgetText
{
    // Makes the paragraph right to left, so "1 گھنٹہ 12 منٹ" puts the 1 on the right.
    private const char Rlm = '‏';

    private static Typeface? _regular, _bold, _inter;

    /// <summary>A paint for one kind of text. <paramref name="latin"/> uses Inter, for digit-only text such as time ranges.</summary>
    public static TextPaint Paint(Context context, float sizeSp, int colorRes, bool bold = false, bool latin = false)
    {
        var res = context.Resources!;
        var face = latin
            ? _inter ??= res.GetFont(Resource.Font.inter_regular)!
            : bold
                ? _bold ??= res.GetFont(Resource.Font.urdu_bold)!
                : _regular ??= res.GetFont(Resource.Font.urdu_regular)!;
        var paint = new TextPaint(PaintFlags.AntiAlias | PaintFlags.SubpixelText)
        {
            TextSize = TypedValue.ApplyDimension(ComplexUnitType.Sp, sizeSp, res.DisplayMetrics),
            Color = new Color(context.GetColor(colorRes)),
        };
        paint.SetTypeface(face);
        return paint;
    }

    /// <summary>The advance width of <paramref name="text"/> in px.</summary>
    public static float Width(Paint paint, string text) => paint.MeasureText(Rlm + text);

    /// <summary>
    /// The width of the text's ink in px, which in Nastaliq can be wider than its advance
    /// (swashes reach past the word's ends).
    /// </summary>
    public static float InkWidth(Paint paint, string text)
    {
        var s = Rlm + text;
        var bounds = new Rect();
        paint.GetTextBounds(s, 0, s.Length, bounds);
        return Math.Max(bounds.Width(), paint.MeasureText(s));
    }

    /// <summary>Draws one line with its left edge at <paramref name="x"/> (RTL text is shaped and ordered by the paint).</summary>
    public static void Draw(Canvas canvas, Paint paint, string text, float x, float baseline) =>
        canvas.DrawText(Rlm + text, x, baseline, paint);

    /// <summary>
    /// Where the baseline goes in a line box <paramref name="lineHeight"/> px tall that starts at
    /// <paramref name="top"/>, the way CSS places it: the font's ascent-to-descent area is centred
    /// in the box. Nastaliq's ink may overflow a short box, as it does on the artboards; that's fine
    /// inside one bitmap, where nothing clips between lines.
    /// </summary>
    public static float Baseline(Paint paint, float top, float lineHeight)
    {
        var m = paint.GetFontMetrics()!;
        return top + (lineHeight - (m.Descent - m.Ascent)) / 2 - m.Ascent;
    }

    /// <summary>
    /// A line box sized to ink: <paramref name="TopEm"/> above the baseline and
    /// <paramref name="BottomEm"/> below, in em. Taken from the tallest and deepest string a line
    /// can show (measured with HarfBuzz in SPK-1), so a line keeps its height and baseline whichever
    /// word it shows, and its ink never reaches the next line.
    /// </summary>
    public readonly record struct Box(float TopEm, float BottomEm)
    {
        public float Height(Paint paint) => (TopEm + BottomEm) * paint.TextSize;

        public float Baseline(Paint paint, float top) => top + TopEm * paint.TextSize;
    }

    /// <summary>The font's natural line height (CSS <c>line-height: normal</c>), in px.</summary>
    public static float NormalLineHeight(Paint paint)
    {
        var m = paint.GetFontMetrics()!;
        return m.Descent - m.Ascent;
    }
}
