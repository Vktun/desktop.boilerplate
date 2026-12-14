#if ANTD_PREVIEW
using Window = Vktun.Antd.Wpf.AntdWindow;
#else
using Window = HandyControl.Controls.Window;
#endif

namespace Vk.Dbp.AccountModule.Views
{
    public partial class PermissionAssignDialog : Window
    {
        public PermissionAssignDialog()
        {
            InitializeComponent();
#if ANTD_PREVIEW
            var owner = System.Windows.Application.Current?.MainWindow;
            if (owner is { IsVisible: true, IsEnabled: true } && !ReferenceEquals(owner, this))
                Owner = owner;
#endif
        }
    }
}
