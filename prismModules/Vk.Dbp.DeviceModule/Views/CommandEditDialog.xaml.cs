#if ANTD_PREVIEW
using Window = Vktun.Antd.Wpf.AntdWindow;
#else
using Window = HandyControl.Controls.Window;
#endif

namespace Vk.Dbp.DeviceModule.Views;

/// <summary>
/// 命令编辑对话框
/// </summary>
public partial class CommandEditDialog : Window
{
    /// <summary>
    /// 构造对话框
    /// </summary>
    public CommandEditDialog()
    {
        InitializeComponent();
#if ANTD_PREVIEW
            var owner = System.Windows.Application.Current?.MainWindow;
            if (owner is { IsVisible: true, IsEnabled: true } && !ReferenceEquals(owner, this))
                Owner = owner;
#endif
    }
}
