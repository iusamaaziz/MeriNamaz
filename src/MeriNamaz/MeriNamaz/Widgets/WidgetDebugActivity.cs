#if DEBUG
using Android.Appwidget;
using Android.Content;
using Android.Util;
using MeriNamaz.Core;

namespace MeriNamaz.Widgets;

/// <summary>
/// Debug builds only: widget chores from adb that need an activity in front.
/// <code>
/// # Ask the launcher to add a widget (shows its "Add to home screen" sheet):
/// adb shell am start -n com.usamaaziz.merinamaz/.WidgetDebugActivity --es pin RingWidget
/// # Draw the picker preview images on the asr-current sample into the app's external files folder:
/// adb shell am start -n com.usamaaziz.merinamaz/.WidgetDebugActivity --es previews 1
/// adb pull /sdcard/Android/data/com.usamaaziz.merinamaz/files/previews
/// </code>
/// The previews become <c>Resources/drawable-nodpi/widget_preview_*.png</c>: the picker shows
/// them without running our code, which is the only way to show Nastaliq there.
/// </summary>
[Activity(Name = "com.usamaaziz.merinamaz.WidgetDebugActivity", Exported = true, NoHistory = true)]
public sealed class WidgetDebugActivity : Activity
{
    private const string Tag = "MeriNamaz.Widgets";

    /// <summary>Each widget with its preview's file name and the artboard's size in dp.</summary>
    private static readonly (Func<BitmapWidget> Create, string Name, float Width, float Height)[] Previews =
    [
        (() => new MainWidget(), "main", 380, 200),
        (() => new SegmentWidget(), "segment", 380, 140),
        (() => new PillsWidget(), "pills", 380, 128),
        (() => new DotsWidget(), "dots", 380, 84),
        (() => new RingWidget(), "ring", 170, 170),
        (() => new TimeLeftWidget(), "time_left", 84, 84),
    ];

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (Intent?.GetStringExtra("pin") is { } provider) Pin(provider);
        if (Intent?.HasExtra("previews") == true) ExportPreviews();
        Finish();
    }

    private void Pin(string provider)
    {
        var component = new ComponentName(PackageName!, $"{PackageName}.{provider}");
        var manager = AppWidgetManager.GetInstance(this)!;
        var ok = manager.IsRequestPinAppWidgetSupported && manager.RequestPinAppWidget(component, null, null);
        Log.Info(Tag, $"pin {component.ClassName}: {ok}");
    }

    private void ExportPreviews()
    {
        // The sample is the artboard's moment: Asr current, Fajr on time, Zuhr missed.
        var sample = new FakeDayService();
        sample.LoadScenario("asr-current");
        var day = sample.GetToday();

        var folder = new Java.IO.File(GetExternalFilesDir(null), "previews");
        folder.Mkdirs();
        foreach (var (create, name, width, height) in Previews)
        {
            using var widget = create();
            using var bitmap = widget.Preview(this, day, width, height);
            var path = Path.Combine(folder.AbsolutePath, $"widget_preview_{name}.png");
            using (var file = File.Create(path))
                bitmap.Compress(Android.Graphics.Bitmap.CompressFormat.Png!, 100, file);
            Log.Info(Tag, $"preview {path} {bitmap.Width}x{bitmap.Height}");
        }
    }
}
#endif
