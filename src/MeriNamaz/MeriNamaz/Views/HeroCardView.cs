using Android.Content;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Android.Widget;
using MeriNamaz.Core;

namespace MeriNamaz.Views;

/// <summary>
/// The teal hero card on Today (Design Spec, "Today"; PRD widget table, top half): what is
/// happening now, its countdown, and the checkpoint track. Like a WPF UserControl: a layout
/// (<c>view_hero.xml</c>) plus one <see cref="Bind"/> method that maps a <see cref="DayView"/> onto it.
/// <list type="table">
/// <item><term>In a window</term><description>"موجودہ نماز" (or "موجودہ وقت" on an excused day), the prayer, its range, "ختم ہونے میں …"; the amber "مکروہ وقت" badge in the last 15 minutes of Asr.</description></item>
/// <item><term>Sunrise or zawal</term><description>"طلوعِ آفتاب" or "زوال", "مکروہ وقت", the period's range, "ختم ہونے میں …".</description></item>
/// <item><term>Gap</term><description>"اگلی نماز", ظہر, its range, "شروع ہونے میں …".</description></item>
/// <item><term>After midnight</term><description>"وقت ختم", عشاء, its range, "فجر شروع ہونے میں …" (open question; the plan's default).</description></item>
/// </list>
/// The sunrise/zawal and after-midnight layouts aren't drawn in the artboards; they follow the
/// same pattern (TASKS.md open decision 7).
/// </summary>
[Register("com.usamaaziz.merinamaz.HeroCardView")]
public class HeroCardView : LinearLayout
{
    private TextView _label = null!, _title = null!, _badge = null!, _range = null!, _caption = null!, _countdown = null!;
    private View _countdownBlock = null!, _info = null!, _summary = null!;
    private TextView _summaryCount = null!;
    private CheckpointTrackView _track = null!;

    public HeroCardView(Context context) : base(context) => Init();

    public HeroCardView(Context context, IAttributeSet? attrs) : base(context, attrs) => Init();

    protected HeroCardView(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer) { }

    private void Init()
    {
        Orientation = Orientation.Vertical;
        SetBackgroundResource(Resource.Drawable.bg_hero);
        var res = Resources!;
        SetPaddingRelative(
            res.GetDimensionPixelSize(Resource.Dimension.hero_padding_horizontal),
            res.GetDimensionPixelSize(Resource.Dimension.hero_padding_top),
            res.GetDimensionPixelSize(Resource.Dimension.hero_padding_horizontal),
            res.GetDimensionPixelSize(Resource.Dimension.hero_padding_bottom));
        LayoutInflater.From(Context)!.Inflate(Resource.Layout.view_hero, this, true);

        _info = FindViewById(Resource.Id.hero_info)!;
        _summary = FindViewById(Resource.Id.hero_summary)!;
        _summaryCount = FindViewById<TextView>(Resource.Id.hero_summary_count)!;
        _label = FindViewById<TextView>(Resource.Id.hero_label)!;
        _title = FindViewById<TextView>(Resource.Id.hero_title)!;
        _badge = FindViewById<TextView>(Resource.Id.hero_badge)!;
        _range = FindViewById<TextView>(Resource.Id.hero_range)!;
        _countdownBlock = FindViewById(Resource.Id.hero_countdown_block)!;
        _caption = FindViewById<TextView>(Resource.Id.hero_countdown_caption)!;
        _countdown = FindViewById<TextView>(Resource.Id.hero_countdown)!;
        _track = FindViewById<CheckpointTrackView>(Resource.Id.hero_track)!;
    }

    /// <summary>
    /// Shows a day. A past day has no moment: the card becomes "دن کا خلاصہ" with
    /// "5 میں سے N وقت پر" over a full track (PastDay artboard).
    /// </summary>
    public void Bind(DayView day)
    {
        _track.Progress = day.Progress;
        _badge.Visibility = ViewStates.Gone;
        _summary.Visibility = day.Moment is null ? ViewStates.Visible : ViewStates.Gone;
        // An excused past day has no count to show (every prayer is excused): just "عذر" (PAST-2).
        _summaryCount.Text = day.IsExcused
            ? UrduFormat.Name(PrayerStatus.Excused)
            : Context!.GetString(Resource.String.day_summary_count, Java.Lang.Integer.ValueOf(day.OnTimeCount));

        string? label, title, range, caption;
        switch (day.Moment)
        {
            case Moment.InWindow w:
                label = Text(day.IsExcused ? Resource.String.hero_current_excused : Resource.String.hero_current);
                title = UrduFormat.Name(w.Prayer);
                range = w.Window.Text;
                caption = Text(Resource.String.ends_in);
                _badge.Visibility = w.MakroohBadge && !day.IsExcused ? ViewStates.Visible : ViewStates.Gone;
                break;
            case Moment.Makrooh m:
                label = Text(m.Kind == MakroohKind.Sunrise ? Resource.String.makrooh_sunrise : Resource.String.makrooh_zawal);
                title = Text(Resource.String.makrooh_time);
                range = m.Period.Text;
                caption = Text(Resource.String.ends_in);
                break;
            case Moment.Gap g:
                label = Text(Resource.String.hero_next);
                title = UrduFormat.Name(g.Next);
                range = g.NextWindow.Text;
                caption = Text(Resource.String.starts_in);
                break;
            case Moment.AfterMidnight a:
                label = Text(Resource.String.hero_after_midnight);
                title = UrduFormat.Name(Prayer.Isha);
                range = a.IshaWindow.Text;
                caption = a.FajrStartsIn is null ? null : Text(Resource.String.fajr_starts_in);
                break;
            default:
                _info.Visibility = ViewStates.Gone;
                return;
        }

        _info.Visibility = ViewStates.Visible;
        _label.Text = label;
        _title.Text = title;
        _range.Text = range;
        _countdownBlock.Visibility = caption is null ? ViewStates.Gone : ViewStates.Visible;
        _caption.Text = caption;
        _countdown.Text = day.Moment.CountdownText;
    }

    private string Text(int id) => Context!.GetString(id);
}
