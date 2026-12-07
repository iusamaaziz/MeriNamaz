#if DEBUG
using Android.Content;
using Android.Util;
using MeriNamaz.Core;

namespace MeriNamaz;

/// <summary>
/// Debug builds only: switches the fake day service's scenario or moves its clock from adb, so
/// every screen and widget state can be checked without waiting for real prayer times
/// (TASKS.md UI-3). Think of it as a debug-only HTTP endpoint, reached with <c>am broadcast</c>:
/// <code>
/// adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es scenario after-midnight
/// adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es advance 10m
/// adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es excused today
/// adb -s emulator-5560 shell am broadcast -n com.usamaaziz.merinamaz/.DebugReceiver --es store show
/// </code>
/// <c>excused</c> takes <c>today</c>, <c>off</c> (clears today) or a date such as <c>2026-11-24</c>; an
/// excused day only shows for a woman's profile. Extras can be combined; they apply in the order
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
            result = store is not null
                ? Store(store)
                : Apply(intent?.GetStringExtra("scenario"), intent?.GetStringExtra("advance"), intent?.GetStringExtra("excused"));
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
        if (MainApplication.DayService is not FakeDayService fake)
            throw new InvalidOperationException("the day service is not the fake, so scenarios don't apply");
        if (scenario is null && advance is null && excused is null)
            throw new ArgumentException($"send --es scenario <name>, --es advance <10m|2h|-5m> and/or --es excused <today|off|yyyy-MM-dd>. Scenarios: {string.Join(", ", FakeDayService.ScenarioNames)}");

        if (scenario is not null)
            fake.LoadScenario(scenario);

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

        return FakeDebug.Describe(fake.GetToday());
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
