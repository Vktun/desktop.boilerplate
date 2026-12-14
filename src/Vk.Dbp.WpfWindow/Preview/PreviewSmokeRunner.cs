#if ANTD_PREVIEW
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Prism.Mvvm;
using Prism.Ioc;
using Prism.Navigation.Regions;
using Prism.Unity;
using Dabp.Services.Settings;
using Dabp.WpfWindow.Services;
using Vk.Dbp.Contracts.Services;
using Vk.Dbp.Contracts.Constants;
using Vk.Dbp.Contracts.Navigation;
using Prism.Commands;
using Prism.Mvvm;
using Vk.Dbp.Services.Session;
using Dabp.WpfWindow.ViewModels;
using Vktun.Antd;
using Vktun.Antd.Wpf;

namespace Dabp.WpfWindow.Preview;

/// <summary>Isolated UI resource/template smoke test, not an authenticated business session.</summary>
internal static class PreviewSmokeRunner
{
    private static readonly Type[] Views =
    {
        typeof(Vk.Dbp.AccountModule.Views.AdminSettingView),
        typeof(Vk.Dbp.AccountModule.Views.AlarmConfigView),
        typeof(Vk.Dbp.AccountModule.Views.AuditLogView),
        typeof(Vk.Dbp.AccountModule.Views.ChangePasswordView),
        typeof(Vk.Dbp.AccountModule.Views.LoginView),
        typeof(Vk.Dbp.AccountModule.Views.OrganizationManagementView),
        typeof(Vk.Dbp.AccountModule.Views.PermissionAssignDialog),
        typeof(Vk.Dbp.AccountModule.Views.PermissionManagementView),
        typeof(Vk.Dbp.AccountModule.Views.RoleEditDialog),
        typeof(Vk.Dbp.AccountModule.Views.RoleManagementView),
        typeof(Vk.Dbp.AccountModule.Views.SystemSettingsView),
        typeof(Vk.Dbp.AccountModule.Views.UserEditDialog),
        typeof(Vk.Dbp.AccountModule.Views.UserManagementView),
        typeof(Vk.Dbp.DeviceModule.Views.CommandEditDialog),
        typeof(Vk.Dbp.DeviceModule.Views.DeviceEditDialog),
        typeof(Vk.Dbp.DeviceModule.Views.DeviceManagementView),
        typeof(Vk.Dbp.DeviceModule.Views.DeviceMonitorView),
        typeof(Vk.Dbp.DeviceModule.Views.HistoryQueryView),
        typeof(Vk.Dbp.DeviceModule.Views.PointEditDialog),
        typeof(Vk.Dbp.DeviceModule.Views.ReportCenterView),
        typeof(Vk.Dbp.WorkshopModule.Views.AlarmRecord),
        typeof(Vk.Dbp.WorkshopModule.Views.AuditRecord),
        typeof(Vk.Dbp.WorkshopModule.Views.Dashboard),
        typeof(Vk.Dbp.WorkshopModule.Views.Production),
        typeof(Vk.Dbp.WorkshopModule.Views.ProductionRecord),
        typeof(Vk.Dbp.WorkshopModule.Views.SelfCheck),
        typeof(Dabp.WpfWindow.Layout.DefaultContentView),
        typeof(Dabp.WpfWindow.Layout.HeaderView),
        typeof(Vk.Dbp.WpfWindow.Views.AppAlarmView),
        typeof(Vk.Dbp.WpfWindow.Views.AppNotificationView),
        typeof(Dabp.WpfWindow.Views.LockScreenWindow),
    };

    // RegionManager.RegionName resolves Prism infrastructure as early as BAML
    // initialization. Bootstrap a real framework-only container before loading views.
    // No application modules or service registrations are executed.
    private sealed class SmokeBootstrapper : PrismBootstrapper
    {
        protected override void RegisterTypes(IContainerRegistry containerRegistry) { }

        protected override DependencyObject CreateShell() => new Window
        {
            Width = 1, Height = 1, ShowInTaskbar = false, ShowActivated = false
        };

        protected override void InitializeShell(DependencyObject shell) { }

        protected override void OnInitialized() { }

        protected override void ConfigureViewModelLocator()
        {
            base.ConfigureViewModelLocator();
            ViewModelLocationProvider.SetDefaultViewModelFactory(_ => new object());
            ViewModelLocationProvider.SetDefaultViewModelFactory((view, type) => new object());
        }
    }

    private sealed class MemorySettings : IAppSettingsService
    {
        private readonly System.Collections.Generic.Dictionary<string, object?> _values = new();
        public T GetValue<T>(string key, T defaultValue) => _values.TryGetValue(key, out var value) && value is T typed ? typed : defaultValue;
        public void SetValue<T>(string key, T value) => _values[key] = value;
        public bool Remove(string key) => _values.Remove(key);
    }

    // A deterministic navigation callback source for shell tab interaction.
    // Real Region registration and layout are still verified separately.
    private sealed class SmokeNavigation : INavigationService
    {
        public event EventHandler<NavigationEventArgs>? NavigationCompleted;
        private string? _route;
        private object? _parameters;
        public void NavigateTo(string viewName, object? parameters = null)
        {
            _route = viewName;
            _parameters = parameters;
        }
        public void NavigateTo<TView>(object? parameters = null) => NavigateTo(typeof(TView).Name, parameters);
        public void GoBack() => throw new NotSupportedException();
        public void Complete(bool success)
        {
            var route = _route ?? throw new InvalidOperationException("Missing navigation request.");
            var parameters = _parameters;
            _route = null;
            _parameters = null;
            NavigationCompleted?.Invoke(this, new NavigationEventArgs
            { ViewName = route, Parameters = parameters, Success = success });
        }
    }

    private static void VerifyWorkspace(MainWindow shell)
    {
        var session = new UserSession();
        session.Login(1, "smoke-user", "Smoke", "", "");
        session.SetPermissions(new System.Collections.Generic.List<string> { "DeviceManagementView", "HistoryQueryView" });
        var navigation = new SmokeNavigation();
        var workspace = new WorkspaceTabsViewModel(navigation, new MenuPermissionFilter(session), session);
        shell.AttachWorkspace(workspace);
        navigation.NavigateTo(ViewNames.Dashboard);
        navigation.Complete(true);
        navigation.NavigateTo(ViewNames.DeviceManagementView);
        navigation.Complete(true);
        navigation.NavigateTo(ViewNames.DeviceManagementView);
        navigation.Complete(true);
        shell.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        shell.UpdateLayout();
        var items = (ItemsControl)shell.FindName("WorkspaceItems");
        if (items.Items.Count != 2 || workspace.ActiveRoute != ViewNames.DeviceManagementView ||
            items.ItemContainerGenerator.ContainerFromIndex(1) is not FrameworkElement)
            throw new InvalidOperationException("Workspace tabs were not rendered/deduplicated.");
        workspace.CloseCommand.Execute(ViewNames.DeviceManagementView);
        navigation.Complete(false);
        if (workspace.Tabs.Count != 2 || workspace.ActiveRoute != ViewNames.DeviceManagementView)
            throw new InvalidOperationException("Cancelled active close removed its tab.");
        workspace.CloseCommand.Execute(ViewNames.DeviceManagementView);
        navigation.Complete(true);
        if (workspace.Tabs.Count != 1 || workspace.ActiveRoute != ViewNames.Dashboard)
            throw new InvalidOperationException("Successful close did not select its neighbor.");

        navigation.NavigateTo(ViewNames.DeviceManagementView);
        navigation.Complete(true);
        navigation.NavigateTo(ViewNames.HistoryQueryView);
        navigation.Complete(true);
        workspace.CloseOthersCommand.Execute(ViewNames.Dashboard);
        navigation.Complete(false);
        if (workspace.Tabs.Count != 3 || workspace.ActiveRoute != ViewNames.HistoryQueryView)
            throw new InvalidOperationException("Cancelled bulk close changed its shortcuts.");
        workspace.CloseRightCommand.Execute(ViewNames.Dashboard);
        navigation.Complete(true);
        if (workspace.Tabs.Count != 1 || workspace.ActiveRoute != ViewNames.Dashboard)
            throw new InvalidOperationException("Successful bulk close did not keep pinned dashboard.");
        navigation.NavigateTo(ViewNames.DeviceManagementView);
        navigation.Complete(true);
        if (!workspace.Cycle(false)) throw new InvalidOperationException("Workspace cycle was rejected.");
        navigation.Complete(true);
        if (workspace.ActiveRoute != ViewNames.Dashboard)
            throw new InvalidOperationException("Workspace cycle did not wrap.");
        navigation.NavigateTo(ViewNames.DeviceManagementView);
        navigation.Complete(true);
        session.SetPermissions(new System.Collections.Generic.List<string>());
        if (workspace.Tabs.Count != 1 || workspace.ActiveRoute is not null)
            throw new InvalidOperationException("Revoked shortcut was retained.");
        session.Lock("smoke");
        if (workspace.CanInteract || workspace.ActivateCommand.CanExecute(ViewNames.Dashboard))
            throw new InvalidOperationException("Locked workspace accepted interaction.");
        session.Unlock();
        session.Logout();
        shell.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        if (workspace.HasTabs || items.Items.Count != 0)
            throw new InvalidOperationException("Logout retained workspace shortcuts.");
    }

    // Exercise the actual dynamic DataTemplates with deterministic navigation
    // state; no database, credentials, or alarm service is resolved.
    private sealed class NavigationSmokeModel : BindableBase
    {
        private readonly UserSession _session = new();
        private readonly MenuPermissionFilter _filter;
        private string _search = "";
        private string? _active;
        public NavigationSmokeModel()
        {
            _session.Login(1, "smoke-user", "Smoke", "", "");
            _session.SetPermissions(new System.Collections.Generic.List<string> { ViewNames.DeviceManagementView, ViewNames.HistoryQueryView });
            _filter = new MenuPermissionFilter(_session);
            NavigateCommand = new DelegateCommand<string>(route =>
            {
                _filter.RefreshPermissions();
                if (!_filter.IsMenuVisible(route)) return;
                _active = route;
                Refresh();
            });
            OpenFirstResultCommand = new DelegateCommand(() =>
            {
                var first = NavigationGroups.SelectMany(g => g.Items).FirstOrDefault();
                if (first is not null) NavigateCommand.Execute(first.Route);
            });
            Refresh();
        }

        public System.Collections.Generic.IReadOnlyList<ShellNavigationGroup> NavigationGroups { get; private set; }
            = Array.Empty<ShellNavigationGroup>();
        public bool HasNavigationResults => NavigationGroups.Count != 0;
        public string NavigationSearch
        {
            get => _search;
            set { if (SetProperty(ref _search, value)) Refresh(); }
        }
        public DelegateCommand<string> NavigateCommand { get; }
        public DelegateCommand OpenFirstResultCommand { get; }

        public void Revoke()
        {
            _session.SetPermissions(new System.Collections.Generic.List<string>());
            _filter.RefreshPermissions();
            Refresh();
        }

        private void Refresh()
        {
            NavigationGroups = ShellNavigationCatalog.Build(_filter.IsMenuVisible, _search, _active);
            RaisePropertyChanged(nameof(NavigationGroups));
            RaisePropertyChanged(nameof(HasNavigationResults));
        }
    }

    private static void VerifyDynamicNavigation(Dabp.WpfWindow.Layout.HeaderView view)
    {
        var vm = new NavigationSmokeModel();
        view.DataContext = vm;
        view.UpdateLayout();
        var groups = (ItemsControl)view.FindName("NavigationGroupsItems");
        var search = (Vktun.Antd.Wpf.Input)view.FindName("NavigationSearchBox");
        if (groups.Items.Count != 2)
            throw new InvalidOperationException("Authorized navigation groups did not render.");
        search.SetCurrentValue(TextBox.TextProperty, "history");
        view.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        view.UpdateLayout();
        if (groups.Items.Count != 1 || vm.NavigationGroups.Single().Items.Single().Route != ViewNames.HistoryQueryView)
            throw new InvalidOperationException("Dynamic search binding did not filter the menu.");
        vm.OpenFirstResultCommand.Execute();
        if (!vm.NavigationGroups.Single().Items.Single().IsActive)
            throw new InvalidOperationException("Dynamic navigation selection did not update.");
        vm.Revoke();
        view.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        view.UpdateLayout();
        if (groups.Items.Count != 0 || vm.HasNavigationResults)
            throw new InvalidOperationException("Revoked route remained searchable.");
        search.SetCurrentValue(TextBox.TextProperty, "");
        view.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        if (vm.NavigationGroups.SelectMany(g => g.Items).Single().Route != ViewNames.Dashboard)
            throw new InvalidOperationException("Guest-safe catalog did not recover after search reset.");
    }

    private static void VerifyAppearance(FrameworkElement view, DesktopAppearance appearance)
    {
        var actual = view.Resources.MergedDictionaries.OfType<AntdThemeResources>().FirstOrDefault()
            ?? throw new InvalidOperationException("Antd theme resources missing.");
        var expected = global::Dbp.Preview.Internal.AppearanceTokens.Resolve(appearance.Marker).Resolve();
        if (actual.Theme != expected.Mode || !actual.Seed.Equals(expected.Seed))
            throw new InvalidOperationException("Appearance token mismatch: " + appearance.Marker);
    }

    // Exercise the plotting backend used by the actual monitoring/history
    // controls. PNGs are offscreen plot renders, not desktop screenshots.
    private static void VerifyTrendRendering(FrameworkElement view, string profile, string evidenceDirectory)
    {
        var control = view.FindName("TrendPlot") as ScottPlot.WPF.WpfPlot
            ?? throw new InvalidOperationException("Missing real TrendPlot control.");
        if (control.ActualWidth <= 0 || control.ActualHeight <= 0)
            throw new InvalidOperationException("TrendPlot did not receive a finite layout.");

        const int count = 2000;
        var start = new DateTime(2026, 1, 1, 8, 0, 0);
        var xs = Enumerable.Range(0, count).Select(i => start.AddSeconds(i).ToOADate()).ToArray();
        var ys = Enumerable.Range(0, count).Select(i => i % 97 == 0
            ? double.NaN : 42 + 6 * Math.Sin(i / 60d)).ToArray();
        var plot = control.Plot;
        string stem = Path.Combine(evidenceDirectory, profile + "-" + view.GetType().Name);

        void Refresh()
        {
            control.Refresh();
            control.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        }

        void Draw(double[] values)
        {
            plot.Clear();
            var scatter = plot.Add.Scatter(xs, values);
            // Distinct synthetic test color makes the raster assertion independent
            // of axes/grid/text. No production series styles are changed.
            scatter.Color = ScottPlot.Colors.Magenta;
            scatter.LineWidth = 3;
            scatter.MarkerSize = 0;
            plot.Axes.DateTimeTicksBottom();
            plot.Axes.AutoScale();
            Refresh();
        }

        static int CountCurvePixels(string path)
        {
            using var stream = File.OpenRead(path);
            var decoder = System.Windows.Media.Imaging.BitmapDecoder.Create(stream,
                System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            var bitmap = new System.Windows.Media.Imaging.FormatConvertedBitmap(
                decoder.Frames[0], System.Windows.Media.PixelFormats.Bgra32, null, 0);
            if (bitmap.PixelWidth != 640 || bitmap.PixelHeight != 360)
                throw new InvalidOperationException("Unexpected rendered image size.");
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
            int colored = 0;
            for (int i = 0; i < pixels.Length; i += 4)
                if (pixels[i] > 180 && pixels[i + 1] < 100 && pixels[i + 2] > 180) colored++;
            return colored;
        }

        try
        {
            Draw(ys);
            string populated = stem + "-2000.png";
            plot.SavePng(populated, 640, 360);
            if (CountCurvePixels(populated) < 100)
                throw new InvalidOperationException("Synthetic trend curve was not rasterized.");

            plot.Clear();
            Refresh();
            string cleared = stem + "-cleared.png";
            plot.SavePng(cleared, 640, 360);
            if (CountCurvePixels(cleared) != 0)
                throw new InvalidOperationException("Old synthetic curve survived Clear.");

            Draw(ys.Select(y => double.IsNaN(y) ? y : y + 10).ToArray());
            string updated = stem + "-updated.png";
            plot.SavePng(updated, 640, 360);
            if (CountCurvePixels(updated) < 100)
                throw new InvalidOperationException("Replacement trend curve was not rasterized.");
        }
        finally
        {
            plot.Clear();
            Refresh();
        }
    }

    internal static int Run(string reportPath)
    {
        using var writer = new StreamWriter(reportPath, append: false);
        var app = Application.Current;
        string context = "initialization";
        int plotCases = 0;
        int historyBindingCases = 0;
        int monitorBindingCases = 0;
        try
        {
            var evidenceDirectory = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(reportPath))!, "charts");
            Directory.CreateDirectory(evidenceDirectory);
            context = "Runtime security floor";
            if (Environment.Version.Major != 10 || Environment.Version < new Version(10, 0, 13))
                throw new InvalidOperationException("Unpatched .NET runtime: " + Environment.Version);

            // Load only the assembly, not untrusted CMS payloads or a database.
            // AssemblyVersion stays constant across servicing patches, so inspect
            // the informational version of the assembly actually resolved.
            var pkcs = System.Reflection.Assembly.Load("System.Security.Cryptography.Pkcs");
            var info = (System.Reflection.AssemblyInformationalVersionAttribute?)
                Attribute.GetCustomAttribute(pkcs, typeof(System.Reflection.AssemblyInformationalVersionAttribute));
            var versionText = info?.InformationalVersion.Split('+')[0];
            if (!Version.TryParse(versionText, out var pkcsVersion) ||
                !((pkcsVersion.Major == 8 && pkcsVersion >= new Version(8, 0, 2)) ||
                  (pkcsVersion.Major == 10 && pkcsVersion >= new Version(10, 0, 13))))
                throw new InvalidOperationException("Unverified Pkcs assembly version: " + versionText);
            writer.WriteLine($"PASS: Runtime security floor; .NET {Environment.Version}; Pkcs {versionText}; {pkcs.Location}");
            writer.Flush();

            context = "Prism infrastructure initialization";
            new SmokeBootstrapper().Run();
            writer.WriteLine("PASS " + context);
            writer.Flush();
            var settings = new MemorySettings();
            settings.SetValue("AppTheme", "Dark");
            var appearanceService = new ThemeService(settings);
            if (appearanceService.Appearance.Profile != DesktopAppearance.IndustrialDark)
                throw new InvalidOperationException("Legacy Dark setting did not migrate.");
            var profiles = new[] { DesktopAppearance.Enterprise, DesktopAppearance.IndustrialDark,
                DesktopAppearance.ModernFluent, DesktopAppearance.Minimal };
            foreach (var mode in profiles)
            {
                appearanceService.SetAppearance(mode, DesktopAppearance.ProfileDefault);
                context = mode + ": MainWindow layout";
                var shell = MainWindow.CreateForPreviewSmoke();
                var regions = new RegionManager();
                RegionManager.SetRegionManager(shell, regions);
                shell.ShowActivated = false;
                shell.ShowInTaskbar = false;
                try
                {
                    shell.Show();
                    shell.UpdateLayout();
                    shell.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
                    if (!shell.IsLoaded || shell.ActualWidth <= 0 || shell.ActualHeight <= 0)
                        throw new InvalidOperationException("Shell did not load with a valid size.");
                    var names = regions.Regions.Select(region => region.Name).ToArray();
                    if (!names.Contains("HeaderRegion") || !names.Contains("ContentRegion"))
                        throw new InvalidOperationException("Prism shell regions were not registered.");
                    VerifyAppearance(shell, appearanceService.Appearance);
                    var headerRegion = regions.Regions["HeaderRegion"];
                    var contentRegion = regions.Regions["ContentRegion"];
                    var sidebar = (ColumnDefinition)shell.FindName("SidebarColumn");
                    sidebar.Width = new GridLength(280);
                    shell.UpdateLayout();
                    shell.SetSidebarCollapsed(true);
                    shell.UpdateLayout();
                    if (!shell.IsSidebarCollapsed || sidebar.ActualWidth > 1)
                        throw new InvalidOperationException("Sidebar collapse failed.");
                    shell.SetSidebarCollapsed(false);
                    shell.UpdateLayout();
                    if (shell.IsSidebarCollapsed || Math.Abs(sidebar.ActualWidth - 280) > 1 ||
                        !ReferenceEquals(headerRegion, regions.Regions["HeaderRegion"]) ||
                        !ReferenceEquals(contentRegion, regions.Regions["ContentRegion"]))
                        throw new InvalidOperationException("Sidebar restore lost width or Region identity.");
                    var layoutSettings = new MemorySettings();
                    layoutSettings.SetValue("AntdSidebarLayout", "300|1");
                    shell.AttachSidebarSettings(layoutSettings);
                    shell.UpdateLayout();
                    if (!shell.IsSidebarCollapsed || sidebar.ActualWidth > 1)
                        throw new InvalidOperationException("Persisted collapsed layout not restored.");
                    var toggle = (Vktun.Antd.Wpf.Button)shell.FindName("SidebarToggle");
                    toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, toggle));
                    shell.UpdateLayout();
                    if (shell.IsSidebarCollapsed || Math.Abs(sidebar.ActualWidth - 300) > 1 ||
                        layoutSettings.GetValue("AntdSidebarLayout", "") != "300|0")
                        throw new InvalidOperationException("Sidebar width/expanded preference not round-tripped.");
                    VerifyWorkspace(shell);
                    foreach (var density in new[] { DesktopAppearance.Comfortable, DesktopAppearance.Compact, DesktopAppearance.Touch })
                    {
                        appearanceService.SetAppearance(mode, density);
                        shell.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
                        VerifyAppearance(shell, appearanceService.Appearance);
                        if (DesktopAppearance.Parse(settings.GetValue<string>("AntdAppearance", "")) != appearanceService.Appearance)
                            throw new InvalidOperationException("Appearance preference not persisted.");
                    }
                    appearanceService.SetAppearance(mode, DesktopAppearance.ProfileDefault);
                    shell.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
                    VerifyAppearance(shell, appearanceService.Appearance);
                }
                finally { shell.Close(); }
                writer.WriteLine("PASS " + context);
                writer.Flush();

                foreach (var type in Views)
                {
                    context = mode + ": " + type.FullName;
                    var view = (FrameworkElement)Activator.CreateInstance(type)!;
                    Window window = view as Window ?? new Window { Content = view, Width = 1280, Height = 800 };
                    // This is a real WPF visual/template load with no business commands invoked.
                    // WPF disallows ShowActivated=false for maximized windows.
                    // Keep the lock screen's real maximized/topmost state in this test.
                    window.ShowActivated = window.WindowState == WindowState.Maximized;
                    window.ShowInTaskbar = false;
                    try
                    {
                        window.Show();
                        window.UpdateLayout();
                        window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
                        if (!view.IsLoaded || view.ActualWidth <= 0 || view.ActualHeight <= 0)
                            throw new InvalidOperationException("View did not load with a valid size.");

                        // Every opted-in page must resolve its own theme dictionary,
                        // not merely load without an exception. Login deliberately
                        // retains its fixed light brand surface.
                        var expectedAppearance = type == typeof(Vk.Dbp.AccountModule.Views.LoginView)
                            ? DesktopAppearance.Parse("Light")
                            : appearanceService.Appearance;
                        VerifyAppearance(view, expectedAppearance);
                        if (view is Dabp.WpfWindow.Layout.HeaderView headerView)
                            VerifyDynamicNavigation(headerView);
                        if (view is Vk.Dbp.DeviceModule.Views.DeviceMonitorView or Vk.Dbp.DeviceModule.Views.HistoryQueryView)
                        {
                            VerifyTrendRendering(view, mode, evidenceDirectory);
                            plotCases++;
                            writer.WriteLine("PASS plot: " + context);
                            writer.Flush();
                        }
                        if (view is Vk.Dbp.DeviceModule.Views.DeviceMonitorView monitorView)
                        {
                            MonitorTrendSmoke.Verify(monitorView);
                            monitorBindingCases++;
                            writer.WriteLine("PASS monitor binding: " + context);
                            writer.Flush();
                        }
                        if (view is Vk.Dbp.DeviceModule.Views.HistoryQueryView historyView)
                        {
                            HistoryTrendSmoke.Verify(historyView, mode, evidenceDirectory);
                            historyBindingCases++;
                            writer.WriteLine("PASS history binding: " + context);
                            writer.Flush();
                        }
                    }
                    finally
                    {
                        if (window is Dabp.WpfWindow.Views.LockScreenWindow lockScreen)
                            lockScreen.AllowClose();
                        window.Close();
                    }
                    writer.WriteLine("PASS " + context);
                    writer.Flush();
                }
            }
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a =>
                a.GetName().Name?.StartsWith("HandyControl", StringComparison.OrdinalIgnoreCase) == true))
                throw new InvalidOperationException("HandyControl was loaded during smoke run.");
            // Persist a non-default profile/density combination, then reconstruct
            // the service using only the in-memory settings, as on a restart.
            context = "Appearance preference round-trip";
            appearanceService.SetAppearance(DesktopAppearance.ModernFluent, DesktopAppearance.Touch);
            if (settings.GetValue<string>("AppTheme", "") != "Light")
                throw new InvalidOperationException("Legacy color preference was not synchronized.");
            var restored = new ThemeService(settings);
            if (restored.Appearance != new DesktopAppearance(DesktopAppearance.ModernFluent, DesktopAppearance.Touch))
                throw new InvalidOperationException("Non-default appearance preference failed round-trip.");
            if (!Equals(app.Resources["Dbp.AntdPreview.ThemeMode"], restored.Appearance.Marker))
                throw new InvalidOperationException("Restored appearance marker was not applied.");
            writer.WriteLine("PASS: 4 workspace interaction and session cleanup cases (including bulk close and cycling).");
            writer.WriteLine("PASS: 4 sidebar preference restore and persistence cases.");
            writer.WriteLine("PASS: 4 dynamic navigation template, search and permission cases.");
            writer.WriteLine("PASS: 12 live density changes and appearance persistence.");
            if (plotCases != 8)
                throw new InvalidOperationException("Expected eight populated/clear/redraw chart cases.");
            if (monitorBindingCases != 4)
                throw new InvalidOperationException("Expected four monitor event-to-chart binding cases.");
            writer.WriteLine($"PASS: {monitorBindingCases} monitor event-to-chart cases; 600 point window, pause, resume, detach and reattach.");
            if (historyBindingCases != 4)
                throw new InvalidOperationException("Expected four history query-to-chart binding cases.");
            writer.WriteLine($"PASS: {historyBindingCases} history query-to-chart cases; empty, non-numeric, detach and reattach.");
            writer.WriteLine($"PASS: {plotCases} chart rendering cases; 2000 points, NaN gaps, clear and redraw; offscreen PNG evidence.");
            writer.WriteLine($"PASS: {(Views.Length + 1) * profiles.Length} layout cases; no database/engine startup; no HandyControl loaded.");
            return 0;
        }
        catch (Exception ex)
        {
            writer.WriteLine("FAIL " + context);
            writer.WriteLine(ex.ToString());
            return 1;
        }
    }
}
#endif
