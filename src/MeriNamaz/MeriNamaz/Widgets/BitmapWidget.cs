using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using Android.Widget;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// A widget that is the teal card plus one image drawn in our process, which is every widget in
/// this app: a widget layout can't use our Nastaliq font (SPK-1), so all text and shapes are
/// painted into a bitmap. Subclasses only draw; this class sizes the bitmap to the widget,
/// sends it, and wires the tap to Today (WID-3). Like a template-method base controller.
/// </summary>
public abstract class BitmapWidget : AppWidget
{
    /// <summary>The card behind the image: <c>bg_widget</c> (28 dp corners) or <c>bg_widget_compact</c> (24 dp).</summary>
    protected virtual int Background => Resource.Drawable.bg_widget;

    /// <summary>Draws the whole card's content for <paramref name="day"/> into a bitmap of the given size in px.</summary>
    protected abstract Bitmap Draw(Context context, DayView day, int width, int height, out string description);

    protected sealed override void Update(Context context, AppWidgetManager manager, int[] ids)
    {
        var day = MainApplication.DayService.GetToday();
        foreach (var id in ids) Render(context, manager, id, day);
    }

    public sealed override void OnAppWidgetOptionsChanged(Context? context, AppWidgetManager? manager, int appWidgetId, Bundle? newOptions)
    {
        // Called when the widget is resized: draw again at the new size.
        if (context is null || manager is null) return;
        Render(context, manager, appWidgetId, MainApplication.DayService.GetToday());
    }

    private void Render(Context context, AppWidgetManager manager, int id, DayView day)
    {
        var (width, height) = WidgetSize.Portrait(context, manager, id);
        var bitmap = Draw(context, day, width, height, out var description);

        var views = new RemoteViews(context.PackageName, Resource.Layout.widget_bitmap);
        views.SetInt(Resource.Id.widget_root, "setBackgroundResource", Background);
        views.SetImageViewBitmap(Resource.Id.widget_image, bitmap);
        views.SetContentDescription(Resource.Id.widget_image, description);
        views.SetOnClickPendingIntent(Resource.Id.widget_root, WidgetLaunch.OpenToday(context, day));
        manager.UpdateAppWidget(id, views);
    }
}
