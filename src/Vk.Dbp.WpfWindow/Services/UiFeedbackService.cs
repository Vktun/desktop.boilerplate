using System;
using System.Linq;
using System.Windows;
using Vk.Dbp.Contracts.Services;

namespace Dabp.WpfWindow.Services;

public sealed class UiFeedbackService : IUiFeedbackService
{
    public void Show(string message, UiFeedbackKind kind = UiFeedbackKind.Info)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return;
        void Present()
        {
#if ANTD_PREVIEW
            var owner = app.Windows.OfType<Dabp.WpfWindow.Views.LockScreenWindow>()
                .FirstOrDefault(w => w.IsVisible)
                ?? app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible)
                ?? app.MainWindow;
            if (owner?.FindName("FeedbackHost") is Dabp.WpfWindow.Preview.PreviewFeedbackHost host)
            {
                host.Show(message, kind);
                return;
            }
            if (app.MainWindow is { IsVisible: true, IsEnabled: true } main &&
                main.FindName("FeedbackHost") is Dabp.WpfWindow.Preview.PreviewFeedbackHost mainHost)
            {
                mainHost.Show(message, kind);
                return;
            }
            // Standalone/owned windows may not provide a feedback surface. Preserve
            // important messages with a native fallback rather than a hidden toast.
            var image = kind switch
            {
                UiFeedbackKind.Warning => MessageBoxImage.Warning,
                UiFeedbackKind.Error => MessageBoxImage.Error,
                _ => MessageBoxImage.Information
            };
            if (owner is { IsVisible: true, IsEnabled: true })
                MessageBox.Show(owner, message, "提示", MessageBoxButton.OK, image);
            else
                MessageBox.Show(message, "提示", MessageBoxButton.OK, image);
#else
            switch (kind)
            {
                case UiFeedbackKind.Success: HandyControl.Controls.Growl.Success(message); break;
                case UiFeedbackKind.Warning: HandyControl.Controls.Growl.Warning(message); break;
                case UiFeedbackKind.Error: HandyControl.Controls.Growl.Error(message); break;
                default: HandyControl.Controls.Growl.Info(message); break;
            }
#endif
        }
        // Feedback must never prevent an already committed business or session action.
        void SafePresent()
        {
            try { Present(); }
            catch (InvalidOperationException ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }
        if (app.Dispatcher.CheckAccess()) SafePresent();
        else app.Dispatcher.BeginInvoke(new Action(SafePresent));
    }
}
