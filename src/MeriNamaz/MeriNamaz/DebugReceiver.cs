#if DEBUG
using Android.Content;
using Android.Util;
using MeriNamaz.Core;
using MeriNamaz.Core.Engine;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Reminders;
using MeriNamaz.Notifications;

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
/// drive its clock and SQLite data (WIRE-3; see <see cref="ApplyReal"/>), and <c>--es city rawalpindi</c> (a place id)
/// changes the city from the current prayer day, as Settings does (LOC-6). Extras can be combined; they apply in the order
/// scenario, advance, excused. <c>store show</c> (DATA-4) is sent on its own: it prints what the
/// SQLite store holds (schema version, profile, the last seven prayer days' records and excused
/// days, and the location history), only reads, and works whichever day service is registered. The result (or the error)
/// is printed by <c>am broadcast</c> as its <c>data</c> and logged under the tag
/// <c>MeriNamaz.Debug</c>. The service raises <c>Changed</c>, which the open app and every
/// widget listen to. The class is compiled out of Release builds, so it is not in their manifest.
/// <para>
/// Notifications (NTF-8), sent on their own: <c>--es notify plan</c> prints today's "ending soon"
/// plan and the next gentle reminder (on the real engine's clock); <c>--es notify log</c> prints the
/// sent log; <c>--es notify post:ending:asr</c> or <c>post:gentle:r1|r1x|r2|r2f|r3|r4</c> posts one
/// now with sample data, for copy review (not logged); <c>--es notify sync</c> books the alarm again.
/// </para>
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
            var city = intent?.GetStringExtra("city");
            var reset = intent?.GetBooleanExtra("reset", false) ?? false;
            var excused = intent?.GetStringExtra("excused");
            var services = (SwitchableDayService)MainApplication.DayService;

            var notify = intent?.GetStringExtra("notify");
            var sleep = intent?.GetStringExtra("sleep");
            if (notify is not null && context is not null)
                result = Notify(context, notify);
            else if (sleep is not null && context is not null)
                result = Sleep(context, sleep);
            else if (store is not null)
                result = Store(store);
            else if (now is not null || seed is not null || reset || city is not null || (excused is not null && services.Current is not FakeDayService))
                result = ApplyReal(services, now, reset, seed, excused, city);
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
    /// Applied in the order reset, now, seed, excused, city.
    /// </summary>
    private static string ApplyReal(SwitchableDayService services, string? now, bool reset, string? seed, string? excused, string? city = null)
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
        var today = Core.Engine.PrayerDay.For(clock.UtcNow, MainApplication.Calculator).Date;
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
            case var name when StoreSeeder.ReminderSeeds.Contains(name):
                // A history that makes one gentle reminder rule fire today (NTF-10).
                ((MeriNamaz.Data.SqlitePrayerStore)store).Wipe();
                StoreSeeder.SeedReminder(store, name, today);
                break;
            default:
                throw new ArgumentException($"can't read seed '{seed}'; use week, week-female, none, {string.Join(", ", StoreSeeder.ReminderSeeds)}");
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

        // The city (LOC-6), as Settings changes it: from the current prayer day, raising Changed.
        if (city is not null)
        {
            var place = Core.Places.PlaceCatalog.Find(city)
                ?? throw new ArgumentException($"no place '{city}'; use an id such as okara, lahore, rawalpindi, dera-ghazi-khan");
            services.SetLocation(place);
        }

        services.NotifyChanged(); // the clock or the store changed under the service: redraw everything
        var offset = clock.Offset == TimeSpan.Zero ? "real clock" : $"clock shifted {clock.Offset:c}";
        return Describe(services.GetToday()) + $" | engine: real, {offset}";
    }

    private static string Notify(Context context, string command)
    {
        var now = MainApplication.Clock.UtcNow;
        string Hm(DateTimeOffset t) => PakistanTime.ToLocal(t).ToString("HH:mm");

        if (command == "plan")
        {
            var plan = NotificationScheduler.Plan(now);
            var (ending, gentle, bedtime) = (plan.EndingSoon, plan.Gentle, plan.Bedtime);
            var settings = MainApplication.NotificationStore.GetNotificationSettings();
            var allowed = NotificationPermission.CanPost(context) ? "allowed" : "NOT ALLOWED";
            var endingText = ending.Count == 0 ? "none" : string.Join(", ", ending.Select(p => $"{p.Prayer} {Hm(p.FireAt)}"));
            var gentleText = gentle is null ? "none" : $"{gentle.Key} {Hm(gentle.FireAt)}";
            var night = Core.Notifications.BedtimePlanner.Night(DayWindows.At(now, MainApplication.Calculator), settings);
            var bedtimeText = bedtime?.Bedtime is not { } b ? $"none (tonight {Hm(night.At)})"
                : $"{Hm(bedtime.FireAt)}{(b.IsShortNight ? $" short night {b.SleepPossible:h\\:mm}" : "")}{(b.Folded is { } f ? $" + {f.Key}" : "")}";
            return $"now {Hm(now)} | {allowed}, ending soon {(settings.EndingSoon ? "on" : "off")}, gentle {(settings.GentleReminders ? "on" : "off")}, " +
                $"bedtime {(settings.Bedtime ? "on" : "off")} {settings.SleepTargetMinutes / 60.0:0.#}h wake +{settings.WakeOffsetMinutes}m | " +
                $"ending soon: {endingText} | gentle: {gentleText} | bedtime: {bedtimeText}";
        }

        if (command == "log")
        {
            var today = PrayerDay.For(now, MainApplication.Calculator).Date;
            var log = MainApplication.NotificationStore.GetSent(today.AddDays(-13), today);
            return log.Count == 0 ? "sent log: none" : "sent log: " + string.Join(", ", log.Select(s => $"{s.PrayerDay:MM-dd} {s.Key} {Hm(s.SentAt)}"));
        }

        if (command == "wake")
            return WakeAlarm.Describe(context);

        if (command == "ring")
        {
            // The wake alarm's ringing notification now, for the current prayer day's Fajr (copy review, snooze cut-off).
            var day = DayWindows.At(now, MainApplication.Calculator);
            WakeAlarm.PostRinging(context, day.Day.Date, day.Fajr, now);
            return $"ringing for {day.Day.Date:yyyy-MM-dd}, Fajr until {Hm(day.Fajr.End)}" +
                (WakeAlarmPlanner.SnoozeUntil(day.Fajr, now) is null ? " (no snooze: too close to the end)" : "");
        }

        if (command == "sync")
        {
            NotificationScheduler.Sync(context, "debug");
            return "synced (see logcat tag " + NotificationScheduler.Tag + ")";
        }

        if (command.StartsWith("post:bedtime:", StringComparison.Ordinal))
        {
            // Sample bedtime text: recorded (A), unrecorded (B, with the button) or short (C, 21 June's night).
            var which = command["post:bedtime:".Length..];
            var shortNight = which.StartsWith("short", StringComparison.Ordinal);
            var w = shortNight ? DayWindows.For(new DateOnly(now.Year, 6, 21), MainApplication.Calculator) : DayWindows.At(now, MainApplication.Calculator);
            var settings = MainApplication.NotificationStore.GetNotificationSettings();
            var night = Core.Notifications.BedtimePlanner.Night(w, settings);
            var recorded = which is "recorded" or "short";
            if (which is not ("recorded" or "unrecorded" or "short" or "short-unrecorded" or "folded"))
                throw new ArgumentException("use post:bedtime:recorded|unrecorded|short|short-unrecorded|folded");
            ReminderDetail? folded = which == "folded" ? new(ReminderRule.MissedToday, [Prayer.Zuhr]) : null;
            var planned = new PlannedNotification(NotificationKind.Bedtime, "sample:bedtime", w.Day.Date, now, now.AddHours(1)) { Bedtime = night };
            var content = NotificationText.Bedtime(night, w, recorded, folded);
            NotificationPoster.Post(context, planned, content, now, recordIsha: !recorded);
            return $"posted bedtime ({which}): {content.Title} | {content.Body.Replace('\n', ' ')}";
        }

        if (command.StartsWith("post:", StringComparison.Ordinal))
        {
            var windows = DayWindows.At(now, MainApplication.Calculator);
            var profile = MainApplication.Store.GetProfile() ?? new Profile("احمد", Gender.Male, windows.Day.Date);
            var planned = SamplePlanned(command["post:".Length..], windows, now);
            var content = NotificationText.For(planned, windows, profile, now);
            NotificationPoster.Post(context, planned, content, now);
            return $"posted {planned.Key}: {content.Title} | {content.Body}";
        }

        throw new ArgumentException("send --es notify plan|log|sync|wake|ring|post:ending:<prayer>|post:gentle:<r1|r1x|r2|r2f|r3|r4>|post:bedtime:<recorded|unrecorded|short|short-unrecorded|folded>");
    }

    /// <summary>
    /// M11 settings without the Settings screen: <c>--es sleep bedtime=off,target=390,offset=45,alarm=on</c>
    /// (any subset; target and offset in minutes, as offered in Settings), or <c>--es sleep show</c>.
    /// Saves, then replans like a change in Settings.
    /// </summary>
    private static string Sleep(Context context, string spec)
    {
        var store = MainApplication.NotificationStore;
        var settings = store.GetNotificationSettings();
        if (spec != "show")
        {
            foreach (var part in spec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var kv = part.Split('=', 2);
                if (kv.Length != 2)
                    throw new ArgumentException($"can't read '{part}'; use key=value");
                bool On() => kv[1] switch { "on" => true, "off" => false, _ => throw new ArgumentException($"{kv[0]} takes on or off") };
                int Minutes(IReadOnlyList<int> choices) => int.TryParse(kv[1], out var m) && choices.Contains(m)
                    ? m : throw new ArgumentException($"{kv[0]} takes one of {string.Join(", ", choices)}");
                settings = kv[0] switch
                {
                    "bedtime" => settings with { Bedtime = On() },
                    "alarm" => settings with { WakeAlarm = On() },
                    "target" => settings with { SleepTargetMinutes = Minutes(NotificationSettings.SleepTargetChoices) },
                    "offset" => settings with { WakeOffsetMinutes = Minutes(NotificationSettings.WakeOffsetChoices) },
                    _ => throw new ArgumentException($"unknown sleep setting '{kv[0]}'; use bedtime, target, offset or alarm"),
                };
            }
            store.SaveNotificationSettings(settings);
            NotificationScheduler.Sync(context, "debug sleep settings");
        }
        return $"bedtime {(settings.Bedtime ? "on" : "off")}, target {settings.SleepTargetMinutes} min, wake Fajr + {settings.WakeOffsetMinutes} min, alarm {(settings.WakeAlarm ? "on" : "off")}";
    }

    /// <summary>A notification of the given kind with sample data, posted as if due now (copy review).</summary>
    private static PlannedNotification SamplePlanned(string what, DayWindows w, DateTimeOffset now)
    {
        var parts = what.Split(':');
        if (parts is ["ending", var name] && Enum.TryParse<Prayer>(name, ignoreCase: true, out var prayer))
        {
            var countdownTo = now + NotificationSettings.EndingSoonLead;
            return new PlannedNotification(NotificationKind.EndingSoon, EndingSoonPlanner.KeyFor(prayer), w.Day.Date, now, countdownTo)
            {
                Prayer = prayer,
                CountdownTo = countdownTo,
            };
        }

        ReminderDetail? detail = parts switch
        {
            ["gentle", "r1"] => new(ReminderRule.MissedToday, [Prayer.Zuhr]),
            ["gentle", "r1x"] => new(ReminderRule.MissedToday, [Prayer.Zuhr, Prayer.Maghrib]),
            ["gentle", "r2"] => new(ReminderRule.OftenMissed, [Prayer.Zuhr], w.Zuhr),
            ["gentle", "r2f"] => new(ReminderRule.OftenMissed, [Prayer.Fajr], DayWindows.For(w.Day.Date.AddDays(1), MainApplication.Calculator).Fajr),
            ["gentle", "r3"] => new(ReminderRule.Streak, [], StreakDays: 7),
            ["gentle", "r4"] => new(ReminderRule.Idle, []),
            _ => null,
        };
        if (detail is null)
            throw new ArgumentException($"can't read post '{what}'; use ending:<fajr|zuhr|asr|maghrib|isha> or gentle:<r1|r1x|r2|r2f|r3|r4>");
        return new PlannedNotification(NotificationKind.Gentle, "sample:" + parts[1], w.Day.Date, now, now.AddHours(1)) { Reminder = detail };
    }

    private static string Store(string command)
    {
        if (command != "show")
            throw new ArgumentException($"can't read store '{command}'; use show");

        var store = MainApplication.Store;
        var version = store is MeriNamaz.Data.SqlitePrayerStore sqlite ? sqlite.FileVersion : 0;
        var today = Core.Engine.PrayerDay.For(DateTimeOffset.UtcNow, MainApplication.Calculator).Date;
        var from = today.AddDays(-6);

        var profile = store.GetProfile() is { } p ? $"{p.Name} ({p.Gender}, since {p.FirstDay:yyyy-MM-dd})" : "none";
        var records = store.GetRecords(from, today)
            .Select(r => $"{r.PrayerDay:MM-dd} {r.Prayer}={r.Status}")
            .DefaultIfEmpty("none");
        var excused = Enumerable.Range(0, 7).Select(from.AddDays).Where(store.IsExcused)
            .Select(d => d.ToString("MM-dd"))
            .DefaultIfEmpty("none");

        var locations = MainApplication.LocationStore.GetLocationHistory()
            .Select(l => $"{l.EffectiveFrom:yyyy-MM-dd} {l.PlaceId} {l.Location.Latitude:0.####},{l.Location.Longitude:0.####}")
            .DefaultIfEmpty("none (Okara)");

        return $"db v{version} {MainApplication.DatabasePath} | profile: {profile} | records {from:MM-dd}..{today:MM-dd}: {string.Join(", ", records)} | excused: {string.Join(", ", excused)} | locations: {string.Join(", ", locations)}";
    }
}
#endif
