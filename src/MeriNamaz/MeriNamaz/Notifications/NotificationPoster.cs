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
    private const int BedtimeId = 300;

    /// <summary>Set on a bedtime notification that says Isha isn't recorded, so it can be removed once it is.</summary>
    private const string ExtraIshaUnrecorded = "meri_namaz.isha_unrecorded";

    /// <summary>The channel of each kind.</summary>
    public static string ChannelFor(NotificationKind kind) => kind switch
    {
        NotificationKind.EndingSoon => NotificationChannels.PrayerEnding,
        NotificationKind.Bedtime => NotificationChannels.Bedtime,
        _ => NotificationChannels.GentleReminders,
    };

    public static int EndingSoonId(Prayer prayer) => EndingSoonIdBase + (int)prayer;

    /// <summary>Whether the person left this kind's channel on in system Settings.</summary>
    public static bool ChannelOn(Context context, NotificationKind kind)
    {
        var manager = Manager(context);
        var channel = manager.GetNotificationChannel(ChannelFor(kind));
        return channel is null || channel.Importance != NotificationImportance.None;
    }

    /// <summary>
    /// Posts it, replacing any notification of the same id. "نماز ادا کی" is added for an "ending soon"
    /// (its prayer) and for a bedtime whose Isha isn't recorded (<paramref name="recordIsha"/>).
    /// </summary>
    public static void Post(Context context, PlannedNotification planned, NotificationContent content, DateTimeOffset now, bool recordIsha = false)
    {
        var channel = ChannelFor(planned.Kind);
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

        // "نماز ادا کی" (decision 10): records it in the background, like the app's button.
        Prayer? record = planned.Kind == NotificationKind.EndingSoon ? planned.Prayer
            : planned.Kind == NotificationKind.Bedtime && recordIsha ? Prayer.Isha
            : null;
        if (record is { } prayer)
            builder.AddAction(new Notification.Action.Builder(
                (Android.Graphics.Drawables.Icon?)null,
                context.GetString(Resource.String.action_record),
                NotificationActionReceiver.Intent(context, NotificationActionReceiver.ActionRecord, prayer, fromBedtime: planned.Kind == NotificationKind.Bedtime)).Build());
        if (planned.Kind == NotificationKind.Bedtime)
        {
            var extras = new Android.OS.Bundle();
            extras.PutBoolean(ExtraIshaUnrecorded, recordIsha);
            builder.AddExtras(extras);
        }

        // Removes itself when it stops being true (the window ends), measured from the real clock.
        var lifetime = planned.ExpiresAt - now;
        if (lifetime > TimeSpan.Zero)
            builder.SetTimeoutAfter((long)lifetime.TotalMilliseconds);

        Manager(context).Notify(IdFor(planned), builder.Build());
    }

    public static void CancelEndingSoon(Context context, Prayer prayer) => Manager(context).Cancel(EndingSoonId(prayer));

    /// <summary>
    /// Replaces a prayer's "ending soon" with the late-prayer question, when "نماز ادا کی" was tapped
    /// just after its window ended: "… کب پڑھی؟" with "وقت پر پڑھی" and "قضا پڑھی" as buttons, and a
    /// tap opening Today with the same question. Same id, so it takes the old one's place.
    /// </summary>
    public static void PostLateQuestion(Context context, Prayer prayer)
    {
        var name = Core.UrduFormat.Name(prayer);
        var open = new Intent(context, typeof(MainActivity))
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop | ActivityFlags.SingleTop)
            .PutExtra(WidgetLaunch.ExtraPrayer, (int)prayer)
            .PutExtra(MainActivity.AskLateExtra, (int)prayer);
        var tap = PendingIntent.GetActivity(context, 1500 + (int)prayer, open, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

        Notification.Action Answer(int label, LateAnswer answer) => new Notification.Action.Builder(
            (Android.Graphics.Drawables.Icon?)null, context.GetString(label),
            NotificationActionReceiver.Intent(context, NotificationActionReceiver.ActionAnswer, prayer, answer)).Build();

        var notification = new Notification.Builder(context, NotificationChannels.PrayerEnding)
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetColor(context.GetColor(Resource.Color.primary))
            .SetContentTitle(context.GetString(Resource.String.sheet_title, new Java.Lang.String(name)))
            .SetOnlyAlertOnce(true)
            .SetAutoCancel(true)
            .SetCategory(Notification.CategoryReminder)
            .SetContentIntent(tap)
            .AddAction(Answer(Resource.String.answer_on_time, LateAnswer.OnTime))
            .AddAction(Answer(Resource.String.answer_qaza, LateAnswer.Qaza))
            // Answerable until the next Fajr, like the app's own question; gone after that.
            .SetTimeoutAfter(Math.Max(1, (long)(Core.Engine.DayWindows.At(MainApplication.Clock.UtcNow, MainApplication.Calculator).Day.NextFajr - MainApplication.Clock.UtcNow).TotalMilliseconds))
            .Build();
        Manager(context).Notify(EndingSoonId(prayer), notification);
    }

    public static void CancelGentle(Context context) => Manager(context).Cancel(GentleId);

    public static void CancelBedtime(Context context) => Manager(context).Cancel(BedtimeId);

    /// <summary>Removes a showing bedtime notification that still says Isha isn't recorded.</summary>
    public static void CancelBedtimeIfIshaUnrecorded(Context context)
    {
        var manager = Manager(context);
        if (manager.GetActiveNotifications()?.Any(n => n.Id == BedtimeId && n.Notification?.Extras?.GetBoolean(ExtraIshaUnrecorded) == true) == true)
            manager.Cancel(BedtimeId);
    }

    private static int IdFor(PlannedNotification planned) => planned.Kind switch
    {
        NotificationKind.EndingSoon when planned.Prayer is { } prayer => EndingSoonId(prayer),
        NotificationKind.Bedtime => BedtimeId,
        _ => GentleId,
    };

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
