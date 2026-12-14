#if ANTD_PREVIEW
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Prism.Mvvm;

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

    internal static int Run(string reportPath)
    {
        // Do not resolve application VMs, containers, credentials or database connections.
        // Binding paths intentionally have no production data in this smoke run.
        ViewModelLocationProvider.SetDefaultViewModelFactory(_ => new object());
        using var writer = new StreamWriter(reportPath, append: false);
        var app = Application.Current;
        string context = "initialization";
        try
        {
            foreach (var mode in new[] { "Light", "Dark" })
            {
                app.Resources["Dbp.AntdPreview.ThemeMode"] = mode;
                context = mode + ": MainWindow layout";
                var shell = MainWindow.CreateForPreviewSmoke();
                shell.ApplyTemplate();
                if (shell.Content is FrameworkElement content)
                {
                    content.Measure(new Size(1380, 760));
                    content.Arrange(new Rect(0, 0, 1380, 760));
                    content.UpdateLayout();
                }
                shell.Close();
                writer.WriteLine("PASS " + context);
                writer.Flush();

                foreach (var type in Views)
                {
                    context = mode + ": " + type.FullName;
                    var view = (FrameworkElement)Activator.CreateInstance(type)!;
                    Window window = view as Window ?? new Window { Content = view, Width = 1280, Height = 800 };
                    // This is a real WPF visual/template load with no business commands invoked.
                    window.ShowActivated = false;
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
