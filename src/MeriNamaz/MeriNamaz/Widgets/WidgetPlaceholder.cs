using Android.Content;
using Android.Graphics;

namespace MeriNamaz.Widgets;

/// <summary>
/// What every widget shows before onboarding (TASKS.md WID-9): the app's name and "ایپ کھولیں"
/// (open the app), centred on the card. Tapping it opens the app, which starts onboarding.
/// </summary>
public static class WidgetPlaceholder
{
    private const float TitleSp = 20, ActionSp = 13, PadDp = 12;
    private static readonly WidgetText.Box TitleBox = new(1.50f, 0.50f);  // میری نماز
    private static readonly WidgetText.Box ActionBox = new(1.20f, 0.70f); // ایپ کھولیں

    public static Bitmap Draw(Context context, int width, int height, out string description)
    {
        var title = WidgetText.Paint(context, TitleSp, Resource.Color.on_hero, bold: true);
        var action = WidgetText.Paint(context, ActionSp, Resource.Color.on_hero_muted);
        var name = context.GetString(Resource.String.app_name);
        var open = context.GetString(Resource.String.widget_open_app);
        var dp = context.Resources!.DisplayMetrics!.Density;

        float titleH = TitleBox.Height(title), actionH = ActionBox.Height(action);
        var designW = 2 * PadDp * dp + Math.Max(WidgetText.InkWidth(title, name), WidgetText.InkWidth(action, open));
        var designH = 2 * PadDp * dp + titleH + actionH;

        var bitmap = CompactParts.Frame(context, width, height, designW, designH, (canvas, w, h) =>
        {
            var top = (h - titleH - actionH) / 2;
            WidgetText.Draw(canvas, title, name, (w - WidgetText.Width(title, name)) / 2, TitleBox.Baseline(title, top));
            WidgetText.Draw(canvas, action, open, (w - WidgetText.Width(action, open)) / 2, ActionBox.Baseline(action, top + titleH));
        });
        description = $"{name}۔ {open}";
        return bitmap;
    }
}
