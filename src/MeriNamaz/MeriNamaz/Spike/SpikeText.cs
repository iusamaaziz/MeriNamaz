// SPK-1 spike (throwaway): draws one line of Urdu in Nastaliq to a bitmap for a RemoteViews ImageView.
//
// Why: the launcher inflates widget layouts in its own process with a restricted context, and a
// restricted context can't load font resources, so android:fontFamily="@font/urdu" silently falls
// back to the system Arabic font (Naskh). The app's own process can load the font, so it draws
// the text and sends pixels instead. Think of it as server-side rendering to an image.

using Android.Graphics;
using Android.Text;
using Android.Util;

namespace MeriNamaz.Spike;

/// <summary>One text slot. The box is a minimum in em above and below the baseline, so a slot
/// keeps its height and baseline whichever word it shows; a word whose ink goes past it grows the
/// bitmap rather than being clipped.</summary>
public sealed record TextSlot(float SizeSp, bool Bold, int ColorRes, float TopEm, float BottomEm, bool Latin = false);

public static class SpikeText
{
    private const char Rlm = '\u200F'; // makes the paragraph right to left, so "3 گھنٹے 20 منٹ" orders correctly

    private static Typeface? _regular, _bold, _inter;

    /// <summary>Bytes of bitmap sent so far (RemoteViews caps the total per update).</summary>
    public static long Bytes;

    private static TextPaint Paint(Android.Content.Context context, TextSlot slot, float scale)
    {
        var res = context.Resources!;
        var face = slot.Latin
            ? _inter ??= res.GetFont(Resource.Font.inter_regular)!
            : slot.Bold
            ? _bold ??= res.GetFont(Resource.Font.urdu_bold)!
            : _regular ??= res.GetFont(Resource.Font.urdu_regular)!;
        // Sp follows the user's font size (non-linearly on Android 14+); scale shrinks it to fit the widget.
        var px = TypedValue.ApplyDimension(ComplexUnitType.Sp, slot.SizeSp, res.DisplayMetrics) * scale;
        return new TextPaint(PaintFlags.AntiAlias | PaintFlags.SubpixelText)
        {
            TextSize = px,
            Color = new Color(context.GetColor(slot.ColorRes)),
        }.Also(p => p.SetTypeface(face));
    }

    /// <summary>Size in px of the bitmap <see cref="Render"/> would make.</summary>
    public static (int Width, int Height) Measure(Android.Content.Context context, string text, TextSlot slot, float scale)
    {
        var (w, top, bottom, _) = Layout(Paint(context, slot, scale), text, slot);
        return (w, top + bottom);
    }

    public static Bitmap Render(Android.Content.Context context, string text, TextSlot slot, float scale)
    {
        var paint = Paint(context, slot, scale);
        var (w, top, bottom, x) = Layout(paint, text, slot);
        var bitmap = Bitmap.CreateBitmap(Math.Max(w, 1), Math.Max(top + bottom, 1), Bitmap.Config.Argb8888!)!;
        bitmap.Density = (int)context.Resources!.DisplayMetrics!.DensityDpi; // 1 bitmap px = 1 screen px
        new Canvas(bitmap).DrawText(Rlm + text, x, top, paint);
        Bytes += bitmap.ByteCount;
        return bitmap;
    }

    private static (int Width, int Top, int Bottom, float X) Layout(TextPaint paint, string text, TextSlot slot)
    {
        var s = Rlm + text;
        var ink = new Rect();
        paint.GetTextBounds(s, 0, s.Length, ink); // ink box of the shaped text, relative to the origin
        var advance = paint.MeasureText(s);
        var left = Math.Min(0, ink.Left);
        var right = Math.Max(advance, ink.Right);
        var pad = paint.TextSize * 0.04f;          // anti-aliasing fringe
        var top = (int)Math.Ceiling(Math.Max(slot.TopEm * paint.TextSize, -ink.Top + pad));
        var bottom = (int)Math.Ceiling(Math.Max(slot.BottomEm * paint.TextSize, ink.Bottom + pad));
        var width = (int)Math.Ceiling(right - left + 2 * pad);
        return (width, top, bottom, pad - left);
    }

    private static T Also<T>(this T value, Action<T> action) { action(value); return value; }
}
