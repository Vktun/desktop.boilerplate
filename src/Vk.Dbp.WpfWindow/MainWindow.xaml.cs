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
        private MainWindow()
        {
            InitializeComponent();
        }

#if ANTD_PREVIEW
        // Layout-only smoke path. Never registers navigation or starts production services.
        internal static MainWindow CreateForPreviewSmoke() => new MainWindow();

        private Dabp.WpfWindow.ViewModels.WorkspaceTabsViewModel? _workspace;

        internal void AttachWorkspace(Dabp.WpfWindow.ViewModels.WorkspaceTabsViewModel workspace)
        {
            if (_workspace is not null) throw new InvalidOperationException("Workspace already attached.");
            _workspace = workspace;
            WorkspaceHost.DataContext = workspace;
            Closed += (_, _) =>
            {
                _workspace.Dispose();
                WorkspaceHost.DataContext = null;
                _workspace = null;
            };
        }

        private double _expandedSidebarWidth = 240;
        internal bool IsSidebarCollapsed { get; private set; }

        private void SidebarToggle_Click(object sender, RoutedEventArgs e)
            => SetSidebarCollapsed(!IsSidebarCollapsed);

        internal void SetSidebarCollapsed(bool collapsed)
        {
            if (collapsed == IsSidebarCollapsed) return;
            IsSidebarCollapsed = collapsed;
            if (collapsed)
            {
                _expandedSidebarWidth = Math.Clamp(SidebarColumn.ActualWidth > 0
                    ? SidebarColumn.ActualWidth : _expandedSidebarWidth, 200, 340);
                SidebarColumn.MinWidth = 0;
                SidebarColumn.Width = new GridLength(0);
                SidebarGapColumn.Width = new GridLength(0);
                SidebarHost.Visibility = Visibility.Collapsed;
                SidebarSplitter.Visibility = Visibility.Collapsed;
            }
            else
            {
                SidebarColumn.Width = new GridLength(_expandedSidebarWidth);
                SidebarColumn.MinWidth = 200;
                SidebarGapColumn.Width = new GridLength(6);
                SidebarHost.Visibility = Visibility.Visible;
                SidebarSplitter.Visibility = Visibility.Visible;
            }
            var label = collapsed ? "展开导航" : "收起导航";
            SidebarToggle.Content = label;
            System.Windows.Automation.AutomationProperties.SetName(SidebarToggle, label);
        }
#endif

        public MainWindow(RegionManager regionManager) : this()
        {
            regionManager.RegisterViewWithRegion("ContentRegion", typeof(DefaultContentView));
            regionManager.RegisterViewWithRegion("HeaderRegion", typeof(HeaderView));
        }
    }
}