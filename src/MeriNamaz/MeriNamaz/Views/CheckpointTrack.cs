using Android.Content;
using Android.Graphics;
using Android.Runtime;
using Android.Util;
using Android.Views;
using MeriNamaz.Core;
using Color = Android.Graphics.Color;
using Path = Android.Graphics.Path;

namespace MeriNamaz.Views;

/// <summary>
/// Draws the five-checkpoint track (PRD, "Home-screen widget", bottom half) onto any
/// <see cref="Canvas"/>: the hero card's <see cref="CheckpointTrackView"/> now, and a widget
/// bitmap later (WID-8, and WID-2 since widget text is drawn to bitmaps). Think of it as the
/// <c>OnPaint</c> body of a WinForms control, pulled out so it can also paint onto an image.
/// <para>
/// Geometry follows the Main artboard, in dp: five 52 dp columns spread edge to edge, Fajr on the
/// right; a 4 dp track 24 dp from the top joins the column centres; nodes are 36 dp circles with a
/// 2 dp border in the hero colour, and the current one is 44 dp, white or its status colour, with a
/// 3 dp mint ring and a 5 dp soft halo; names sit under the 48 dp node band.
/// </para>
/// </summary>
public sealed class CheckpointTrackPainter
{
    private const float ColumnDp = 52, BandDp = 48, TrackDp = 4, NodeDp = 36, CurrentNodeDp = 44,
        BorderDp = 2, RingDp = 3, HaloDp = 5, CurrentDotDp = 12;

    private readonly float _dp;
    private readonly Paint _fill = new(PaintFlags.AntiAlias);
    private readonly Paint _stroke = new(PaintFlags.AntiAlias);
    private readonly Paint _label = new(PaintFlags.AntiAlias | PaintFlags.SubpixelText) { TextAlign = Paint.Align.Center };
    private readonly Color _hero, _track, _fillColor, _ring, _halo, _currentDot, _upcomingOutline, _labelColor, _labelExcused;
    private readonly Dictionary<PrayerStatus, Color> _status = [];

    public CheckpointTrackPainter(Context context)
    {
        var res = context.Resources!;
        _dp = res.DisplayMetrics!.Density;
        Color C(int id) => new(context.GetColor(id));

        _hero = C(Resource.Color.hero);
        _track = C(Resource.Color.track);
        _fillColor = C(Resource.Color.on_hero);
        _ring = C(Resource.Color.ring);
        _halo = C(Resource.Color.current_halo);
        _currentDot = C(Resource.Color.primary);
        _upcomingOutline = C(Resource.Color.status_upcoming_checkpoint_outline);
        _labelColor = C(Resource.Color.checkpoint_label);
        _labelExcused = C(Resource.Color.checkpoint_label_excused);
        _status[PrayerStatus.Upcoming] = C(Resource.Color.status_upcoming_checkpoint);
        _status[PrayerStatus.Current] = C(Resource.Color.status_current_checkpoint);
        _status[PrayerStatus.OnTime] = C(Resource.Color.status_ontime_checkpoint);
        _status[PrayerStatus.Qaza] = C(Resource.Color.status_qaza_checkpoint);
        _status[PrayerStatus.Missed] = C(Resource.Color.status_missed_checkpoint);
        _status[PrayerStatus.Excused] = C(Resource.Color.status_excused_checkpoint);

        _stroke.SetStyle(Paint.Style.Stroke);
        _stroke.StrokeCap = Paint.Cap.Round;
        _stroke.StrokeJoin = Paint.Join.Round;
        _label.SetTypeface(res.GetFont(Resource.Font.urdu_regular));
        _label.TextSize = TypedValue.ApplyDimension(ComplexUnitType.Sp, 12, res.DisplayMetrics);
    }

    /// <summary>Height in px of the band the nodes sit in.</summary>
    public float BandHeight => BandDp * _dp;

    /// <summary>
    /// How far the current node's halo reaches past the 48 dp band, above and below (3 dp). In the
    /// artboard it's a CSS box-shadow that overflows; a view has to make room for it.
    /// </summary>
    public float HaloOverflow => (CurrentNodeDp / 2 + HaloDp - BandDp / 2) * _dp;

    /// <summary>Height in px of the names under the nodes: Nastaliq's full line box, so nothing clips.</summary>
    public float LabelHeight
    {
        get
        {
            var m = _label.GetFontMetrics()!;
            return m.Descent - m.Ascent;
        }
    }

    /// <summary>The full height for a given width: the node band, plus the names when shown.</summary>
    public float HeightFor(bool showLabels) => 2 * HaloOverflow + BandHeight + (showLabels ? LabelHeight : 0);

    /// <summary>
    /// Draws the track into <paramref name="width"/> px starting at (<paramref name="left"/>,
    /// <paramref name="top"/>). Names are drawn only when <paramref name="showLabels"/> is set (the
    /// hero shows them; the widgets don't), and never on an excused day's widget.
    /// </summary>
    public void Draw(Canvas canvas, DayProgress progress, float left, float top, float width, bool showLabels)
    {
        // The current node's halo is 2 dp wider than its column; inset so it isn't cut at the ends.
        var inset = Math.Max(0, CurrentNodeDp / 2 + HaloDp - ColumnDp / 2) * _dp;
        left += inset;
        width -= 2 * inset;
        var column = ColumnDp * _dp;
        var span = width - column;                       // distance from Fajr's centre to Isha's
        float CenterX(int index) => left + width - column / 2 - span * index / 4f; // Fajr on the right
        top += HaloOverflow;
        var cy = top + BandHeight / 2;

        // Track: unfilled from Fajr to Isha, then filled from Fajr up to FillsTo.
        var half = TrackDp * _dp / 2;
        _fill.Color = _track;
        canvas.DrawRoundRect(CenterX(4), cy - half, CenterX(0), cy + half, half, half, _fill);
        if (progress.FillsTo > Prayer.Fajr)
        {
            _fill.Color = _fillColor;
            canvas.DrawRoundRect(CenterX((int)progress.FillsTo), cy - half, CenterX(0), cy + half, half, half, _fill);
        }

        var excused = progress.Nodes.All(n => n.Status == PrayerStatus.Excused);
        for (var i = 0; i < progress.Nodes.Count; i++)
        {
            var node = progress.Nodes[i];
            DrawNode(canvas, node, CenterX(i), cy);

            if (showLabels)
            {
                _label.Color = excused ? _labelExcused : _labelColor;
                var baseline = top + BandHeight - _label.GetFontMetrics()!.Ascent;
                canvas.DrawText(UrduFormat.Name(node.Prayer), CenterX(i), baseline, _label);
            }
        }
    }

    private void DrawNode(Canvas canvas, ProgressNode node, float cx, float cy)
    {
        var current = node.IsCurrent || node.Status == PrayerStatus.Current;
        if (current && node.Status != PrayerStatus.Excused)
        {
            var r = CurrentNodeDp * _dp / 2;
            _fill.Color = _halo;
            canvas.DrawCircle(cx, cy, r + HaloDp * _dp, _fill);
            _fill.Color = _status[node.Status];
            canvas.DrawCircle(cx, cy, r, _fill);
            Ring(canvas, cx, cy, r, RingDp, _ring);

            if (node.Status == PrayerStatus.Current)
            {
                _fill.Color = _currentDot;
                canvas.DrawCircle(cx, cy, CurrentDotDp * _dp / 2, _fill);
            }
            else
            {
                DrawIcon(canvas, node.Status, cx, cy);
            }
            return;
        }

        var radius = NodeDp * _dp / 2;
        _fill.Color = _status[node.Status];
        canvas.DrawCircle(cx, cy, radius, _fill);
        Ring(canvas, cx, cy, radius, BorderDp, node.Status == PrayerStatus.Upcoming ? _upcomingOutline : _hero);
        DrawIcon(canvas, node.Status, cx, cy);
    }

    /// <summary>A border drawn inside the circle's edge, like CSS <c>box-sizing: border-box</c>.</summary>
    private void Ring(Canvas canvas, float cx, float cy, float radius, float widthDp, Color color)
    {
        var w = widthDp * _dp;
        _stroke.Color = color;
        _stroke.StrokeWidth = w;
        canvas.DrawCircle(cx, cy, radius - w / 2, _stroke);
    }

    /// <summary>
    /// The status icon in white, from the artboard's 24-unit SVGs: a tick (on time, 18 dp), a clock
    /// (qaza, 18 dp) and a cross (missed, 16 dp). Upcoming and excused nodes have none.
    /// </summary>
    private void DrawIcon(Canvas canvas, PrayerStatus status, float cx, float cy)
    {
        float sizeDp, strokeUnits;
        switch (status)
        {
            case PrayerStatus.OnTime: sizeDp = 18; strokeUnits = 3; break;
            case PrayerStatus.Qaza: sizeDp = 18; strokeUnits = 2.5f; break;
            case PrayerStatus.Missed: sizeDp = 16; strokeUnits = 3; break;
            default: return;
        }

        var unit = sizeDp * _dp / 24;
        float X(float u) => cx + (u - 12) * unit;
        float Y(float u) => cy + (u - 12) * unit;
        _stroke.Color = Color.White;
        _stroke.StrokeWidth = strokeUnits * unit;

        using var path = new Path();
        switch (status)
        {
            case PrayerStatus.OnTime:        // M5 12.5 l4.5 4.5 L19 7.5
                path.MoveTo(X(5), Y(12.5f));
                path.LineTo(X(9.5f), Y(17));
                path.LineTo(X(19), Y(7.5f));
                break;
            case PrayerStatus.Qaza:          // circle r8, hands M12 8 v4 l3 2
                canvas.DrawCircle(cx, cy, 8 * unit, _stroke);
                path.MoveTo(X(12), Y(8));
                path.LineTo(X(12), Y(12));
                path.LineTo(X(15), Y(14));
                break;
            case PrayerStatus.Missed:        // M7 7 l10 10 M17 7 L7 17
                path.MoveTo(X(7), Y(7));
                path.LineTo(X(17), Y(17));
                path.MoveTo(X(17), Y(7));
                path.LineTo(X(7), Y(17));
                break;
        }
        canvas.DrawPath(path, _stroke);
    }
}

/// <summary>
/// The track as a view, for the hero card (TODAY-4) and the past-day summary (PAST-1). Set
/// <see cref="Progress"/> and it redraws. Usable in XML as
/// <c>&lt;com.usamaaziz.merinamaz.CheckpointTrackView&gt;</c>.
/// </summary>
[Register("com.usamaaziz.merinamaz.CheckpointTrackView")]
public class CheckpointTrackView : View
{
    private CheckpointTrackPainter? _painter;
    private DayProgress? _progress;
    private bool _showLabels = true;

    public CheckpointTrackView(Context context) : base(context) { }

    public CheckpointTrackView(Context context, IAttributeSet? attrs) : base(context, attrs) { }

    public CheckpointTrackView(Context context, IAttributeSet? attrs, int defStyleAttr) : base(context, attrs, defStyleAttr) { }

    // Needed when Android hands an existing Java object back to .NET.
    protected CheckpointTrackView(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer) { }

    private CheckpointTrackPainter Painter => _painter ??= new CheckpointTrackPainter(Context!);

    /// <summary>What to draw. Setting it redraws the view.</summary>
    public DayProgress? Progress
    {
        get => _progress;
        set
        {
            _progress = value;
            ContentDescription = value is null ? null : Describe(value);
            Invalidate();
        }
    }

    /// <summary>Whether prayer names show under the nodes (true on the hero).</summary>
    public bool ShowLabels
    {
        get => _showLabels;
        set
        {
            _showLabels = value;
            RequestLayout();
            Invalidate();
        }
    }

    protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
    {
        var width = MeasureSpec.GetSize(widthMeasureSpec);
        var height = (int)Math.Ceiling(Painter.HeightFor(_showLabels)) + PaddingTop + PaddingBottom;
        SetMeasuredDimension(width, ResolveSize(height, heightMeasureSpec));
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        if (_progress is null)
            return;
        Painter.Draw(canvas, _progress, PaddingLeft, PaddingTop, Width - PaddingLeft - PaddingRight, _showLabels);
    }

    /// <summary>What a screen reader says: each prayer and its status, in order.</summary>
    private static string Describe(DayProgress progress) =>
        string.Join("، ", progress.Nodes.Select(n => $"{UrduFormat.Name(n.Prayer)} {UrduFormat.Name(n.Status)}"));
}
