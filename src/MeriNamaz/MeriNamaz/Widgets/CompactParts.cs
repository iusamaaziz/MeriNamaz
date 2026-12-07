using Android.Content;
using Android.Graphics;
using Android.Text;
using MeriNamaz.Core;
using Color = Android.Graphics.Color;

namespace MeriNamaz.Widgets;

/// <summary>
/// Pieces the compact widgets (A–D, WidgetCompact artboard) share: the status colours of their
/// progress marks, the title line (prayer name, range or the makrooh badge), the countdown text,
/// and the "draw at design size, then scale to fit" frame.
/// <para>
/// The artboard draws only the Asr state. The other states follow the main widget (WID-2), and
/// where a compact layout has no room for something the main widget shows: the end-of-Asr
/// "مکروہ وقت" badge takes the range's place; in the gap and after midnight the countdown keeps
/// its caption ("شروع ہونے میں …"), so it can't be read as time left.
/// </para>
/// </summary>
public sealed class CompactParts
{
    // Ink boxes in em above / below the baseline (SPK-1 measurements, as in MainWidgetRenderer).
    public static readonly WidgetText.Box Title = new(1.60f, 0.55f);        // فجر, ظہر
    public static readonly WidgetText.Box MakroohTitle = new(1.95f, 0.15f); // مکروہ وقت
    public static readonly WidgetText.Box Caption = new(1.45f, 0.65f);      // ختم ہونے میں
    public static readonly WidgetText.Box Countdown = new(2.05f, 0.15f);    // گھنٹے
    public static readonly WidgetText.Box NameBox = new(1.45f, 0.50f);        // prayer names, regular
    public static readonly WidgetText.Box BoldNameBox = new(1.60f, 0.55f);    // prayer names, bold

    private readonly Context _context;

    public CompactParts(Context context, DayView day)
    {
        _context = context;
        Day = day;
        Moment = WidgetMoment.From(context, day);
        Dp = context.Resources!.DisplayMetrics!.Density;
        Excused = day.IsExcused;
    }

    public DayView Day { get; }
    public WidgetMoment? Moment { get; }
    public float Dp { get; }
    public bool Excused { get; }

    /// <summary>The box for the title line: "مکروہ وقت" in a sunrise or zawal period is taller than a prayer name.</summary>
    public WidgetText.Box TitleBox => Day.Moment is Core.Moment.Makrooh ? MakroohTitle : Title;

    /// <summary>
    /// The countdown line on its own (B), or the countdown under its caption (A, C):
    /// "1 گھنٹہ 12 منٹ" plus " باقی" on B when a window or makrooh period is ending.
    /// </summary>
    public string? CountdownText => Moment?.Countdown;

    /// <summary>True when the countdown is time left (a window or makrooh period ending), not time until something starts.</summary>
    public bool CountsDownToEnd => Day.Moment is Core.Moment.InWindow or Core.Moment.Makrooh;

    public Color C(int colorRes) => new(_context.GetColor(colorRes));

    public string S(int stringRes) => _context.GetString(stringRes);

    public TextPaint Paint(float sizeSp, int colorRes, bool bold = false, bool latin = false) =>
        WidgetText.Paint(_context, sizeSp, colorRes, bold, latin);

    /// <summary>
    /// The colour of a node's bar, pill, dot or arc: its status colour; the current, unrecorded
    /// prayer is white; upcoming is white at 20%; every node on an excused day is plain grey.
    /// </summary>
    public Color Fill(ProgressNode node) => node.Status switch
    {
        PrayerStatus.OnTime => C(Resource.Color.status_ontime_checkpoint),
        PrayerStatus.Qaza => C(Resource.Color.status_qaza_checkpoint),
        PrayerStatus.Missed => C(Resource.Color.status_missed_checkpoint),
        PrayerStatus.Current => C(Resource.Color.on_hero),
        PrayerStatus.Excused => C(Resource.Color.status_excused_checkpoint),
        _ => C(Resource.Color.track),
    };

    /// <summary>The node in focus gets the mint ring (not on an excused day).</summary>
    public bool Ringed(ProgressNode node) => !Excused && (node.IsCurrent || node.Status == PrayerStatus.Current);

    /// <summary>The prayer names under or inside the marks, Fajr first.</summary>
    public string Name(Prayer prayer) => UrduFormat.Name(prayer);

    /// <summary>
    /// The title line's pieces: name, then either the range or, in the last 15 minutes of Asr,
    /// the amber "مکروہ وقت" badge in the range's place.
    /// </summary>
    public sealed record TitleLine(float Width, float Height, Action<Canvas, float, float> Draw);

    /// <summary>
    /// Title (bold, <paramref name="titleSp"/>) with the range (Inter, <paramref name="rangeSp"/>)
    /// or badge beside it, baselines aligned, <paramref name="gapDp"/> apart. Draw takes the right
    /// edge and the line's top.
    /// </summary>
    public TitleLine TitleBeside(float titleSp, float rangeSp, float gapDp)
    {
        var m = Moment!;
        var title = Paint(titleSp, Resource.Color.on_hero, bold: true);
        var box = TitleBox;
        var titleW = WidgetText.Width(title, m.Title);
        var titleH = box.Height(title);
        var gap = gapDp * Dp;

        if (m.Badge)
        {
            var (badgeW, badgeH, drawBadge) = Badge(rangeSp);
            return new(titleW + gap + badgeW, Math.Max(titleH, badgeH), (canvas, right, top) =>
            {
                var height = Math.Max(titleH, badgeH);
                WidgetText.Draw(canvas, title, m.Title, right - titleW, box.Baseline(title, top + (height - titleH) / 2));
                drawBadge(canvas, right - titleW - gap, top + (height - badgeH) / 2);
            });
        }

        var range = Paint(rangeSp, Resource.Color.on_hero_muted, latin: true);
        var rangeW = WidgetText.Width(range, m.Range);
        return new(titleW + gap + rangeW, titleH, (canvas, right, top) =>
        {
            var baseline = box.Baseline(title, top);
            WidgetText.Draw(canvas, title, m.Title, right - titleW, baseline);
            WidgetText.Draw(canvas, range, m.Range, right - titleW - gap - rangeW, baseline);
        });
    }

    /// <summary>Title with the range (or badge) on the line below, both right-aligned (C).</summary>
    public TitleLine TitleAbove(float titleSp, float rangeSp)
    {
        var m = Moment!;
        var title = Paint(titleSp, Resource.Color.on_hero, bold: true);
        var box = TitleBox;
        var titleW = WidgetText.Width(title, m.Title);
        var titleH = box.Height(title);

        if (m.Badge)
        {
            var (badgeW, badgeH, drawBadge) = Badge(rangeSp);
            return new(Math.Max(titleW, badgeW), titleH + badgeH, (canvas, right, top) =>
            {
                WidgetText.Draw(canvas, title, m.Title, right - titleW, box.Baseline(title, top));
                drawBadge(canvas, right, top + titleH);
            });
        }

        var range = Paint(rangeSp, Resource.Color.on_hero_muted, latin: true);
        var rangeW = WidgetText.Width(range, m.Range);
        var rangeH = WidgetText.NormalLineHeight(range);
        return new(Math.Max(titleW, rangeW), titleH + rangeH, (canvas, right, top) =>
        {
            WidgetText.Draw(canvas, title, m.Title, right - titleW, box.Baseline(title, top));
            WidgetText.Draw(canvas, range, m.Range, right - rangeW, WidgetText.Baseline(range, top + titleH, rangeH));
        });
    }

    /// <summary>The amber "مکروہ وقت" pill at <paramref name="sizeSp"/>, 2 em tall: width, height and a draw taking its right edge and top.</summary>
    public (float Width, float Height, Action<Canvas, float, float> Draw) Badge(float sizeSp)
    {
        var text = S(Resource.String.makrooh_time);
        var paint = Paint(sizeSp, Resource.Color.on_makrooh);
        var padding = 8 * Dp;
        var width = WidgetText.Width(paint, text) + 2 * padding;
        var height = 2 * paint.TextSize;
        return (width, height, (canvas, right, top) =>
        {
            using var fill = new Paint(PaintFlags.AntiAlias) { Color = C(Resource.Color.makrooh) };
            canvas.DrawRoundRect(right - width, top, right, top + height, height / 2, height / 2, fill);
            WidgetText.Draw(canvas, paint, text, right - width + padding, WidgetText.Baseline(paint, top, height));
        });
    }

    /// <summary>
    /// The caption over the countdown (A, C), left-aligned: width, height and a draw taking the
    /// left edge and top. Null when there is no countdown.
    /// </summary>
    public (float Width, float Height, Action<Canvas, float, float> Draw)? CaptionOverCountdown(float captionSp, float countdownSp)
    {
        var m = Moment;
        if (m?.Caption is null || m.Countdown is null) return null;
        var caption = Paint(captionSp, Resource.Color.on_hero_muted);
        var countdown = Paint(countdownSp, Resource.Color.on_hero, bold: true);
        var width = Math.Max(WidgetText.Width(caption, m.Caption), WidgetText.Width(countdown, m.Countdown));
        var captionH = Caption.Height(caption);
        return (width, captionH + Countdown.Height(countdown), (canvas, left, top) =>
        {
            WidgetText.Draw(canvas, caption, m.Caption, left, Caption.Baseline(caption, top));
            WidgetText.Draw(canvas, countdown, m.Countdown, left, Countdown.Baseline(countdown, top + captionH));
        });
    }

    /// <summary>
    /// Draws a design that is <paramref name="designW"/> × <paramref name="designH"/> px at full
    /// size into a widget bitmap: scaled down if it doesn't fit, centred if there's room.
    /// <paramref name="draw"/> gets the canvas and the logical width and height to lay out in.
    /// </summary>
    public static Bitmap Frame(Context context, int width, int height, float designW, float designH, Action<Canvas, float, float> draw)
    {
        var scale = Math.Min(1f, Math.Min(width / designW, height / designH));
        var bitmap = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888!)!;
        bitmap.Density = (int)context.Resources!.DisplayMetrics!.DensityDpi;
        var canvas = new Canvas(bitmap);
        canvas.Scale(scale, scale);
        float w = width / scale, h = height / scale;
        // Lay out in the full logical width, and centre a fixed-height design vertically.
        canvas.Translate(0, Math.Max(0, (h - designH) / 2));
        draw(canvas, w, Math.Min(h, designH));
        return bitmap;
    }
}
