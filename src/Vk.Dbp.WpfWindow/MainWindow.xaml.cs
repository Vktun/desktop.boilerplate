using Dabp.WpfWindow.Layout;
using Dabp.Services.Settings;
using Dabp.Utils.Exceptions;
using Vk.Dbp.Contracts.Navigation;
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

        private IAppSettingsService? _layoutSettings;
        private const string SidebarSettingsKey = "AntdSidebarLayout";

        internal void AttachSidebarSettings(IAppSettingsService settings)
        {
            if (_layoutSettings is not null) throw new InvalidOperationException("Sidebar settings already attached.");
            _layoutSettings = settings;
            try
            {
                var layout = SidebarLayout.Parse(settings.GetValue<string?>(SidebarSettingsKey, null));
                _expandedSidebarWidth = layout.Width;
                SidebarColumn.Width = new GridLength(layout.Width);
                if (layout.Collapsed)
                    SetSidebarCollapsed(true, captureWidth: false);
            }
            catch (Exception ex) when (ExpectedOperationExceptionFilter.IsExpectedFileOperationException(ex))
            {
                System.Diagnostics.Debug.WriteLine($"Sidebar layout load failed: {ex.Message}");
            }
            Closed += (_, _) => SaveSidebarLayout();
        }

        private void SaveSidebarLayout()
        {
            if (_layoutSettings is null) return;
            if (!IsSidebarCollapsed && SidebarColumn.Width.IsAbsolute)
                _expandedSidebarWidth = SidebarLayout.NormalizeWidth(SidebarColumn.Width.Value);
            try
            {
                _layoutSettings.SetValue(SidebarSettingsKey,
                    new SidebarLayout(_expandedSidebarWidth, IsSidebarCollapsed).Marker);
            }
            catch (Exception ex) when (ExpectedOperationExceptionFilter.IsExpectedFileOperationException(ex))
            {
                System.Diagnostics.Debug.WriteLine($"Sidebar layout save failed: {ex.Message}");
            }
        }

        private void SidebarSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
            => SaveSidebarLayout();

        private void SidebarSplitter_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key is Key.Left or Key.Right) SaveSidebarLayout();
        }

        private void WorkspacePreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat) return;
            var modifiers = Keyboard.Modifiers;
            if (e.Key == Key.K && modifiers == ModifierKeys.Control)
            {
                if (IsSidebarCollapsed) SetSidebarCollapsed(false);
                // Layout must make the preserved HeaderRegion visible before focusing.
                UpdateLayout();
                if (SidebarHost.Content is HeaderView header && header.FocusNavigationSearch())
                    e.Handled = true;
                return;
            }
            if (e.Key != Key.Tab) return;
            if (modifiers != ModifierKeys.Control && modifiers != (ModifierKeys.Control | ModifierKeys.Shift)) return;
            if (_workspace?.Cycle(modifiers.HasFlag(ModifierKeys.Shift)) == true)
                e.Handled = true;
        }

        private double _expandedSidebarWidth = 240;
        internal bool IsSidebarCollapsed { get; private set; }

        private void SidebarToggle_Click(object sender, RoutedEventArgs e)
        {
            SetSidebarCollapsed(!IsSidebarCollapsed);
            SaveSidebarLayout();
        }

        internal void SetSidebarCollapsed(bool collapsed, bool captureWidth = true)
        {
            if (collapsed == IsSidebarCollapsed) return;
            IsSidebarCollapsed = collapsed;
            if (collapsed)
            {
                if (captureWidth)
                    _expandedSidebarWidth = SidebarLayout.NormalizeWidth(SidebarColumn.ActualWidth > 0
                        ? SidebarColumn.ActualWidth : _expandedSidebarWidth);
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