#if ANTD_PREVIEW
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Vk.Dbp.Contracts.Services;
using Vk.Dbp.WpfWindow.ViewModels;
using Vk.Dbp.WpfWindow.Views;
using Vktun.Antd;
using Vktun.Antd.Wpf;
using WpfButton = Vktun.Antd.Wpf.Button;

namespace Dabp.WpfWindow.Preview;

/// <summary>One transient alert in a predeclared region; never reparents shell content.</summary>
public sealed class PreviewFeedbackHost : ContentControl
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(4) };

    public PreviewFeedbackHost()
    {
        Visibility = Visibility.Collapsed;
        _timer.Tick += (_, _) => Clear();
        Unloaded += (_, _) => Clear();
    }

    public void Show(string message, UiFeedbackKind kind)
    {
        _timer.Stop();
        Content = new Alert
        {
            Type = kind switch
            {
                UiFeedbackKind.Success => AntdAlertType.Success,
                UiFeedbackKind.Warning => AntdAlertType.Warning,
                UiFeedbackKind.Error => AntdAlertType.Error,
                _ => AntdAlertType.Info
            },
            Message = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            ShowIcon = true
        };
        Visibility = Visibility.Visible;
        _timer.Start();
    }

    private void Clear()
    {
        _timer.Stop();
        Content = null;
        Visibility = Visibility.Collapsed;
    }
}

internal static class PreviewWindowTheme
{
    internal static void Attach(Window window)
    {
        window.Resources.MergedDictionaries.Add(new AntdThemeResources());
        AntdPreviewScope.SetEnabled(window, true);
        window.SetResourceReference(AntdPreviewScope.ModeProperty, "Dbp.AntdPreview.ThemeMode");
    }

    internal static Window? Owner()
    {
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return null;
        return app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible && w.IsEnabled)
            ?? (app.MainWindow is { IsVisible: true, IsEnabled: true } owner ? owner : null);
    }
}

/// <summary>Owned, single-instance application centers, with explicit lifetime.</summary>
internal sealed class PreviewCenterPresenter
{
    private static Window? _alarms;
    private static Window? _notifications;

    public void ShowAlarms() => Show(ref _alarms, "告警中心", () => new AppAlarmView(), true);
    public void ShowNotifications() => Show(ref _notifications, "通知中心", () => new AppNotificationView(), false);

    private static void Show(ref Window? slot, string title, Func<FrameworkElement> create, bool alarm)
    {
        var owner = Application.Current?.MainWindow;
        if (owner is not { IsVisible: true, IsEnabled: true }) return;
        owner.Dispatcher.VerifyAccess();
        if (slot is { IsVisible: true } existing)
        {
            existing.Activate();
            return;
        }
        var view = create();
        var window = new AntdWindow
        {
            Owner = owner, Title = title, Content = view,
            Width = 560, Height = 640, MinWidth = 440, MinHeight = 420,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false
        };
        PreviewWindowTheme.Attach(window);
        // Refresh the shared view model every time its center is opened.
        window.Loaded += (_, _) =>
        {
            if (view.DataContext is AppNotificationViewModel notifications)
            {
                notifications.Notifications.Clear();
                notifications.LoadCommand.Execute();
            }
            if (view.DataContext is AppAlarmViewModel alarms)
            {
                alarms.ActiveAlarms.Clear();
                alarms.LoadCommand.Execute();
            }
        };
        window.Closed += (_, _) =>
        {
            if (alarm && ReferenceEquals(_alarms, window)) _alarms = null;
            if (!alarm && ReferenceEquals(_notifications, window)) _notifications = null;
        };
        slot = window;
        window.Show();
    }

    public void CloseAll()
    {
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return;
        if (!app.Dispatcher.CheckAccess()) { app.Dispatcher.Invoke(CloseAll); return; }
        _alarms?.Close();
        _notifications?.Close();
    }

    public static void CloseAlarmWindow() => _alarms?.Close();
}

/// <summary>Preserves the synchronous confirmation contract via an owned WPF modal window.</summary>
internal static class PreviewDialogPresenter
{
    internal static bool TryShow(string message, string title, MessageBoxImage image, bool confirm, out bool confirmed)
    {
        confirmed = false;
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return false;
        if (!app.Dispatcher.CheckAccess())
        {
            var result = app.Dispatcher.Invoke(() =>
            {
                bool handled = TryShow(message, title, image, confirm, out bool accepted);
                return (handled, accepted);
            });
            confirmed = result.accepted;
            return result.handled;
        }
        var owner = PreviewWindowTheme.Owner();
        if (owner is null) return false;

        var dialog = new AntdWindow
        {
            Owner = owner, Title = title, Width = 460,
            SizeToContent = SizeToContent.Height, MaxHeight = SystemParameters.WorkArea.Height * .85,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        PreviewWindowTheme.Attach(dialog);
        var body = new StackPanel { Margin = new Thickness(20) };
        body.Children.Add(new Alert
        {
            Type = image == MessageBoxImage.Error ? AntdAlertType.Error :
                   image == MessageBoxImage.Warning ? AntdAlertType.Warning : AntdAlertType.Info,
            Message = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }
        });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,20,0,0) };
        var ok = new WpfButton { Content = "确定", Type = AntdButtonType.Primary, MinWidth = 88, IsDefault = !confirm };
        ok.Click += (_, _) => dialog.DialogResult = true;
        if (confirm)
        {
            var cancel = new WpfButton { Content = "取消", MinWidth = 88, Margin = new Thickness(0,0,8,0), IsCancel = true };
            cancel.Click += (_, _) => dialog.DialogResult = false;
            actions.Children.Add(cancel);
            dialog.Loaded += (_, _) => cancel.Focus();
        }
        actions.Children.Add(ok);
        body.Children.Add(actions);
        dialog.Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        confirmed = dialog.ShowDialog() == true;
        return true;
    }
}
#endif
