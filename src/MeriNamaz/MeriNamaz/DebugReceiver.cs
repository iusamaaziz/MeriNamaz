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
/// </code>
/// Both extras can be sent together; the scenario is applied first. The result (or the error)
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
            result = Apply(intent?.GetStringExtra("scenario"), intent?.GetStringExtra("advance"));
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

    private static string Apply(string? scenario, string? advance)
    {
        if (MainApplication.DayService is not FakeDayService fake)
            throw new InvalidOperationException("the day service is not the fake, so scenarios don't apply");
        if (scenario is null && advance is null)
            throw new ArgumentException($"send --es scenario <name> and/or --es advance <10m|2h|-5m>. Scenarios: {string.Join(", ", FakeDayService.ScenarioNames)}");

        if (scenario is not null)
            fake.LoadScenario(scenario);

        if (advance is not null)
        {
            if (!FakeDebug.TryParseDuration(advance, out var by))
                throw new ArgumentException($"can't read advance '{advance}'; use e.g. 10m, 2h, 1h30m, -5m");
            fake.AdvanceClock(by);
        }

        return FakeDebug.Describe(fake.GetToday());
    }
}
#endif
