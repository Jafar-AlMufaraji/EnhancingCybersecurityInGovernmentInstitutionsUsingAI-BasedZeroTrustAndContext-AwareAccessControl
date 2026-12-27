using Avalonia.Controls.Notifications;

namespace AI_ZT_G.UI.Infrastructure;

public sealed class NotificationService : INotificationService
{
    private INotificationManager? _manager;

    public void Attach(INotificationManager manager) => _manager = manager;

    public void ShowInfo(string title, string message)    => Show(title, message, NotificationType.Information);
    public void ShowSuccess(string title, string message) => Show(title, message, NotificationType.Success);
    public void ShowWarning(string title, string message) => Show(title, message, NotificationType.Warning);
    public void ShowError(string title, string message)   => Show(title, message, NotificationType.Error);

    private void Show(string title, string message, NotificationType type) =>
        _manager?.Show(new Notification(title, message, type));
}
