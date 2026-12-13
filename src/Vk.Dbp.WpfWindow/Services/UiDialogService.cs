using System.Windows;
using Vk.Dbp.Contracts.Services;

namespace Dabp.WpfWindow.Services;

public sealed class UiDialogService : IUiDialogService
{
    public void ShowInformation(string message, string title = "Information") => Show(message, title, MessageBoxImage.Information);
    public void ShowWarning(string message, string title = "Warning") => Show(message, title, MessageBoxImage.Warning);
    public void ShowError(string message, string title = "Error") => Show(message, title, MessageBoxImage.Error);

    private static void Show(string message, string title, MessageBoxImage image)
    {
#if ANTD_PREVIEW
        if (Dabp.WpfWindow.Preview.PreviewDialogPresenter.TryShow(message, title, image, false, out _))
            return;
#endif
        MessageBox.Show(message, title, MessageBoxButton.OK, image);
    }

    public bool Confirm(string message, string title = "Confirm")
    {
#if ANTD_PREVIEW
        if (Dabp.WpfWindow.Preview.PreviewDialogPresenter.TryShow(message, title, MessageBoxImage.Question, true, out var confirmed))
            return confirmed;
#endif
        return MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }
}
