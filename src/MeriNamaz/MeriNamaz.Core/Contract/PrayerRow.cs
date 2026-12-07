namespace MeriNamaz.Core;

/// <summary>
/// One of the five rows under "آج کی نمازیں" (Design Spec, "Today"): status dot, name, range,
/// and the chip or button that <see cref="Action"/> names.
/// </summary>
/// <param name="Prayer">Which prayer.</param>
/// <param name="Window">Its window on this prayer day. The question sheet uses <c>Window.End</c> for "… پر ختم ہو گیا تھا".</param>
/// <param name="Status">Its colour and chip (PRD, "Prayer statuses and colours").</param>
/// <param name="IsCurrent">
/// The prayer in focus: the one the hero names, highlighted when Today opens from the widget
/// (PRD, "Today"). After midnight it is Isha. False for every row on a past or excused day
/// and in the gap or a sunrise/zawal period.
/// </param>
/// <param name="Action">What a tap on the row can do.</param>
public sealed record PrayerRow(Prayer Prayer, TimeWindow Window, PrayerStatus Status, bool IsCurrent, RowAction Action)
{
    /// <summary>The prayer's Urdu name.</summary>
    public string Name => UrduFormat.Name(Prayer);

    /// <summary>The status chip's label.</summary>
    public string StatusText => UrduFormat.Name(Status);
}

/// <summary>
/// The control a prayer row shows (Design Spec, "Today"). It is decided by the service, so the
/// screen never re-derives the recording rules.
/// </summary>
public enum RowAction
{
    /// <summary>Nothing to tap: an upcoming prayer (the "باقی" chip), any past day, or an excused day.</summary>
    None = 0,

    /// <summary>Inside the window, not recorded: the teal "نماز ادا کی" button. Records on time.</summary>
    Record = 1,

    /// <summary>
    /// Missed, on the current prayer day: the status chip and an outlined "ادا کر لی" button.
    /// It asks "وقت پر پڑھی یا قضا؟" before recording.
    /// </summary>
    RecordLate = 2,

    /// <summary>Recorded, on the current prayer day: the status chip and a "واپس" link.</summary>
    Undo = 3,
}
