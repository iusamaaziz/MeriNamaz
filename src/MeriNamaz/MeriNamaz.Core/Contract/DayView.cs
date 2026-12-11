namespace MeriNamaz.Core;

/// <summary>
/// Everything one screen or widget draws for one prayer day, computed at <see cref="AsOf"/>.
/// It is an immutable snapshot: to show the countdown moving, ask the service again every minute
/// and at <see cref="NextRefreshAt"/>.
/// </summary>
public sealed record DayView
{
    /// <summary>The instant this view was computed, from the service's clock. Countdowns are measured from here.</summary>
    public required DateTimeOffset AsOf { get; init; }

    /// <summary>
    /// The prayer day, named by the date its Fajr falls on (PRD, "Prayer day": Fajr to the next Fajr).
    /// Between midnight and Fajr, today's view still has yesterday's date.
    /// </summary>
    public required DateOnly Date { get; init; }

    /// <summary>The person's name for the header greeting ("السلام علیکم، …"), or null before onboarding.</summary>
    public required string? Name { get; init; }

    /// <summary>The Urdu name of the city this day's prayer times are for (M12; Okara by default).</summary>
    public string PlaceName { get; init; } = "اوکاڑہ";

    /// <summary>True for the current prayer day. The day bar then adds "· آج" and greys the next arrow.</summary>
    public required bool IsToday { get; init; }

    /// <summary>
    /// True when records can change: only the current prayer day (PRD decision, "Editing past
    /// days") and only if it isn't excused. Past days show the lock banner instead.
    /// </summary>
    public required bool IsEditable { get; init; }

    /// <summary>The whole day is marked excused (عذر): grey rows and track, the footer line, no record buttons.</summary>
    public required bool IsExcused { get; init; }

    /// <summary>The day bar's previous arrow is active. False on the profile's first day (TASKS.md PAST-2).</summary>
    public required bool CanGoBack { get; init; }

    /// <summary>The day bar's next arrow is active: true on every day except today.</summary>
    public bool CanGoForward => !IsToday;

    /// <summary>
    /// What is happening now, for the hero card and widgets. Null on a past day, whose hero is
    /// the "دن کا خلاصہ" summary instead.
    /// </summary>
    public required Moment? Moment { get; init; }

    /// <summary>The five prayer rows, Fajr to Isha.</summary>
    public required IReadOnlyList<PrayerRow> Rows { get; init; }

    /// <summary>The five-checkpoint track.</summary>
    public required DayProgress Progress { get; init; }

    /// <summary>
    /// The next instant this view changes other than its countdown: a window or makrooh period
    /// starts or ends, Islamic midnight, or the next Fajr. Screens and widgets refresh at the next
    /// whole minute or at this instant, whichever is first (TASKS.md TODAY-8, WID-1). Null on a
    /// past day, which never changes on its own.
    /// </summary>
    public required DateTimeOffset? NextRefreshAt { get; init; }

    /// <summary>The day bar's date: "ہفتہ، 28 نومبر". The screen adds "· آج" when <see cref="IsToday"/>.</summary>
    public string DateText => UrduFormat.Date(Date);

    /// <summary>How many prayers are on time, for the past-day summary "5 میں سے N وقت پر".</summary>
    public int OnTimeCount => Rows.Count(r => r.Status == PrayerStatus.OnTime);

    /// <summary>The row in focus (<see cref="PrayerRow.IsCurrent"/>), if any. Today scrolls to it when opened from a widget.</summary>
    public PrayerRow? CurrentRow => Rows.FirstOrDefault(r => r.IsCurrent);
}
