using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using AI_ZT_G.UI.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var manager = new WindowNotificationManager(this)
        {
            Position = NotificationPosition.BottomRight,
            MaxItems = 3
        };
        App.Services.GetRequiredService<INotificationService>().Attach(manager);
    }
}
