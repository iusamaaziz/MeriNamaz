using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using MeriNamaz.Core;

namespace MeriNamaz.Views;

/// <summary>
/// The bottom sheet that asks "{prayer} کب پڑھی؟" with "وقت پر پڑھی" / "قضا پڑھی" / "منسوخ" when a
/// prayer is recorded after its window (PRD, "Recording rules"; Main artboard). A platform
/// <see cref="Dialog"/> pinned to the bottom of the screen over a dimmed scrim, so no AndroidX
/// package is needed. Like a modal dialog in WPF, but the answer comes back through a callback.
/// </summary>
public sealed class LatePrayerSheet : Dialog
{
    private readonly PrayerRow _row;
    private readonly Action<LateAnswer> _answered;

    public LatePrayerSheet(Context context, PrayerRow row, Action<LateAnswer> answered) : base(context)
    {
        _row = row;
        _answered = answered;
    }

    /// <summary>The prayer this sheet asks about.</summary>
    public Prayer Prayer => _row.Prayer;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        RequestWindowFeature((int)WindowFeatures.NoTitle);
        SetContentView(Resource.Layout.sheet_late_prayer);

        var window = Window!;
        window.SetBackgroundDrawable(new ColorDrawable(Color.Transparent));
        window.SetLayout(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        window.SetGravity(GravityFlags.Bottom);
        window.SetDimAmount(0.45f); // the artboard's scrim: rgba(10, 20, 18, .45)
        window.DecorView.LayoutDirection = Android.Views.LayoutDirection.Rtl;

        var context = Context!;
        FindViewById<TextView>(Resource.Id.sheet_title)!.Text =
            context.GetString(Resource.String.sheet_title, new Java.Lang.String(_row.Name));
        FindViewById<TextView>(Resource.Id.sheet_subtitle)!.Text =
            context.GetString(Resource.String.sheet_subtitle, new Java.Lang.String(_row.Name),
                new Java.Lang.String(UrduFormat.Time(_row.Window.End)));

        FindViewById(Resource.Id.sheet_on_time)!.Click += (_, _) => Answer(LateAnswer.OnTime);
        FindViewById(Resource.Id.sheet_qaza)!.Click += (_, _) => Answer(LateAnswer.Qaza);
        FindViewById(Resource.Id.sheet_cancel)!.Click += (_, _) => Dismiss();
    }

    private void Answer(LateAnswer answer)
    {
        Dismiss();
        _answered(answer);
    }
}
