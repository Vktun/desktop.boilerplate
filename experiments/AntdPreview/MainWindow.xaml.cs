using System.Windows;
using System.Windows.Controls;
using Vktun.Antd;
using Vktun.Antd.Wpf;

namespace Vk.Dbp.AntdPreview;

public partial class MainWindow : AntdWindow
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new PreviewViewModel();
    }

    private void Theme_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not System.Windows.Controls.ComboBox combo || combo.SelectedIndex < 0)
            return;
        var options = combo.SelectedIndex switch
        {
            1 => AntdDesktopThemes.IndustrialDark,
            2 => AntdDesktopThemes.ModernFluent,
            3 => AntdDesktopThemes.Minimal,
            _ => AntdDesktopThemes.Enterprise,
        };
        AntdThemeManager.Current.Apply(Application.Current, options);
    }
}
