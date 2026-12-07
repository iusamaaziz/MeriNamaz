namespace MeriNamaz.Core;

public sealed partial class FakeDayService
{
    /// <summary>The design sample's date, a Saturday. Every scenario but <c>male</c>/<c>female</c> sets the clock on or just after it.</summary>
    public static readonly DateOnly SampleDay = new(2026, 11, 28);

    private const string Ahmad = "احمد";
    private const string Ayesha = "عائشہ";

    private static readonly PrayerStatus OnTime = PrayerStatus.OnTime;
    private static readonly PrayerStatus Qaza = PrayerStatus.Qaza;

    /// <summary>
    /// The named scenarios (TASKS.md UI-2), each a state the UI must draw. All but the last two
    /// replace everything (profile, records, excused days) and set the clock; the clock keeps
    /// running from there.
    /// <list type="table">
    /// <item><term>asr-current</term><description>15:51, Asr current, 1 h 12 min left; Fajr on time, Zuhr missed (the main artboard).</description></item>
    /// <item><term>asr-makrooh</term><description>16:54, the same day in the last 15 minutes of Asr: amber badge, 9 min left.</description></item>
    /// <item><term>sunrise-makrooh</term><description>06:43, the sunrise period, 10 min left; Fajr on time.</description></item>
    /// <item><term>zawal-makrooh</term><description>11:50, the zawal period, 8 min left; Fajr on time.</description></item>
    /// <item><term>gap</term><description>08:38, between sunrise and zawal: next is Zuhr in 3 h 20 min; Fajr on time.</description></item>
    /// <item><term>after-midnight</term><description>00:30 on 29 Nov: still 28 Nov's prayer day, Isha red and recordable.</description></item>
    /// <item><term>isha-recorded</term><description>00:30 on 29 Nov, with Isha already recorded on time.</description></item>
    /// <item><term>all-done</term><description>21:00, all five recorded (Zuhr as qaza); Isha in its window.</description></item>
    /// <item><term>excused</term><description>15:51, a woman's profile with the day marked excused.</description></item>
    /// <item><term>week</term><description>15:51, a profile started on 21 Nov with seven mixed past days; 24 Nov is excused (shows only after <c>female</c>).</description></item>
    /// <item><term>no-profile</term><description>15:51 with no profile: onboarding, and the widgets' placeholder.</description></item>
    /// <item><term>male</term><description>Keeps everything else and makes the profile a man's (احمد). Excused days stop showing.</description></item>
    /// <item><term>female</term><description>Keeps everything else and makes the profile a woman's (عائشہ).</description></item>
    /// </list>
    /// </summary>
    public static IReadOnlyList<string> ScenarioNames { get; } =
    [
        "asr-current", "asr-makrooh", "sunrise-makrooh", "zawal-makrooh", "gap", "after-midnight",
        "isha-recorded", "all-done", "excused", "week", "no-profile", "male", "female",
    ];

    /// <summary>Puts the service into a named scenario (see <see cref="ScenarioNames"/>) and raises <see cref="Changed"/>.</summary>
    /// <exception cref="ArgumentException">Unknown scenario name.</exception>
    public void LoadScenario(string name)
    {
        lock (_gate)
        {
            switch (name)
            {
                case "asr-current":
                    Reset(Ahmad, Gender.Male, SampleDay, at: new(15, 51));
                    Records(SampleDay, OnTime);
                    break;
                case "asr-makrooh":
                    Reset(Ahmad, Gender.Male, SampleDay, at: new(16, 54));
                    Records(SampleDay, OnTime);
                    break;
                case "sunrise-makrooh":
                    Reset(Ahmad, Gender.Male, SampleDay, at: new(6, 43));
                    Records(SampleDay, OnTime);
                    break;
                case "zawal-makrooh":
                    Reset(Ahmad, Gender.Male, SampleDay, at: new(11, 50));
                    Records(SampleDay, OnTime);
                    break;
                case "gap":
                    Reset(Ahmad, Gender.Male, SampleDay, at: new(8, 38));
                    Records(SampleDay, OnTime);
                    break;
                case "after-midnight":
                    Reset(Ahmad, Gender.Male, SampleDay, at: new(0, 30), nextCalendarDay: true);
                    Records(SampleDay, OnTime, Qaza, OnTime, OnTime);
                    break;
                case "isha-recorded":
                    Reset(Ahmad, Gender.Male, SampleDay, at: new(0, 30), nextCalendarDay: true);
                    Records(SampleDay, OnTime, Qaza, OnTime, OnTime, OnTime);
                    break;
                case "all-done":
                    Reset(Ahmad, Gender.Male, SampleDay, at: new(21, 0));
                    Records(SampleDay, OnTime, Qaza, OnTime, OnTime, OnTime);
                    break;
                case "excused":
                    Reset(Ayesha, Gender.Female, SampleDay, at: new(15, 51));
                    Records(SampleDay, OnTime);
                    _excusedDays.Add(SampleDay);
                    break;
                case "week":
                    Reset(Ahmad, Gender.Male, SampleDay.AddDays(-7), at: new(15, 51));
                    SeedWeek();
                    break;
                case "no-profile":
                    Reset(null, Gender.Male, SampleDay, at: new(15, 51));
                    break;
                case "male":
                    SetGender(Ahmad, Gender.Male);
                    break;
                case "female":
                    SetGender(Ayesha, Gender.Female);
                    break;
                default:
                    throw new ArgumentException($"Unknown scenario '{name}'. Known: {string.Join(", ", ScenarioNames)}.", nameof(name));
            }
        }

        RaiseChanged();
    }

    private void Reset(string? name, Gender gender, DateOnly firstDay, TimeOnly at, bool nextCalendarDay = false)
    {
        _records.Clear();
        _excusedDays.Clear();
        _profile = name is null ? null : new Profile(name, gender, firstDay);
        Clock.Set(PakistanTime.At(nextCalendarDay ? SampleDay.AddDays(1) : SampleDay, at));
    }

    /// <summary>Records statuses for the day's prayers in order from Fajr; fewer than five leaves the rest unrecorded.</summary>
    private void Records(DateOnly day, params PrayerStatus[] statuses)
    {
        for (var i = 0; i < statuses.Length; i++)
            _records[(day, (Prayer)i)] = statuses[i];
    }

    private void SeedWeek()
    {
        var d = SampleDay;
        Records(d.AddDays(-7), OnTime, OnTime, OnTime, OnTime, OnTime);  // 21 Nov: 5 of 5
        Records(d.AddDays(-6), OnTime, Qaza, OnTime, OnTime);             // 22 Nov: Isha missed
        Records(d.AddDays(-5), Qaza, OnTime, OnTime, OnTime, Qaza);       // 23 Nov
        Records(d.AddDays(-4), OnTime);                                   // 24 Nov: excused for a woman
        _excusedDays.Add(d.AddDays(-4));
        Records(d.AddDays(-3));                                           // 25 Nov: nothing recorded
        Records(d.AddDays(-2), OnTime, OnTime, Qaza, OnTime, OnTime);     // 26 Nov
        Records(d.AddDays(-1), OnTime, OnTime, OnTime, OnTime, OnTime);   // 27 Nov: 5 of 5
        Records(d, OnTime);                                               // 28 Nov: as asr-current
    }

    private void SetGender(string name, Gender gender)
    {
        _profile = _profile is null
            ? new Profile(name, gender, PrayerDayOf(Clock.UtcNow))
            : _profile with { Name = name, Gender = gender };
    }
}
