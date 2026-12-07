using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using Android.Util;
using Android.Widget;
using MeriNamaz.Core;
using MeriNamaz.Views;

namespace MeriNamaz.Widgets;

/// <summary>
/// The main 4×2 widget (Design Spec, "Widget"; TASKS.md WID-2): what is happening now and its
/// countdown on top, the five-checkpoint track below. Tapping anywhere opens the app.
/// <para>
/// The launcher only shows the teal card (a drawable) and one image. Everything on the card is
/// drawn by <see cref="MainWidgetRenderer"/> into that image in our own process, because a widget
/// layout can't use our Nastaliq font (SPK-1). The fixed <c>Name</c> keeps placed widgets working
/// after a refactor: the launcher remembers widgets by this component name.
/// </para>
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.MainWidget", Label = "@string/widget_main_name", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/widget_main_info")]
public sealed class MainWidget : AppWidget
{
    protected override void Update(Context context, AppWidgetManager manager, int[] ids)
    {
        var day = MainApplication.DayService.GetToday();
        foreach (var id in ids) Render(context, manager, id, day);
    }

    public override void OnAppWidgetOptionsChanged(Context? context, AppWidgetManager? manager, int appWidgetId, Bundle? newOptions)
    {
        // Called when the widget is resized: draw again at the new size.
        if (context is null || manager is null) return;
        Render(context, manager, appWidgetId, MainApplication.DayService.GetToday());
    }

    private static void Render(Context context, AppWidgetManager manager, int id, DayView day)
    {
        var (width, height) = WidgetSize.Portrait(context, manager, id);
        var bitmap = MainWidgetRenderer.Render(context, day, width, height, out var description);

        var views = new RemoteViews(context.PackageName, Resource.Layout.widget_main);
        views.SetImageViewBitmap(Resource.Id.widget_image, bitmap);
        views.SetContentDescription(Resource.Id.widget_image, description);
        views.SetOnClickPendingIntent(Resource.Id.widget_root, WidgetSize.OpenApp(context));
        manager.UpdateAppWidget(id, views);
    }
}

/// <summary>Helpers every widget needs: its size in px, and the tap that opens the app.</summary>
public static class WidgetSize
{
    /// <summary>
    /// The widget's size in px when the phone is upright. The launcher reports a range in dp: in
    /// portrait the widget is <c>MinWidth</c> wide and <c>MaxHeight</c> tall. In landscape the
    /// image is scaled to fit. Falls back to the provider's minimum size before the launcher has said.
    /// </summary>
    public static (int Width, int Height) Portrait(Context context, AppWidgetManager manager, int id)
    {
        var options = manager.GetAppWidgetOptions(id)!;
        var info = manager.GetAppWidgetInfo(id);
        var density = context.Resources!.DisplayMetrics!.Density;
        int widthDp = options.GetInt(AppWidgetManager.OptionAppwidgetMinWidth);
        int heightDp = options.GetInt(AppWidgetManager.OptionAppwidgetMaxHeight);
        int width = widthDp > 0 ? (int)(widthDp * density) : info?.MinWidth ?? (int)(250 * density);
        int height = heightDp > 0 ? (int)(heightDp * density) : info?.MinHeight ?? (int)(110 * density);
        return (Math.Max(width, 1), Math.Max(height, 1));
    }

    /// <summary>Opens the app on Today. WID-3 adds the current prayer, so Today can highlight it.</summary>
    public static PendingIntent OpenApp(Context context)
    {
        var intent = new Intent(context, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        return PendingIntent.GetActivity(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }
}

/// <summary>
/// Draws the main widget's card content into a bitmap, following the Widget artboard (380 × 200
/// CSS px, which are dp): padding 12 top, 18 sides, 8 bottom; on the right the label (12, line
/// height 1.9), the prayer (24 bold, 1.6) with the optional badge (12, a 24 dp pill, 8 dp away)
/// and the range (Inter 13); on the left the caption (12, 1.9) and the countdown (19 bold, 1.9);
/// then 6 dp and the checkpoint track with names (<see cref="CheckpointTrackPainter"/>, shared
/// with Today). Text follows the font-size setting; if the result doesn't fit the widget, the
/// whole drawing is scaled down to fit, so nothing is ever cut off.
/// </summary>
public static class MainWidgetRenderer
{
    private const float PadTop = 12, PadSide = 18, PadBottom = 8, Gap = 6, BadgeGap = 8, BadgePadding = 10,
        BadgeHeightEm = 2, ColumnGap = 12;

    // Ink boxes in em above / below the baseline, from the tallest and deepest string each line can show.
    private static readonly WidgetText.Box Label = new(1.50f, 0.70f);     // اگلی نماز on top, طلوعِ آفتاب below
    private static readonly WidgetText.Box Title = new(1.60f, 0.55f);     // فجر on top, ظہر below
    private static readonly WidgetText.Box MakroohTitle = new(1.95f, 0.15f); // مکروہ وقت, the title in a sunrise or zawal period
    private static readonly WidgetText.Box Caption = new(1.45f, 0.65f);   // ختم ہونے میں
    private static readonly WidgetText.Box Countdown = new(2.05f, 0.15f); // گھنٹے

    public static Bitmap Render(Context context, DayView day, int width, int height, out string description)
    {
        var dp = context.Resources!.DisplayMetrics!.Density;
        var moment = WidgetMoment.From(context, day);
        var painter = new CheckpointTrackPainter(context);

        var label = WidgetText.Paint(context, 12, Resource.Color.on_hero_muted);
        var title = WidgetText.Paint(context, 24, Resource.Color.on_hero, bold: true);
        var badge = WidgetText.Paint(context, 12, Resource.Color.on_makrooh);
        var range = WidgetText.Paint(context, 13, Resource.Color.on_hero_muted, latin: true);
        var caption = WidgetText.Paint(context, 12, Resource.Color.on_hero_muted);
        var countdown = WidgetText.Paint(context, 19, Resource.Color.on_hero, bold: true);

        // Line boxes sized to the ink of every string each line can show (SPK-1's table), so no
        // line's descenders run into the next. The artboard's CSS line heights are shorter and let
        // Nastaliq overlap, e.g. عصر's tail over the time range.
        var titleBox = day.Moment is Moment.Makrooh ? MakroohTitle : Title;
        float labelH = Label.Height(label), titleH = titleBox.Height(title), badgeH = BadgeHeightEm * badge.TextSize;
        float rangeH = WidgetText.NormalLineHeight(range);
        float captionH = Caption.Height(caption), countdownH = Countdown.Height(countdown);

        // Natural size at full scale.
        float rowH = Math.Max(titleH, moment?.Badge == true ? badgeH : 0);
        float startH = moment is null ? 0 : labelH + rowH + rangeH;
        float endH = moment?.Caption is null ? 0 : captionH + countdownH;
        float topH = Math.Max(startH, endH);
        float trackTop = PadTop * dp + topH + (moment is null ? 0 : Gap * dp);
        float naturalH = trackTop + painter.BandHeight + painter.LabelHeight + PadBottom * dp;

        float badgeW = moment?.Badge == true ? WidgetText.Width(badge, context.GetString(Resource.String.makrooh_time)) + 2 * BadgePadding * dp : 0;
        float startW = moment is null ? 0 : Math.Max(Math.Max(WidgetText.Width(label, moment.Label),
            WidgetText.Width(title, moment.Title) + (badgeW > 0 ? BadgeGap * dp + badgeW : 0)), WidgetText.Width(range, moment.Range));
        float endW = moment?.Caption is null ? 0 : Math.Max(WidgetText.Width(caption, moment.Caption), WidgetText.Width(countdown, moment.Countdown ?? ""));
        float naturalW = 2 * PadSide * dp + startW + (endW > 0 ? ColumnGap * dp + endW : 0);

        // Shrink everything together if it doesn't fit; centre it vertically if there's room.
        float scale = Math.Min(1f, Math.Min(height / naturalH, width / naturalW));
        float w = width / scale, h = height / scale;
        float offsetY = Math.Max(0, (h - naturalH) / 2);

        var bitmap = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888!)!;
        bitmap.Density = (int)context.Resources.DisplayMetrics.DensityDpi;
        var canvas = new Canvas(bitmap);
        canvas.Scale(scale, scale);
        canvas.Translate(0, offsetY);

        float right = w - PadSide * dp, left = PadSide * dp, y = PadTop * dp;
        if (moment is not null)
        {
            // Start column (the right, in RTL): label, prayer and badge, range.
            DrawEnd(canvas, label, moment.Label, right, Label.Baseline(label, y));
            float rowTop = y + labelH;
            float titleW = WidgetText.Width(title, moment.Title);
            DrawEnd(canvas, title, moment.Title, right, titleBox.Baseline(title, rowTop + (rowH - titleH) / 2));
            if (moment.Badge)
            {
                float badgeRight = right - titleW - BadgeGap * dp, badgeTop = rowTop + (rowH - badgeH) / 2;
                using var fill = new Paint(PaintFlags.AntiAlias) { Color = new Color(context.GetColor(Resource.Color.makrooh)) };
                var radius = context.Resources.GetDimension(Resource.Dimension.corner_chip);
                canvas.DrawRoundRect(badgeRight - badgeW, badgeTop, badgeRight, badgeTop + badgeH, radius, radius, fill);
                DrawEnd(canvas, badge, context.GetString(Resource.String.makrooh_time), badgeRight - BadgePadding * dp,
                    WidgetText.Baseline(badge, badgeTop, badgeH));
            }
            DrawEnd(canvas, range, moment.Range, right, WidgetText.Baseline(range, rowTop + rowH, rangeH));

            // End column (the left): caption and countdown, left-aligned.
            if (moment.Caption is not null)
            {
                WidgetText.Draw(canvas, caption, moment.Caption, left, Caption.Baseline(caption, y));
                WidgetText.Draw(canvas, countdown, moment.Countdown ?? "", left, Countdown.Baseline(countdown, y + captionH));
            }
        }

        // The painter puts the node band HaloOverflow below the top it's given; the halo may overlap the gap, as in the CSS.
        painter.Draw(canvas, day.Progress, left, trackTop - painter.HaloOverflow, w - 2 * PadSide * dp, showLabels: true);

        description = moment?.Describe(context, day.Progress) ?? context.GetString(Resource.String.app_name);
        Log.Debug(WidgetScheduler.Tag, $"main widget {width}x{height}px scale {scale:0.00}");
        return bitmap;
    }

    /// <summary>Draws text with its right edge at <paramref name="right"/>: the start of a line in RTL.</summary>
    private static void DrawEnd(Canvas canvas, Paint paint, string text, float right, float baseline) =>
        WidgetText.Draw(canvas, paint, text, right - WidgetText.Width(paint, text), baseline);
}
