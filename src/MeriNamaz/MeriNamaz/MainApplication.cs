using Android.Runtime;
using MeriNamaz.Core;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Core.Storage;
using MeriNamaz.Data;

namespace MeriNamaz;

/// <summary>
/// The composition root, like <c>Program.cs</c> building a DI container: Android creates it once
/// per process, before any activity, receiver or widget runs, so everything reads its services
/// from here. The day service is the real engine over SQLite (WIRE-1); Debug builds can switch it
/// to the fake scenarios over adb.
/// </summary>
[Application]
public class MainApplication : Application
{
    // Android creates the Application from Java, so .NET needs this constructor to wrap it.
    public MainApplication(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer)
    {
    }

    /// <summary>The screens' and widgets' only API (UI-1).</summary>
    public static IDayService DayService { get; private set; } = null!;

#if DEBUG
    /// <summary>Debug only: the real engine's clock, which <c>--es now</c> moves (WIRE-3).</summary>
    public static ShiftedClock DebugClock { get; private set; } = null!;
#endif

    /// <summary>The database file's name inside the app's private files folder.</summary>
    public const string DatabaseFileName = "merinamaz.db";

    private static Lazy<SqlitePrayerStore> _store = null!;

    /// <summary>
    /// The person's data (DATA-2's SQLite store), one per process. It lives in <c>FilesDir</c>, the
    /// app-private folder (like <c>%LocalAppData%</c> for this app only): no permission needed, other
    /// apps can't read it, it isn't backed up (<c>allowBackup="false"</c>), and uninstalling deletes it.
    /// Opened, and migrated if needed, on first use rather than at process start, so a widget tick
    /// that only needs the clock doesn't pay for it. Never disposed: the process just ends, and SQLite's journal keeps the
    /// file consistent even when Android kills it mid-write.
    /// </summary>
    public static IPrayerStore Store => _store.Value;

    /// <summary>The notification switches and sent log (NTF-2): the same SQLite file as <see cref="Store"/>.</summary>
    public static INotificationStore NotificationStore => _store.Value;

    /// <summary>The location history (LOC-3): the same SQLite file as <see cref="Store"/>.</summary>
    public static ILocationStore LocationStore => _store.Value;

    /// <summary>
    /// Prayer times at the person's current city (LOC-6), for code that works on the stored data
    /// outside the day service: notifications and their debug commands. Okara until a city is picked.
    /// </summary>
    public static Core.Engine.PrayerTimeCalculator Calculator =>
        Core.Engine.PrayerTimeCalculator.For(LocationStore.GetCurrentLocation()?.Location ?? Location.Default);

    /// <summary>
    /// The clock the day service runs on: the phone's, or in Debug builds the one <c>--es now</c>
    /// moves. The notification scheduler uses it too, so the debug clock drives notifications.
    /// </summary>
    public static IClock Clock { get; private set; } = SystemClock.Instance;

    /// <summary>Defers opening the database until the day service first needs it.</summary>
    private sealed class LazyStore : IPrayerStore
    {
        public Profile? GetProfile() => Store.GetProfile();
        public void SaveProfile(Profile profile) => Store.SaveProfile(profile);
        public IReadOnlyList<PrayerRecord> GetRecords(DateOnly prayerDay) => Store.GetRecords(prayerDay);
        public IReadOnlyList<PrayerRecord> GetRecords(DateOnly from, DateOnly to) => Store.GetRecords(from, to);
        public void SaveRecord(PrayerRecord record) => Store.SaveRecord(record);
        public bool DeleteRecord(DateOnly prayerDay, Prayer prayer) => Store.DeleteRecord(prayerDay, prayer);
        public bool IsExcused(DateOnly prayerDay) => Store.IsExcused(prayerDay);
        public bool SetExcused(DateOnly prayerDay, bool excused) => Store.SetExcused(prayerDay, excused);
    }

    /// <summary>Defers opening the database until the day service first needs the location history.</summary>
    private sealed class LazyLocationStore : ILocationStore
    {
        public LocationEntry? GetLocation(DateOnly prayerDay) => LocationStore.GetLocation(prayerDay);
        public LocationEntry? GetCurrentLocation() => LocationStore.GetCurrentLocation();
        public IReadOnlyList<LocationEntry> GetLocationHistory() => LocationStore.GetLocationHistory();
        public void AddLocation(LocationEntry entry) => LocationStore.AddLocation(entry);
    }

    /// <summary>The database file's full path.</summary>
    public static string DatabasePath { get; private set; } = "";

    public override void OnCreate()
    {
        base.OnCreate();
        DatabasePath = Path.Combine(FilesDir!.AbsolutePath, DatabaseFileName);
        _store = new Lazy<SqlitePrayerStore>(() => new SqlitePrayerStore(DatabasePath));

        // The real engine on the phone's clock and the SQLite store (WIRE-1). Debug builds wrap it
        // in a switch so the adb receiver can put the fake scenarios (UI-2) in front of it and back.
#if DEBUG
        // Debug: the real engine runs on a clock the adb receiver can move (`--es now`, WIRE-3);
        // it follows the phone's clock until then.
        DebugClock = new ShiftedClock(SystemClock.Instance);
        Clock = DebugClock;
        DayService = new SwitchableDayService(new DayService(DebugClock, new LazyStore(), new LazyLocationStore()));
#else
        IDayService real = new DayService(SystemClock.Instance, new LazyStore(), new LazyLocationStore());
        DayService = real;
#endif

        // The two notification channels (NTF-6): creating them again is a no-op that keeps their Urdu names current.
        Notifications.NotificationChannels.Ensure(this);

        // A force-stop, a crash or a data wipe cancels the app's alarms and the widgets' tap
        // targets, and a new process may have a different state (no profile after a wipe): any
        // process start redraws every placed widget and books the refresh again (it does
        // nothing when no widget is placed).
        Widgets.WidgetScheduler.RefreshAll(this, "process start");

        // Book the next notification (NTF-8): a process start follows a boot, an update, a force-stop
        // or a crash, any of which may have dropped the alarm.
        Notifications.NotificationScheduler.Sync(this, "process start");

        // Anything the user or a debug scenario changes redraws every placed widget at once (WID-4),
        // and replans notifications: a record removes its "ending soon" and may change the reminder.
        DayService.Changed += (_, _) =>
        {
            Widgets.WidgetScheduler.RefreshAll(this, "day changed");
            Notifications.NotificationScheduler.Sync(this, "day changed");
        };
    }
}
