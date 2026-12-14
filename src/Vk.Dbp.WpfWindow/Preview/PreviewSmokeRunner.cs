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

    internal static int Run(string reportPath)
    {
        using var writer = new StreamWriter(reportPath, append: false);
        var app = Application.Current;
        string context = "initialization";
        try
        {
            context = "Prism infrastructure initialization";
            new SmokeBootstrapper().Run();
            writer.WriteLine("PASS " + context);
            writer.Flush();
            foreach (var mode in new[] { "Light", "Dark" })
            {
                app.Resources["Dbp.AntdPreview.ThemeMode"] = mode;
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
            writer.WriteLine($"PASS: {(Views.Length + 1) * 2} layout cases; no database/engine startup; no HandyControl loaded.");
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
