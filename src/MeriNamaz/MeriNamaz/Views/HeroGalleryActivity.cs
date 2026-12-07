#if DEBUG
using Android.Util;
using Android.Views;
using Android.Widget;
using MeriNamaz.Core;

namespace MeriNamaz.Views;

/// <summary>
/// Debug builds only: the hero card at one instant per moment state (TASKS.md TODAY-4), each from
/// its own fake service, so the app's state is untouched.
/// <code>adb shell am start -n com.usamaaziz.merinamaz/com.usamaaziz.merinamaz.HeroGalleryActivity</code>
/// </summary>
[Activity(Name = "com.usamaaziz.merinamaz.HeroGalleryActivity", Exported = true, Label = "Hero gallery")]
public class HeroGalleryActivity : AppActivity
{
    /// <summary>Caption, scenario, and the Okara time on 28 Nov to move to (null: the scenario's own).</summary>
    private static readonly (string Caption, string Scenario, TimeOnly? At)[] States =
    [
        ("Fajr 05:40", "asr-current", new TimeOnly(5, 40)),
        ("Sunrise makrooh 06:43", "sunrise-makrooh", null),
        ("Gap 08:38", "gap", null),
        ("Zawal makrooh 11:50", "zawal-makrooh", null),
        ("Zuhr 13:00", "asr-current", new TimeOnly(13, 0)),
        ("Asr 15:51", "asr-current", null),
        ("Asr + makrooh badge 16:54", "asr-makrooh", null),
        ("Maghrib 17:30", "asr-current", new TimeOnly(17, 30)),
        ("Isha 20:00", "asr-current", new TimeOnly(20, 0)),
        ("After midnight 00:30", "after-midnight", null),
        ("Excused, Asr 15:51", "excused", null),
    ];

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        int Dp(float v) => (int)TypedValue.ApplyDimension(ComplexUnitType.Dip, v, Resources!.DisplayMetrics);
        var list = new LinearLayout(this) { Orientation = Orientation.Vertical };
        list.SetPadding(Dp(18), Dp(18), Dp(18), Dp(18));

        foreach (var (caption, scenario, at) in States)
        {
            var fake = new FakeDayService();
            fake.LoadScenario(scenario);
            if (at is { } time)
                fake.Clock.Set(PakistanTime.At(FakeDayService.SampleDay, time));

            list.AddView(new TextView(this) { Text = caption, TextSize = 12 });
            var hero = new HeroCardView(this);
            hero.Bind(fake.GetToday());
            list.AddView(hero, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent)
            {
                BottomMargin = Dp(10),
            });
        }

        var scroll = new ScrollView(this) { FillViewport = true };
        scroll.AddView(list);
        SetContentView(scroll);
    }
}
#endif
