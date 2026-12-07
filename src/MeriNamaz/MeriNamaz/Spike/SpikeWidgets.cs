// SPK-1 spike (throwaway): two widgets that render Nastaliq in RemoteViews, so we can check for
// clipping on a real launcher. Tapping a widget cycles its layout variant; adb can pick one:
//   adb shell am broadcast -n com.usamaaziz.merinamaz/.SpikeMainWidget -a com.usamaaziz.merinamaz.SPIKE_VARIANT --ei v 1
// Remove before M5 (see docs/spikes/nastaliq-widget.md).
//
// .NET view: an AppWidgetProvider is a BroadcastReceiver (think of a message handler) that the
// launcher's widget host calls; it never draws. It sends a RemoteViews, a serialisable description
// of a layout plus setter calls, which the launcher's process inflates and draws.

using Android.Appwidget;
using Android.Content;
using Android.Util;
using Android.Widget;

namespace MeriNamaz.Spike;

public abstract class SpikeWidget : Widgets.AppWidget
{
    public const string ActionVariant = "com.usamaaziz.merinamaz.SPIKE_VARIANT";
    private const string Tag = "MeriNamaz.Spike";

    protected abstract string Key { get; }
    protected abstract (string Name, int Layout)[] Variants { get; }

    /// <summary>Draws the text into a bitmap layout for a widget of the given size in dp, and
    /// returns the text scale it needed to fit.</summary>
    protected abstract float FillBitmaps(Context context, RemoteViews views, int widthDp, int heightDp);

    protected override void Update(Context context, AppWidgetManager manager, int[] ids)
    {
        foreach (var id in ids) Render(context, manager, id);
    }

    public override void OnAppWidgetOptionsChanged(Context? context, AppWidgetManager? manager, int appWidgetId, Bundle? newOptions)
    {
        if (context is null || manager is null) return;
        Render(context, manager, appWidgetId);
    }

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is not null && intent?.Action == ActionVariant)
        {
            var prefs = context.GetSharedPreferences("spike", FileCreationMode.Private)!;
            var current = prefs.GetInt(Key, 1);
            var next = intent.HasExtra("v") ? intent.GetIntExtra("v", 0) : (current + 1) % Variants.Length;
            prefs.Edit()!.PutInt(Key, Math.Clamp(next, 0, Variants.Length - 1))!.Apply();
            var manager = AppWidgetManager.GetInstance(context)!;
            var ids = manager.GetAppWidgetIds(new ComponentName(context, Java.Lang.Class.FromType(GetType())))!;
            foreach (var id in ids) Render(context, manager, id);
            return;
        }
        base.OnReceive(context, intent);
    }

    private void Render(Context context, AppWidgetManager manager, int id)
    {
        var prefs = context.GetSharedPreferences("spike", FileCreationMode.Private)!;
        var index = Math.Clamp(prefs.GetInt(Key, 1), 0, Variants.Length - 1);
        var (name, layout) = Variants[index];

        // The launcher reports the widget's size range in dp: min is portrait width x landscape height.
        var o = manager.GetAppWidgetOptions(id)!;
        int minW = o.GetInt(AppWidgetManager.OptionAppwidgetMinWidth), minH = o.GetInt(AppWidgetManager.OptionAppwidgetMinHeight);
        int maxW = o.GetInt(AppWidgetManager.OptionAppwidgetMaxWidth), maxH = o.GetInt(AppWidgetManager.OptionAppwidgetMaxHeight);
        var scale = context.Resources!.Configuration!.FontScale;
        var views = new RemoteViews(context.PackageName, layout);
        // In portrait the widget is minW wide and maxH tall.
        SpikeText.Bytes = 0;
        var fit = name == "bitmap" ? FillBitmaps(context, views, minW, maxH) : 1f;
        var text = $"{index}:{name} {minW}-{maxW}x{minH}-{maxH}dp font {scale:0.##} fit {fit:0.00} {SpikeText.Bytes / 1024} KB";
        Log.Info(Tag, $"{Key} widget {id}: {text}");

        views.SetTextViewText(Resource.Id.spike_tag, text);

        var tap = new Intent(context, GetType()).SetAction(ActionVariant);
        var flags = PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable;
        views.SetOnClickPendingIntent(Resource.Id.spike_root, PendingIntent.GetBroadcast(context, Key.GetHashCode(), tap, flags));
        manager.UpdateAppWidget(id, views);
    }
}

[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.SpikeMainWidget", Label = "Spike 4×2", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/spike_main_info")]
public sealed class SpikeMainWidget : SpikeWidget
{
    protected override string Key => "main";
    protected override (string, int)[] Variants =>
    [
        ("textview", Resource.Layout.spike_widget_main_textview),
        ("bitmap", Resource.Layout.spike_widget_main_bitmap),
    ];

    // Minimum boxes (em above/below the baseline) come from the ink of every string each slot can
    // show, measured with HarfBuzz; see docs/spikes/nastaliq-widget.md.
    private static readonly TextSlot Label = new(12, false, Resource.Color.on_hero_muted, 1.50f, 0.35f);
    private static readonly TextSlot Title = new(24, true, Resource.Color.on_hero, 1.60f, 0.55f);
    private static readonly TextSlot Badge = new(12, false, Resource.Color.on_makrooh, 1.70f, 0.30f);
    private static readonly TextSlot Range = new(13, false, Resource.Color.on_hero_muted, 0.95f, 0.25f, Latin: true);
    private static readonly TextSlot LeftLabel = new(12, false, Resource.Color.on_hero_muted, 1.45f, 0.65f);
    private static readonly TextSlot Countdown = new(19, true, Resource.Color.on_hero, 2.05f, 0.15f);
    private static readonly TextSlot NodeLabel = new(12, false, Resource.Color.checkpoint_label, 1.45f, 0.50f);

    private static readonly string[] Names = ["فجر", "ظہر", "عصر", "مغرب", "عشاء"];
    private const string RangeText = "\u20662:45 – 5:03\u2069";

    protected override float FillBitmaps(Context context, RemoteViews views, int widthDp, int heightDp)
    {
        var d = context.Resources!.DisplayMetrics!.Density;
        // Fixed parts in dp: padding 12 + 8, gap 6, checkpoint row 48; sides 18 + 18, badge margin 8 + padding 20, column gap 12.
        float Fit(float scale)
        {
            int H(string t, TextSlot s) => SpikeText.Measure(context, t, s, scale).Height;
            int W(string t, TextSlot s) => SpikeText.Measure(context, t, s, scale).Width;
            var leftCol = H("اگلی نماز", Label) + Math.Max(H("فجر", Title), H("مکروہ وقت", Badge)) + H(RangeText, Range);
            var rightCol = H("ختم ہونے میں", LeftLabel) + H("3 گھنٹے 20 منٹ", Countdown);
            var height = (20 + 6 + 48) * d + Math.Max(leftCol, rightCol) + H("فجر", NodeLabel);
            var width = (36 + 28 + 12) * d + W("فجر", Title) + W("مکروہ وقت", Badge) + W("3 گھنٹے 20 منٹ", Countdown);
            return Math.Max(height / (heightDp * d), width / (widthDp * d));
        }
        var fit = Math.Min(1f, 1f / Fit(1f));
        if (fit < 1f) fit = Math.Min(fit, fit / Fit(fit)); // boxes grow by whole pixels; correct once

        void Set(int id, string text, TextSlot slot)
        {
            views.SetImageViewBitmap(id, SpikeText.Render(context, text, slot, fit));
            views.SetContentDescription(id, text);
        }
        Set(Resource.Id.spike_label, "اگلی نماز", Label);
        Set(Resource.Id.spike_title, "فجر", Title);
        Set(Resource.Id.spike_badge, "مکروہ وقت", Badge);
        Set(Resource.Id.spike_range, RangeText, Range);
        Set(Resource.Id.spike_left_label, "ختم ہونے میں", LeftLabel);
        Set(Resource.Id.spike_countdown, "3 گھنٹے 20 منٹ", Countdown);
        int[] nodes = [Resource.Id.spike_n0, Resource.Id.spike_n1, Resource.Id.spike_n2, Resource.Id.spike_n3, Resource.Id.spike_n4];
        for (var i = 0; i < 5; i++) Set(nodes[i], Names[i], NodeLabel);
        return fit;
    }
}

[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.SpikeCompactCWidget", Label = "Spike 4×1", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/spike_c_info")]
public sealed class SpikeCompactCWidget : SpikeWidget
{
    protected override string Key => "c";
    protected override (string, int)[] Variants =>
    [
        ("textview", Resource.Layout.spike_widget_c_textview),
        ("bitmap", Resource.Layout.spike_widget_c_bitmap),
    ];

    private static readonly TextSlot Title = new(20, true, Resource.Color.on_hero, 1.60f, 0.55f);
    private static readonly TextSlot Range = new(11, false, Resource.Color.on_hero_muted, 0.95f, 0.25f, Latin: true);
    private static readonly TextSlot LeftLabel = new(11, false, Resource.Color.on_hero_muted, 1.45f, 0.65f);
    private static readonly TextSlot Countdown = new(15, true, Resource.Color.on_hero, 2.05f, 0.15f);
    private const string RangeText = "\u20662:45 – 5:03\u2069";

    protected override float FillBitmaps(Context context, RemoteViews views, int widthDp, int heightDp)
    {
        var d = context.Resources!.DisplayMetrics!.Density;
        // Fixed parts in dp: padding 6 + 6; sides 18 + 18, dot line at least 60 plus margins 24.
        float Fit(float scale)
        {
            (int W, int H) M(string t, TextSlot s) => SpikeText.Measure(context, t, s, scale);
            var leftCol = M("فجر", Title).H + M(RangeText, Range).H;
            var rightCol = M("ختم ہونے میں", LeftLabel).H + M("3 گھنٹے 20 منٹ", Countdown).H;
            var height = 12 * d + Math.Max(leftCol, rightCol);
            var width = (36 + 60 + 24) * d + Math.Max(M("فجر", Title).W, M(RangeText, Range).W)
                        + Math.Max(M("ختم ہونے میں", LeftLabel).W, M("3 گھنٹے 20 منٹ", Countdown).W);
            return Math.Max(height / (heightDp * d), width / (widthDp * d));
        }
        var fit = Math.Min(1f, 1f / Fit(1f));
        if (fit < 1f) fit = Math.Min(fit, fit / Fit(fit));

        void Set(int id, string text, TextSlot slot)
        {
            views.SetImageViewBitmap(id, SpikeText.Render(context, text, slot, fit));
            views.SetContentDescription(id, text);
        }
        Set(Resource.Id.spike_title, "فجر", Title);
        Set(Resource.Id.spike_range, RangeText, Range);
        Set(Resource.Id.spike_left_label, "ختم ہونے میں", LeftLabel);
        Set(Resource.Id.spike_countdown, "3 گھنٹے 20 منٹ", Countdown);
        return fit;
    }
}

/// <summary>Asks the launcher to pin a spike widget (shows the system "Add to home screen" sheet):
/// <c>adb shell am start -n com.usamaaziz.merinamaz/.SpikePinActivity --es which main|c|com.usamaaziz.merinamaz.MainWidget</c></summary>
[Activity(Name = "com.usamaaziz.merinamaz.SpikePinActivity", Exported = true, NoHistory = true)]
public sealed class SpikePinActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // "main" or "c" for the spike widgets, or a provider's Java name, e.g. com.usamaaziz.merinamaz.SegmentWidget.
        var which = Intent?.GetStringExtra("which") ?? "main";
        var component = which switch
        {
            "c" => new ComponentName(this, Java.Lang.Class.FromType(typeof(SpikeCompactCWidget))),
            "main" => new ComponentName(this, Java.Lang.Class.FromType(typeof(SpikeMainWidget))),
            _ => new ComponentName(PackageName!, which),
        };
        var manager = AppWidgetManager.GetInstance(this)!;
        var ok = manager.IsRequestPinAppWidgetSupported && manager.RequestPinAppWidget(component, null, null);
        Log.Info("MeriNamaz.Spike", $"pin {component.ClassName}: {ok}");
        Finish();
    }
}
