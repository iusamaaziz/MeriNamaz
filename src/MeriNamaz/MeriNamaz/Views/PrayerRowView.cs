using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Android.Widget;
using MeriNamaz.Core;
using Color = Android.Graphics.Color;

namespace MeriNamaz.Views;

/// <summary>
/// One row under "آج کی نمازیں" (Design Spec, "Today"): status dot, name and range, and on the
/// left the control that <see cref="PrayerRow.Action"/> names:
/// <list type="bullet">
/// <item><see cref="RowAction.Record"/>: the teal "نماز ادا کی" button.</item>
/// <item><see cref="RowAction.RecordLate"/>: the status chip and an outlined "ادا کر لی".</item>
/// <item><see cref="RowAction.Undo"/>: the status chip and a "واپس" link.</item>
/// <item><see cref="RowAction.None"/>: the status chip only ("باقی", a past day, an excused day).</item>
/// </list>
/// Row, dot and chip colours come from the status set in <c>colors.xml</c>
/// (<c>status_&lt;status&gt;_row_fill</c> and so on), drawn as shapes in code so one layout serves
/// all six statuses. A tap raises <see cref="ActionTapped"/>; the screen decides what it does.
/// </summary>
[Register("com.usamaaziz.merinamaz.PrayerRowView")]
public class PrayerRowView : LinearLayout
{
    private View _dot = null!;
    private TextView _name = null!, _range = null!, _chip = null!, _undo = null!;
    private Button _record = null!, _recordLate = null!;
    private PrayerRow? _row;

    public PrayerRowView(Context context) : base(context) => Init();

    public PrayerRowView(Context context, IAttributeSet? attrs) : base(context, attrs) => Init();

    protected PrayerRowView(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer) { }

    /// <summary>A tap on the row's button or link, with the prayer and what the control does.</summary>
    public event Action<Prayer, RowAction>? ActionTapped;

    /// <summary>The row shown, if any.</summary>
    public PrayerRow? Row => _row;

    private void Init()
    {
        Orientation = Android.Widget.Orientation.Horizontal;
        SetGravity(GravityFlags.CenterVertical);
        var res = Resources!;
        SetPaddingRelative(
            res.GetDimensionPixelSize(Resource.Dimension.row_padding_horizontal),
            res.GetDimensionPixelSize(Resource.Dimension.row_padding_vertical),
            res.GetDimensionPixelSize(Resource.Dimension.row_padding_horizontal),
            res.GetDimensionPixelSize(Resource.Dimension.row_padding_vertical));
        LayoutInflater.From(Context)!.Inflate(Resource.Layout.view_prayer_row, this, true);

        _dot = FindViewById(Resource.Id.row_dot)!;
        _name = FindViewById<TextView>(Resource.Id.row_name)!;
        _range = FindViewById<TextView>(Resource.Id.row_range)!;
        _chip = FindViewById<TextView>(Resource.Id.row_chip)!;
        _undo = FindViewById<TextView>(Resource.Id.row_undo)!;
        _record = FindViewById<Button>(Resource.Id.row_record)!;
        _recordLate = FindViewById<Button>(Resource.Id.row_record_late)!;

        _undo.PaintFlags |= PaintFlags.UnderlineText;
        _record.Background = Pill(Resource.Color.primary, fill: true, pressed: Resource.Color.primary_pressed);
        _recordLate.Background = Pill(Resource.Color.status_missed_chip_text, fill: false);

        _record.Click += (_, _) => Raise(RowAction.Record);
        _recordLate.Click += (_, _) => Raise(RowAction.RecordLate);
        _undo.Click += (_, _) => Raise(RowAction.Undo);
    }

    /// <summary>Shows a row. <paramref name="isExcused"/> uses the excused name colour and shorter row.</summary>
    public void Bind(PrayerRow row, bool isExcused)
    {
        _row = row;
        var set = StatusSet.For(row.Status);
        var res = Resources!;

        Background = RowBackground(set, row.IsCurrent && !isExcused);
        SetMinimumHeight(res.GetDimensionPixelSize(isExcused ? Resource.Dimension.row_min_height_excused : Resource.Dimension.row_min_height));
        _dot.Background = new GradientDrawable().Also(d => { d.SetShape(ShapeType.Oval); d.SetColor(C(set.Dot)); });

        _name.Text = row.Name;
        _name.SetTextColor(C(isExcused ? Resource.Color.status_excused_name : Resource.Color.ink));
        _range.Text = row.Window.Text;

        // The chip shows the status, except where the teal button already says it all.
        var showChip = row.Action != RowAction.Record;
        _chip.Visibility = showChip ? ViewStates.Visible : ViewStates.Gone;
        _chip.Text = row.StatusText;
        _chip.SetTextColor(C(set.ChipText));
        _chip.Background = new GradientDrawable().Also(d =>
        {
            d.SetCornerRadius(res.GetDimension(Resource.Dimension.corner_chip));
            d.SetColor(C(set.ChipFill));
        });

        _record.Visibility = row.Action == RowAction.Record ? ViewStates.Visible : ViewStates.Gone;
        _recordLate.Visibility = row.Action == RowAction.RecordLate ? ViewStates.Visible : ViewStates.Gone;
        _undo.Visibility = row.Action == RowAction.Undo ? ViewStates.Visible : ViewStates.Gone;

        ContentDescription = $"{row.Name}، {row.StatusText}";
    }

    private void Raise(RowAction action)
    {
        if (_row is { } row && row.Action == action)
            ActionTapped?.Invoke(row.Prayer, action);
    }

    private Drawable RowBackground(StatusSet set, bool current)
    {
        var res = Resources!;
        var shape = new GradientDrawable();
        shape.SetCornerRadius(res.GetDimension(Resource.Dimension.corner_row));
        shape.SetColor(C(set.RowFill));
        shape.SetStroke(res.GetDimensionPixelSize(current ? Resource.Dimension.border_current_row : Resource.Dimension.border), C(set.RowBorder));
        return shape;
    }

    /// <summary>A round-ended button shape: filled, or white with a 1 dp outline; with a ripple.</summary>
    private Drawable Pill(int colorId, bool fill, int? pressed = null)
    {
        var res = Resources!;
        var shape = new GradientDrawable();
        shape.SetCornerRadius(res.GetDimension(Resource.Dimension.corner_pill_button));
        if (fill)
        {
            shape.SetColor(C(colorId));
        }
        else
        {
            shape.SetColor(C(Resource.Color.card));
            shape.SetStroke(res.GetDimensionPixelSize(Resource.Dimension.border), C(colorId));
        }

        var ripple = ColorStateList.ValueOf(C(pressed ?? Resource.Color.ripple));
        return new RippleDrawable(ripple, shape, null);
    }

    private Color C(int id) => new(Context!.GetColor(id));

    /// <summary>The colour resources of one status (Design Spec status table).</summary>
    private readonly record struct StatusSet(int Dot, int RowFill, int RowBorder, int ChipFill, int ChipText)
    {
        public static StatusSet For(PrayerStatus status) => status switch
        {
            PrayerStatus.OnTime => new(Resource.Color.status_ontime_dot, Resource.Color.status_ontime_row_fill,
                Resource.Color.status_ontime_row_border, Resource.Color.status_ontime_chip_fill, Resource.Color.status_ontime_chip_text),
            PrayerStatus.Qaza => new(Resource.Color.status_qaza_dot, Resource.Color.status_qaza_row_fill,
                Resource.Color.status_qaza_row_border, Resource.Color.status_qaza_chip_fill, Resource.Color.status_qaza_chip_text),
            PrayerStatus.Missed => new(Resource.Color.status_missed_dot, Resource.Color.status_missed_row_fill,
                Resource.Color.status_missed_row_border, Resource.Color.status_missed_chip_fill, Resource.Color.status_missed_chip_text),
            PrayerStatus.Current => new(Resource.Color.status_current_dot, Resource.Color.status_current_row_fill,
                Resource.Color.status_current_row_border, Resource.Color.status_current_chip_fill, Resource.Color.status_current_chip_text),
            PrayerStatus.Excused => new(Resource.Color.status_excused_dot, Resource.Color.status_excused_row_fill,
                Resource.Color.status_excused_row_border, Resource.Color.status_excused_chip_fill, Resource.Color.status_excused_chip_text),
            _ => new(Resource.Color.status_upcoming_dot, Resource.Color.status_upcoming_row_fill,
                Resource.Color.status_upcoming_row_border, Resource.Color.status_upcoming_chip_fill, Resource.Color.status_upcoming_chip_text),
        };
    }
}

internal static class ObjectExtensions
{
    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}
