#if DEBUG
using Android.Content;
using Android.Util;
using MeriNamaz.Core;

namespace MeriNamaz;

/// <summary>
/// Debug builds only: puts the fake day service's scenarios in front of the real engine (and back
/// with <c>--es scenario real</c>), moves the fake's clock, from adb, so every screen and widget
/// state can be checked without waiting for real prayer times (TASKS.md UI-3, WIRE-1). Think of it as a debug-only HTTP endpoint, reached with <c>am broadcast</c>:
/// <code>
/// adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es scenario after-midnight
/// adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es advance 10m
/// adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es excused today
/// adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es store show
/// </code>
/// <c>excused</c> takes <c>today</c>, <c>off</c> (clears today) or a date such as <c>2026-11-24</c>
/// (on the real engine, a date toggles); an excused day only shows for a woman's profile. With the
/// real engine in front, <c>--es now</c>, <c>--ez reset true</c> and <c>--es seed week|week-female|none</c>
/// drive its clock and SQLite data (WIRE-3; see <see cref="ApplyReal"/>). Extras can be combined; they apply in the order
/// scenario, advance, excused. <c>store show</c> (DATA-4) is sent on its own: it prints what the
/// SQLite store holds (schema version, profile, the last seven prayer days' records and excused
/// days), only reads, and works whichever day service is registered. The result (or the error)
/// is printed by <c>am broadcast</c> as its <c>data</c> and logged under the tag
/// <c>MeriNamaz.Debug</c>. The service raises <c>Changed</c>, which the open app and every
/// widget listen to. The class is compiled out of Release builds, so it is not in their manifest.
/// </summary>
[BroadcastReceiver(Name = "com.usamaaziz.merinamaz.DebugReceiver", Exported = true)]
public class DebugReceiver : BroadcastReceiver
{
    private const string Tag = "MeriNamaz.Debug";

    public override void OnReceive(Context? context, Intent? intent)
    {
        string result;
        try
        {
            var store = intent?.GetStringExtra("store");
            var now = intent?.GetStringExtra("now");
            var seed = intent?.GetStringExtra("seed");
            var reset = intent?.GetBooleanExtra("reset", false) ?? false;
            var excused = intent?.GetStringExtra("excused");
            var services = (SwitchableDayService)MainApplication.DayService;

            if (store is not null)
                result = Store(store);
            else if (now is not null || seed is not null || reset || (excused is not null && services.Current is not FakeDayService))
                result = ApplyReal(services, now, reset, seed, excused);
            else
                result = Apply(intent?.GetStringExtra("scenario"), intent?.GetStringExtra("advance"), excused);
            Log.Info(Tag, result);
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            result = "error: " + e.Message;
            Log.Warn(Tag, result);
        }

        // `am broadcast` waits for an answer, so this text appears in the adb output.
        ResultData = result;
    }

    private static string Apply(string? scenario, string? advance, string? excused)
    {
        if (MainApplication.DayService is not SwitchableDayService services)
            throw new InvalidOperationException("the day service can't be switched in this build");
        if (scenario is null && advance is null && excused is null)
            throw new ArgumentException($"send --es scenario <name|real>, --es advance <10m|2h|-5m> and/or --es excused <today|off|yyyy-MM-dd>. Scenarios: {string.Join(", ", FakeDayService.ScenarioNames)}");

        // "real" puts the real engine back (WIRE-1); any scenario puts the fake in front of it.
        if (scenario == "real")
        {
            services.SwitchTo(RealService);
            return Describe(services.GetToday()) + " | engine: real";
        }

        if (scenario is not null)
        {
            Fake.LoadScenario(scenario);
            services.SwitchTo(Fake);
        }

        if (services.Current is not FakeDayService fake)
            throw new InvalidOperationException("the real engine is in front; send --es scenario <name> first (advance and excused act on the fake)");

        if (advance is not null)
        {
            if (!FakeDebug.TryParseDuration(advance, out var by))
                throw new ArgumentException($"can't read advance '{advance}'; use e.g. 10m, 2h, 1h30m, -5m");
            fake.AdvanceClock(by);
        }

        if (excused is not null)
        {
            if (excused == "today")
                fake.SetExcusedDay(null, true);
            else if (excused == "off")
                fake.SetExcusedDay(null, false);
            else if (DateOnly.TryParseExact(excused, "yyyy-MM-dd", out var day))
                fake.SetExcusedDay(day, true);
            else
                throw new ArgumentException($"can't read excused '{excused}'; use today, off or yyyy-MM-dd");
        }

        return Describe(fake.GetToday()) + " | engine: fake";
    }

    private static string Describe(DayView day) => FakeDebug.Describe(day);

    // The real engine, captured the first time the fake is put in front of it, and the one fake
    // instance the scenarios run on (so `advance` keeps acting on the scenario that was loaded).
    private static IDayService? _real;
    private static FakeDayService? _fake;

    private static IDayService RealService => _real ?? ((SwitchableDayService)MainApplication.DayService).Current;

    private static FakeDayService Fake
    {
        get
        {
            var services = (SwitchableDayService)MainApplication.DayService;
            if (_real is null && services.Current is not FakeDayService)
                _real = services.Current;
            return _fake ??= new FakeDayService();
        }
    }

    /// <summary>
    /// The real engine's debug controls (WIRE-3), each also putting the real engine in front:
    /// <list type="bullet">
    /// <item><c>--es now 2026-12-08T00:30:00+05:00</c>: the engine's clock jumps to that instant and keeps ticking.</item>
    /// <item><c>--ez reset true</c>: back to the phone's real clock.</item>
    /// <item><c>--es seed week</c> (or <c>week-female</c>): a profile and seven days of history in SQLite,
    /// dated back from the engine's current prayer day; <c>--es seed none</c>: wipe everything, like a fresh install.</item>
    /// <item><c>--es excused today|off|yyyy-MM-dd</c>: mark (or with <c>off</c>, clear today's) excused day in SQLite.</item>
    /// </list>
    /// Applied in the order reset, now, seed, excused.
    /// </summary>
    private static string ApplyReal(SwitchableDayService services, string? now, bool reset, string? seed, string? excused)
    {
        services.SwitchTo(RealService);
        var clock = MainApplication.DebugClock;

        if (reset)
            clock.Reset();

        if (now is not null)
        {
            if (!DateTimeOffset.TryParse(now, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var instant))
                throw new ArgumentException($"can't read now '{now}'; use e.g. 2026-12-08T00:30:00+05:00");
            clock.Set(instant);
        }

        var store = MainApplication.Store;
        var today = Core.Engine.PrayerDay.For(clock.UtcNow).Date;
        switch (seed)
        {
            case null:
                break;
            case "week" or "week-female":
                ((MeriNamaz.Data.SqlitePrayerStore)store).Wipe();
                StoreSeeder.SeedWeek(store, today, clock.UtcNow, seed == "week" ? Gender.Male : Gender.Female);
                break;
            case "none":
                ((MeriNamaz.Data.SqlitePrayerStore)store).Wipe();
                break;
            default:
                throw new ArgumentException($"can't read seed '{seed}'; use week, week-female or none");
        }

        switch (excused)
        {
            case null:
                break;
            case "today":
                store.SetExcused(today, true);
                break;
            case "off":
                store.SetExcused(today, false);
                break;
            default:
                if (!DateOnly.TryParseExact(excused, "yyyy-MM-dd", out var day))
                    throw new ArgumentException($"can't read excused '{excused}'; use today, off or yyyy-MM-dd");
                store.SetExcused(day, !store.IsExcused(day));
                break;
        }

        services.NotifyChanged(); // the clock or the store changed under the service: redraw everything
        var offset = clock.Offset == TimeSpan.Zero ? "real clock" : $"clock shifted {clock.Offset:c}";
        return Describe(services.GetToday()) + $" | engine: real, {offset}";
    }

    private static string Store(string command)
    {
        if (command != "show")
            throw new ArgumentException($"can't read store '{command}'; use show");

        var store = MainApplication.Store;
        var version = store is MeriNamaz.Data.SqlitePrayerStore sqlite ? sqlite.FileVersion : 0;
        var today = Core.Engine.PrayerDay.For(DateTimeOffset.UtcNow).Date;
        var from = today.AddDays(-6);

        var profile = store.GetProfile() is { } p ? $"{p.Name} ({p.Gender}, since {p.FirstDay:yyyy-MM-dd})" : "none";
        var records = store.GetRecords(from, today)
            .Select(r => $"{r.PrayerDay:MM-dd} {r.Prayer}={r.Status}")
            .DefaultIfEmpty("none");
        var excused = Enumerable.Range(0, 7).Select(from.AddDays).Where(store.IsExcused)
            .Select(d => d.ToString("MM-dd"))
            .DefaultIfEmpty("none");

        return $"db v{version} {MainApplication.DatabasePath} | profile: {profile} | records {from:MM-dd}..{today:MM-dd}: {string.Join(", ", records)} | excused: {string.Join(", ", excused)}";
    }
}
#endif
