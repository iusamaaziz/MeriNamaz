using Android.Content;

namespace MeriNamaz.Notifications;

/// <summary>
/// The app's notification channels (NTF-6, decision 13; M11 adds bedtime, decision 17). A channel is a category of
/// notification that the person owns in system Settings (Apps → میری نماز → Notifications): its
/// own on/off switch and sound, like a per-category subscription the OS manages for us.
/// <para>
/// Creating a channel that already exists only updates its name and description, so this is safe
/// at every process start (it also re-applies the Urdu names). The app can never change a channel's
/// importance once created: the person's choice wins. So the importance below is final for every
/// phone that has run this version; changing it would need a new channel id.
/// </para>
/// </summary>
public static class NotificationChannels
{
    /// <summary>"Prayer ending soon": default importance, with the phone's default notification sound and no pop-up.</summary>
    public const string PrayerEnding = "prayer_ending";

    /// <summary>Gentle reminders: low importance, silent.</summary>
    public const string GentleReminders = "gentle_reminders";

    /// <summary>Bedtime (M11): default importance, the phone's default sound, no pop-up, like "ending soon".</summary>
    public const string Bedtime = "bedtime";

    /// <summary>
    /// Fajr wake alarm (M11, SLP-6): high importance (pops up), the phone's alarm sound played as an
    /// alarm (it follows the alarm volume and passes Do Not Disturb when alarms are allowed), vibration.
    /// </summary>
    public const string WakeAlarm = "wake_alarm";

    /// <summary>Creates or updates every channel. Notification channels exist from Android 8 (API 26), our minSdk.</summary>
    public static void Ensure(Context context)
    {
        var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;

        var ending = new NotificationChannel(PrayerEnding, context.GetString(Resource.String.channel_ending_name), NotificationImportance.Default)
        {
            Description = context.GetString(Resource.String.channel_ending_description),
        };

        var gentle = new NotificationChannel(GentleReminders, context.GetString(Resource.String.channel_gentle_name), NotificationImportance.Low)
        {
            Description = context.GetString(Resource.String.channel_gentle_description),
        };
        gentle.SetSound(null, null);
        gentle.EnableVibration(false);

        var bedtime = new NotificationChannel(Bedtime, context.GetString(Resource.String.channel_bedtime_name), NotificationImportance.Default)
        {
            Description = context.GetString(Resource.String.channel_bedtime_description),
        };

        var wake = new NotificationChannel(WakeAlarm, context.GetString(Resource.String.channel_wake_name), NotificationImportance.High)
        {
            Description = context.GetString(Resource.String.channel_wake_description),
        };
        wake.SetSound(
            Android.Media.RingtoneManager.GetDefaultUri(Android.Media.RingtoneType.Alarm),
            new Android.Media.AudioAttributes.Builder()
                .SetUsage(Android.Media.AudioUsageKind.Alarm)!
                .SetContentType(Android.Media.AudioContentType.Sonification)!
                .Build());
        wake.EnableVibration(true);

        manager.CreateNotificationChannels([ending, gentle, bedtime, wake]);
    }
}
