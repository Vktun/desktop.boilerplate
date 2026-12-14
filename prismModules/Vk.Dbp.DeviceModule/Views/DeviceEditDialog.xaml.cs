#if ANTD_PREVIEW
using Window = Vktun.Antd.Wpf.AntdWindow;
#else
using Window = HandyControl.Controls.Window;
#endif

namespace Vk.Dbp.DeviceModule.Views;

/// <summary>
/// 设备编辑对话框
/// </summary>
public partial class DeviceEditDialog : Window
{
    /// <summary>
    /// 构造对话框
    /// </summary>
    public DeviceEditDialog()
    {
        InitializeComponent();
#if ANTD_PREVIEW
            var owner = System.Windows.Application.Current?.MainWindow;
            if (owner is { IsVisible: true, IsEnabled: true } && !ReferenceEquals(owner, this))
                Owner = owner;
#endif
    }

    private void Protocol_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        (DataContext as ViewModels.DeviceEditDialogViewModel)?.OnProtocolChanged();
    }
}
