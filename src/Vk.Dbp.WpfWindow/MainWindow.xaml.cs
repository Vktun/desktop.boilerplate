using Dabp.WpfWindow.Layout;
using Prism.Navigation.Regions;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

#if ANTD_PREVIEW
using ShellWindow = Vktun.Antd.Wpf.AntdWindow;
#else
using ShellWindow = System.Windows.Window;
#endif

namespace Dabp.WpfWindow
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : ShellWindow
    {
        public MainWindow(RegionManager regionManager)
        {
            InitializeComponent();
            regionManager.RegisterViewWithRegion("ContentRegion", typeof(DefaultContentView));
            regionManager.RegisterViewWithRegion("HeaderRegion", typeof(HeaderView));
        }
    }
}