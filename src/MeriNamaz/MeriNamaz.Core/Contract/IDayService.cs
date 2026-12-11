using MeriNamaz.Core.Places;
using MeriNamaz.Core.Storage;

namespace MeriNamaz.Core;

/// <summary>
/// The only API the screens and widgets use. It answers "what should be drawn now" and takes the
/// user's taps. Think of it as the API contract a frontend team gets before the backend exists:
/// <c>FakeDayService</c> (UI-2) implements it with hand-written scenarios, the real
/// <c>DayService</c> (DATA-3) implements it on the prayer-time engine and SQLite, and one
/// registration in the composition root (WIRE-1) swaps them. The same contract tests run against both.
/// <para>
/// Every method reads "now" from the service's <see cref="IClock"/>. Methods are synchronous
/// because everything is local and small (five prayers, one profile); call them on any thread.
/// </para>
/// </summary>
public interface IDayService
{
    /// <summary>
    /// Raised after anything a user or the app changes: a record, an undo, the profile, or an
    /// excused day. It is <b>not</b> raised when time passes; for that, refresh every minute and at
    /// <see cref="DayView.NextRefreshAt"/>. Raised synchronously on the thread that made the change.
    /// Every widget and an open Today screen listen to it (WID-4).
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// The person's profile, or <c>null</c> before onboarding. The app opens onboarding when this
    /// is null, and widgets show their "ایپ کھولیں" placeholder (WID-9).
    /// </summary>
    Profile? GetProfile();

    /// <summary>
    /// Saves the profile at onboarding (PRD, "Onboarding"). The name is trimmed and must pass
    /// <see cref="Profile.TryNormalizeName"/>. The first call fixes the gender and the onboarding
    /// date for good; a later call may only change the name (phase 2's settings screen).
    /// Raises <see cref="Changed"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The name is empty or longer than <see cref="Profile.MaxNameLength"/>.</exception>
    /// <exception cref="InvalidOperationException">A profile exists and <paramref name="gender"/> differs from it.</exception>
    Profile SaveProfile(string name, Gender gender);

    /// <summary>
    /// The current prayer day as Today and every widget draw it. A prayer day runs from Fajr to the
    /// next Fajr (PRD, "Prayer day"), so between midnight and Fajr this is still yesterday's date,
    /// with Isha in focus (CLAUDE.md, "Islamic midnight to Fajr"). Works before onboarding too,
    /// with <see cref="DayView.Name"/> null.
    /// </summary>
    DayView GetToday();

    /// <summary>
    /// A prayer day by its date, for the past-day screen. Days before today are view only
    /// (PRD decision: "Editing past days: current prayer day only"). The date of the current
    /// prayer day returns the same as <see cref="GetToday"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The date is after today, or before the first day the person can see
    /// (<see cref="DayView.CanGoBack"/> is false on that day).
    /// </exception>
    DayView GetDay(DateOnly date);

    /// <summary>
    /// A tap on a prayer of the <b>current</b> prayer day (PRD, "Recording rules"):
    /// <list type="bullet">
    /// <item>Inside its window: recorded on time at once, and <paramref name="lateAnswer"/> is ignored.</item>
    /// <item>After its window, until the next Fajr: with no answer, nothing is saved and the result is
    /// <see cref="RecordResult.NeedsOnTimeOrQazaAnswer"/>, so the app asks "وقت پر پڑھی یا قضا؟" and
    /// calls again with the answer.</item>
    /// <item>Before its window, already recorded, or on an excused day: <see cref="RecordResult.NotAllowed"/>.</item>
    /// </list>
    /// Raises <see cref="Changed"/> when something is saved.
    /// </summary>
    RecordResult Record(Prayer prayer, LateAnswer? lateAnswer = null);

    /// <summary>
    /// Removes a record of the current prayer day, to fix a mis-tap (the "واپس" link). The prayer
    /// goes back to <see cref="PrayerStatus.Current"/> if its window is still open, or to
    /// <see cref="PrayerStatus.Missed"/> if it has ended. Returns false, and changes nothing, if the
    /// prayer has no record. Raises <see cref="Changed"/> when it returns true.
    /// </summary>
    bool Undo(Prayer prayer);

    /// <summary>
    /// Marks the current prayer day as excused (عذر), or removes the mark (the "ہٹائیں" button).
    /// Women only (PRD, "Excused day"). v1 has no button to mark a day (phase 2), only to remove one,
    /// and the debug scenarios set it. Records already made are kept and show again if the mark is
    /// removed. Returns false, and changes nothing, for a male profile, before onboarding, or if the
    /// day is already in that state. Raises <see cref="Changed"/> when it returns true.
    /// </summary>
    bool SetExcused(bool excused);

    /// <summary>
    /// The person's city now (M12): the latest row of the location history, or Okara with v1's
    /// constants when nothing was ever picked. Prayer times of every prayer day come from that day's
    /// own row (<see cref="DayView.PlaceName"/> names it).
    /// </summary>
    LocationEntry GetLocation();

    /// <summary>
    /// Picks the city from the <b>current</b> prayer day on (decision 22): a new row in the location
    /// history, so today's times are recalculated at once while past days keep the place they had and
    /// recorded statuses are never touched. Works before onboarding too, so onboarding can set it before
    /// saving the profile. Returns false, and changes nothing, when it is already the city. Raises
    /// <see cref="Changed"/> when it returns true.
    /// </summary>
    bool SetLocation(Place place);
}
