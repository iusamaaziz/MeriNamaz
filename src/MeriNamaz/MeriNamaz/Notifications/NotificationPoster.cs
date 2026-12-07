using Android.Content;
using MeriNamaz.Core;
using MeriNamaz.Core.Notifications;
using MeriNamaz.Widgets;

namespace MeriNamaz.Notifications;

/// <summary>
/// Turns a planned notification and its text into an Android notification (NTF-8, NTF-9). Each
/// prayer's "ending soon" has its own id and the gentle reminder has one, so posting again replaces
/// rather than stacks, and the app can remove one when its prayer is recorded.
/// </summary>
public static class NotificationPoster
{
    private const int EndingSoonIdBase = 100;
    private const int GentleId = 200;

    public static int EndingSoonId(Prayer prayer) => EndingSoonIdBase + (int)prayer;

    /// <summary>Whether the person left this kind's channel on in system Settings.</summary>
    public static bool ChannelOn(Context context, NotificationKind kind)
    {
        var manager = Manager(context);
        var channel = manager.GetNotificationChannel(kind == NotificationKind.EndingSoon
            ? NotificationChannels.PrayerEnding
            : NotificationChannels.GentleReminders);
        return channel is null || channel.Importance != NotificationImportance.None;
    }

    /// <summary>Posts it, replacing any notification of the same id.</summary>
    public static void Post(Context context, PlannedNotification planned, NotificationContent content, DateTimeOffset now)
    {
        var channel = planned.Kind == NotificationKind.EndingSoon ? NotificationChannels.PrayerEnding : NotificationChannels.GentleReminders;
        var text = content.Reference is null ? content.Body : content.Body + "\n" + content.Reference;
        var builder = new Notification.Builder(context, channel)
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetColor(context.GetColor(Resource.Color.primary))
            .SetContentTitle(content.Title)
            .SetContentText(content.Body)
            .SetStyle(new Notification.BigTextStyle().BigText(text))
            .SetWhen(Java.Lang.JavaSystem.CurrentTimeMillis())
            .SetShowWhen(true)
            .SetAutoCancel(true)
            .SetCategory(Notification.CategoryReminder)
            .SetContentIntent(OpenToday(context, planned));

        // Removes itself when it stops being true (the window ends), measured from the real clock.
        var lifetime = planned.ExpiresAt - now;
        if (lifetime > TimeSpan.Zero)
            builder.SetTimeoutAfter((long)lifetime.TotalMilliseconds);

        Manager(context).Notify(IdFor(planned), builder.Build());
    }

    public static void CancelEndingSoon(Context context, Prayer prayer) => Manager(context).Cancel(EndingSoonId(prayer));

    public static void CancelGentle(Context context) => Manager(context).Cancel(GentleId);

    private static int IdFor(PlannedNotification planned) =>
        planned.Kind == NotificationKind.EndingSoon && planned.Prayer is { } prayer ? EndingSoonId(prayer) : GentleId;

    /// <summary>
    /// A tap opens Today, focused on the notification's prayer if it has one (reusing the widget's
    /// deep link, WID-3). It starts the activity directly: from Android 12 an app may not open an
    /// activity from a receiver after a notification tap ("trampoline").
    /// </summary>
    private static PendingIntent OpenToday(Context context, PlannedNotification planned)
    {
        var intent = new Intent(context, typeof(MainActivity))
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop | ActivityFlags.SingleTop);
        var prayer = planned.Prayer ?? (planned.Reminder?.Prayers is [var only] ? only : null);
        if (prayer is { } p)
            intent.PutExtra(WidgetLaunch.ExtraPrayer, (int)p);
        // Its own request code per notification id, so each keeps its own extra.
        return PendingIntent.GetActivity(context, 1000 + IdFor(planned), intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }

    private static NotificationManager Manager(Context context) =>
        (NotificationManager)context.GetSystemService(Context.NotificationService)!;
}
