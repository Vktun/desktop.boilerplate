using System;
using System.Windows;
using Vk.Dbp.Contracts.Services;

// Linked into WPF modules for legacy standalone hosts and existing test constructors.
// The normal Prism host injects its registered UI services instead.
namespace Vk.Dbp.Contracts.Services;

internal sealed class LegacyUiFeedbackService : IUiFeedbackService
{
    internal static LegacyUiFeedbackService Instance { get; } = new();
    public void Show(string message, UiFeedbackKind kind = UiFeedbackKind.Info)
    {
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return;
        void Present()
        {
#if ANTD_PREVIEW
            // Constructor fallback for non-Prism consumers: do not depend on a third-party UI kit.
            var image = kind switch
            {
                UiFeedbackKind.Warning => MessageBoxImage.Warning,
                UiFeedbackKind.Error => MessageBoxImage.Error,
                _ => MessageBoxImage.Information
            };
            var owner = System.Linq.Enumerable.FirstOrDefault(
                System.Linq.Enumerable.OfType<Window>(app.Windows),
                window => window.IsVisible && window.IsActive && window.IsEnabled);
            if (owner is not null)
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
        if (app.Dispatcher.CheckAccess()) Present();
        else app.Dispatcher.BeginInvoke(new Action(Present));
    }
}

internal sealed class LegacyUiDialogService : IUiDialogService
{
    internal static LegacyUiDialogService Instance { get; } = new();
    public void ShowInformation(string message, string title = "Information") => Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    public void ShowWarning(string message, string title = "Warning") => Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    public void ShowError(string message, string title = "Error") => Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    public bool Confirm(string message, string title = "Confirm") => Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private static MessageBoxResult Show(string message, string title, MessageBoxButton buttons, MessageBoxImage image)
    {
        var app = Application.Current;
        // No window host (for example a headless test): never auto-confirm.
        if (app is null || app.Dispatcher.HasShutdownStarted) return MessageBoxResult.None;
        MessageBoxResult Present() => MessageBox.Show(message, title, buttons, image);
        return app.Dispatcher.CheckAccess() ? Present() : app.Dispatcher.Invoke(Present);
    }
}
