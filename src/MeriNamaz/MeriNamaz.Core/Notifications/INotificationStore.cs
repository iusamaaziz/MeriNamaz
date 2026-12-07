namespace MeriNamaz.Core.Notifications;

/// <summary>
/// Where the notification switches and the sent log live (NTF-2), beside
/// <see cref="Storage.IPrayerStore"/> and in the same SQLite file. Synchronous, like it: the data is
/// tiny and local, and nothing here leaves the phone.
/// </summary>
public interface INotificationStore
{
    /// <summary>The saved switches, or <see cref="NotificationSettings.Default"/> if none were saved.</summary>
    NotificationSettings GetNotificationSettings();

    /// <summary>Saves both switches.</summary>
    void SaveNotificationSettings(NotificationSettings settings);

    /// <summary>Adds one entry to the sent log.</summary>
    void AppendSent(SentNotification sent);

    /// <summary>Log entries whose prayer day is from <paramref name="from"/> to <paramref name="to"/>, inclusive, oldest first.</summary>
    IReadOnlyList<SentNotification> GetSent(DateOnly from, DateOnly to);

    /// <summary>Deletes log entries whose prayer day is before <paramref name="keepFrom"/>. Returns how many went.</summary>
    int PruneSent(DateOnly keepFrom);
}
