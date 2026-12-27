using Avalonia.Controls.Notifications;

namespace AI_ZT_G.UI.Infrastructure;

public interface INotificationService
{
    void Attach(INotificationManager manager);
    void ShowInfo(string title, string message);
    void ShowSuccess(string title, string message);
    void ShowWarning(string title, string message);
    void ShowError(string title, string message);
}
