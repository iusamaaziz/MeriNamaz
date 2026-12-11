using MeriNamaz.Core.Notifications;

namespace MeriNamaz.Core.Tests;

/// <summary>An in-memory <see cref="INotificationStore"/>, for tests (NTF-2).</summary>
public sealed class FakeNotificationStore : INotificationStore
{
    private readonly List<SentNotification> _log = [];
    private NotificationSettings _settings = NotificationSettings.Default;

    public NotificationSettings GetNotificationSettings() => _settings.Normalized();

    public void SaveNotificationSettings(NotificationSettings settings) => _settings = settings;

    public void AppendSent(SentNotification sent) => _log.Add(sent);

    public IReadOnlyList<SentNotification> GetSent(DateOnly from, DateOnly to) =>
        _log.Where(s => s.PrayerDay >= from && s.PrayerDay <= to).OrderBy(s => s.SentAt).ToList();

    public int PruneSent(DateOnly keepFrom) => _log.RemoveAll(s => s.PrayerDay < keepFrom);
}
