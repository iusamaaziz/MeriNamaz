using Android.Runtime;
using MeriNamaz.Core;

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

    public override void OnCreate()
    {
        base.OnCreate();
        // Starts like a fresh install: no profile, so onboarding shows, and the real date and
        // time on the fake's fixed timetable. The fake keeps nothing, so every new process starts
        // here again until storage arrives (WIRE-1); debug scenarios switch it over adb.
        DayService = new FakeDayService();

        // A force-stop or a crash cancels the app's alarms; any process start books the widget
        // refresh again (it does nothing when no widget is placed).
        Widgets.WidgetScheduler.ScheduleNext(this, "process start");

        // Anything the user or a debug scenario changes redraws every placed widget at once (WID-4).
        DayService.Changed += (_, _) => Widgets.WidgetScheduler.RefreshAll(this, "day changed");
    }
}
