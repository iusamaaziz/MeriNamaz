using Android.Content;
using Android.Content.PM;

namespace MeriNamaz.Notifications;

/// <summary>
/// The notification permission (NTF-7). Android 13+ (API 33) makes <c>POST_NOTIFICATIONS</c> a
/// runtime permission the person grants in a system dialog, like an OAuth consent screen; below 13
/// notifications are on unless the person turns them off in Settings. Either way the person can
/// switch the app's notifications off in system Settings at any time, so posting always checks
/// <see cref="CanPost"/> first.
/// </summary>
public static class NotificationPermission
{
    public const string Name = "android.permission.POST_NOTIFICATIONS";

    private const string Prefs = "notification_permission";
    private const string AskedKey = "asked";

    /// <summary>Whether Android shows a dialog for it (13+); below 13 there is nothing to ask.</summary>
    public static bool IsRuntime => OperatingSystem.IsAndroidVersionAtLeast(33);

    /// <summary>Whether the app may post now: granted (13+) and not switched off in system Settings.</summary>
    public static bool CanPost(Context context)
    {
        var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
        if (IsRuntime && context.CheckSelfPermission(Name) != Permission.Granted)
            return false;
        return manager.AreNotificationsEnabled();
    }

    /// <summary>Shows Android's dialog (13+). The answer arrives in the activity's <c>OnRequestPermissionsResult</c>.</summary>
    public static void Request(Activity activity, int requestCode)
    {
        if (!IsRuntime)
            return;
        activity.GetSharedPreferences(Prefs, FileCreationMode.Private)!.Edit()!.PutBoolean(AskedKey, true)!.Apply();
        activity.RequestPermissions([Name], requestCode);
    }

    /// <summary>
    /// Whether Android would still show its dialog. After two denials it stops showing it and
    /// answers "denied" at once, so the app must open its system notification page instead.
    /// </summary>
    public static bool CanAsk(Activity activity)
    {
        // Below 13, or already granted (notifications then switched off in system Settings): no dialog can help.
        if (!IsRuntime || activity.CheckSelfPermission(Name) == Permission.Granted)
            return false;
        var asked = activity.GetSharedPreferences(Prefs, FileCreationMode.Private)!.GetBoolean(AskedKey, false);
        return !asked || activity.ShouldShowRequestPermissionRationale(Name);
    }

    /// <summary>Opens the app's page in system Settings → Notifications.</summary>
    public static void OpenSystemPage(Context context)
    {
        var intent = new Intent(Android.Provider.Settings.ActionAppNotificationSettings)
            .PutExtra(Android.Provider.Settings.ExtraAppPackage, context.PackageName);
        context.StartActivity(intent);
    }
}
