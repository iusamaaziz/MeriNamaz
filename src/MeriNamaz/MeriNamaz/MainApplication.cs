using Android.Runtime;
using MeriNamaz.Core;
using MeriNamaz.Core.Storage;
using MeriNamaz.Data;

namespace MeriNamaz;

/// <summary>
/// The composition root, like <c>Program.cs</c> building a DI container: Android creates it once
/// per process, before any activity, receiver or widget runs, so everything reads its services
/// from here. Until WIRE-1 the day service is the in-memory fake (UI-2); WIRE-1 swaps this one line
/// for the real <c>DayService</c>.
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

    /// <summary>The database file's name inside the app's private files folder.</summary>
    public const string DatabaseFileName = "merinamaz.db";

    private static Lazy<SqlitePrayerStore> _store = null!;

    /// <summary>
    /// The person's data (DATA-2's SQLite store), one per process. It lives in <c>FilesDir</c>, the
    /// app-private folder (like <c>%LocalAppData%</c> for this app only): no permission needed, other
    /// apps can't read it, it isn't backed up (<c>allowBackup="false"</c>), and uninstalling deletes it.
    /// Opened, and migrated if needed, on first use rather than at process start. Not used by the UI
    /// until WIRE-1 builds the real
    /// <c>DayService</c> on it. Never disposed: the process just ends, and SQLite's journal keeps the
    /// file consistent even when Android kills it mid-write.
    /// </summary>
    public static IPrayerStore Store => _store.Value;

    /// <summary>The database file's full path.</summary>
    public static string DatabasePath { get; private set; } = "";

    public override void OnCreate()
    {
        base.OnCreate();
        // Starts like a fresh install: no profile, so onboarding shows, and the real date and
        // time on the fake's fixed timetable. The fake keeps nothing, so every new process starts
        // here again until storage arrives (WIRE-1); debug scenarios switch it over adb.
        DayService = new FakeDayService();

        DatabasePath = Path.Combine(FilesDir!.AbsolutePath, DatabaseFileName);
        _store = new Lazy<SqlitePrayerStore>(() => new SqlitePrayerStore(DatabasePath));

        // A force-stop, a crash or a data wipe cancels the app's alarms and the widgets' tap
        // targets, and a new process may have a different state (no profile after a wipe): any
        // process start redraws every placed widget and books the refresh again (it does
        // nothing when no widget is placed).
        Widgets.WidgetScheduler.RefreshAll(this, "process start");

        // Anything the user or a debug scenario changes redraws every placed widget at once (WID-4).
        DayService.Changed += (_, _) => Widgets.WidgetScheduler.RefreshAll(this, "day changed");
    }
}
