using System.Windows;
using Vktun.Antd;
using Vktun.Antd.Wpf;

namespace Vk.Dbp.AntdPreview;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        AntdThemeManager.Current.Apply(this, AntdDesktopThemes.Enterprise);
        base.OnStartup(e);
    }
}
