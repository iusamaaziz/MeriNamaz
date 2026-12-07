#if DEBUG
using Android.Util;
using Android.Views;
using Android.Widget;
using MeriNamaz.Core;

namespace MeriNamaz.Views;

/// <summary>
/// Debug builds only: the checkpoint track in the UI-2 scenarios it must draw (TASKS.md TODAY-3),
/// each on a hero-coloured card, with names (as on the hero) and without (as on a widget).
/// Each uses its own fake service, so the app's state is untouched.
/// <code>adb shell am start -n com.usamaaziz.merinamaz/com.usamaaziz.merinamaz.TrackGalleryActivity</code>
/// </summary>
[Activity(Name = "com.usamaaziz.merinamaz.TrackGalleryActivity", Exported = true, Label = "Track gallery")]
public class TrackGalleryActivity : AppActivity
{
    private static readonly string[] Scenarios = ["asr-current", "gap", "excused", "after-midnight", "all-done", "isha-recorded"];

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        float Dp(float v) => TypedValue.ApplyDimension(ComplexUnitType.Dip, v, Resources!.DisplayMetrics);
        var list = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var pad = (int)Dp(18);
        list.SetPadding(pad, pad, pad, pad);

        foreach (var name in Scenarios)
        {
            var fake = new FakeDayService();
            fake.LoadScenario(name);
            var progress = fake.GetToday().Progress;

            list.AddView(new TextView(this) { Text = name, TextSize = 12 });
            foreach (var labels in new[] { true, false })
            {
                var card = new FrameLayout(this);
                card.SetBackgroundResource(Resource.Drawable.bg_hero);
                card.SetPadding((int)Dp(18), (int)Dp(8), (int)Dp(18), (int)Dp(8));
                card.AddView(new CheckpointTrackView(this) { Progress = progress, ShowLabels = labels });
                var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent)
                {
                    BottomMargin = (int)Dp(8),
                };
                list.AddView(card, lp);
            }
        }

        SetContentView(new ScrollView(this) { FillViewport = true }.Also(s => s.AddView(list)));
    }
}

internal static class ViewExtensions
{
    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}
#endif
