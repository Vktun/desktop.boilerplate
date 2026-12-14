using System;
using System.Collections.Generic;
using Dabp.WpfWindow.Services;
using Dabp.WpfWindow.ViewModels;
using Vk.Dbp.Contracts.Constants;
using Vk.Dbp.Contracts.Services;
using Vk.Dbp.Services.Session;
using Xunit;

namespace Vk.Dbp.Tests.Unit.ViewModels;

public sealed class WorkspaceTabsViewModelTests
{
    private sealed class Navigator : INavigationService
    {
        public event EventHandler<NavigationEventArgs>? NavigationCompleted;
        public string? Target { get; private set; }
        public object? Parameters { get; private set; }
        public void NavigateTo(string viewName, object? parameters = null)
        { Target = viewName; Parameters = parameters; }
        public void NavigateTo<TView>(object? parameters = null) => NavigateTo(typeof(TView).Name, parameters);
        public void GoBack() => throw new NotSupportedException();
        public void Complete(bool success) => Report(Target!, Parameters, success);
        public void Report(string route, object? parameters = null, bool success = true)
            => NavigationCompleted?.Invoke(this, new NavigationEventArgs
            { ViewName = route, Parameters = parameters, Success = success });
    }

    private static (UserSession, Navigator, WorkspaceTabsViewModel) Create()
    {
        var session = new UserSession();
        session.Login(1, "operator", "Operator", "", "");
        session.SetPermissions(new List<string> { ViewNames.DeviceManagementView, ViewNames.HistoryQueryView });
        var nav = new Navigator();
        return (session, nav, new WorkspaceTabsViewModel(nav, new MenuPermissionFilter(session), session));
    }

    [Fact]
    public void ActiveClose_OnlyMatchingSuccessfulCallbackRemovesTab()
    {
        var (_, nav, vm) = Create();
        using var scope = vm;
        nav.Report(ViewNames.Dashboard);
        nav.Report(ViewNames.DeviceManagementView);
        vm.CloseCommand.Execute(ViewNames.DeviceManagementView);
        Assert.Equal(ViewNames.Dashboard, nav.Target);
        Assert.False(vm.CanInteract);
        nav.Complete(false);
        Assert.Equal(2, vm.Tabs.Count);
        Assert.Equal(ViewNames.DeviceManagementView, vm.ActiveRoute);
        vm.CloseCommand.Execute(ViewNames.DeviceManagementView);
        nav.Complete(true);
        Assert.Single(vm.Tabs);
        Assert.Equal(ViewNames.Dashboard, vm.ActiveRoute);
        Assert.False(vm.CloseCommand.CanExecute(ViewNames.Dashboard));
    }

    [Fact]
    public void ParameterizedOrUnpermittedNavigation_DoesNotCreateShortcut()
    {
        var (_, nav, vm) = Create();
        using var scope = vm;
        nav.Report(ViewNames.Dashboard);
        nav.Report(ViewNames.DeviceManagementView, new Prism.Navigation.NavigationParameters { { "id", 42 } });
        Assert.Single(vm.Tabs);
        Assert.Null(vm.ActiveRoute);
        nav.Report(ViewNames.AlarmRecord);
        Assert.Single(vm.Tabs);
        Assert.Null(vm.ActiveRoute);
    }

    [Fact]
    public void LogoutAndNewSession_IgnoreOldOwnedCallback()
    {
        var (session, nav, vm) = Create();
        using var scope = vm;
        nav.Report(ViewNames.Dashboard);
        nav.Report(ViewNames.DeviceManagementView);
        vm.ActivateCommand.Execute(ViewNames.Dashboard);
        var old = nav.Parameters;
        session.Logout();
        Assert.Empty(vm.Tabs);
        session.Login(2, "other", "Other", "", "");
        nav.Report(ViewNames.Dashboard, old);
        Assert.Empty(vm.Tabs);
        nav.Report(ViewNames.Dashboard);
        Assert.Single(vm.Tabs);
    }

    [Fact]
    public void PermissionsAndLock_InvalidateTabCommands()
    {
        var (session, nav, vm) = Create();
        using var scope = vm;
        nav.Report(ViewNames.Dashboard);
        nav.Report(ViewNames.DeviceManagementView);
        session.Lock("test");
        Assert.False(vm.CanInteract);
        Assert.False(vm.CloseCommand.CanExecute(ViewNames.DeviceManagementView));
        session.Unlock();
        Assert.True(vm.CanInteract);
        session.SetPermissions(new List<string>());
        Assert.Single(vm.Tabs);
        Assert.Null(vm.ActiveRoute);
        Assert.False(vm.ActivateCommand.CanExecute(ViewNames.DeviceManagementView));
    }

    [Fact]
    public void IndependentNavigation_SupersedesPendingCloseAndDisposeUnsubscribes()
    {
        var (_, nav, vm) = Create();
        nav.Report(ViewNames.Dashboard);
        nav.Report(ViewNames.DeviceManagementView);
        vm.CloseCommand.Execute(ViewNames.DeviceManagementView);
        var old = nav.Parameters;
        nav.Report(ViewNames.HistoryQueryView);
        nav.Report(ViewNames.Dashboard, old);
        Assert.Equal(ViewNames.HistoryQueryView, vm.ActiveRoute);
        Assert.Equal(3, vm.Tabs.Count);
        vm.Dispose();
        nav.Report(ViewNames.Dashboard);
        Assert.Empty(vm.Tabs);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BulkClose_ActiveTabRequiresSuccessfulNavigation(bool rightOnly)
    {
        var (_, nav, vm) = Create();
        using var scope = vm;
        nav.Report(ViewNames.Dashboard);
        nav.Report(ViewNames.DeviceManagementView);
        nav.Report(ViewNames.HistoryQueryView);
        var command = rightOnly ? vm.CloseRightCommand : vm.CloseOthersCommand;
        command.Execute(ViewNames.Dashboard);
        Assert.Equal(ViewNames.Dashboard, nav.Target);
        Assert.Equal(3, vm.Tabs.Count);
        nav.Complete(false);
        Assert.Equal(3, vm.Tabs.Count);
        Assert.Equal(ViewNames.HistoryQueryView, vm.ActiveRoute);
        command.Execute(ViewNames.Dashboard);
        nav.Complete(true);
        Assert.Single(vm.Tabs);
        Assert.Equal(ViewNames.Dashboard, vm.ActiveRoute);
    }

    [Fact]
    public void CloseRight_LeavesPinnedAndActiveTabsWhenOnlyInactiveShortcutsClose()
    {
        var (_, nav, vm) = Create();
        using var scope = vm;
        nav.Report(ViewNames.Dashboard);
        nav.Report(ViewNames.DeviceManagementView);
        nav.Report(ViewNames.HistoryQueryView);
        nav.Report(ViewNames.DeviceManagementView);
        vm.CloseRightCommand.Execute(ViewNames.DeviceManagementView);
        Assert.Equal(2, vm.Tabs.Count);
        Assert.Equal(ViewNames.DeviceManagementView, vm.ActiveRoute);
        Assert.Null(nav.Target);
        Assert.False(vm.CloseRightCommand.CanExecute(ViewNames.DeviceManagementView));
    }

    [Fact]
    public void Cycle_WrapsAndRespectsPendingAndLockedState()
    {
        var (session, nav, vm) = Create();
        using var scope = vm;
        nav.Report(ViewNames.Dashboard);
        nav.Report(ViewNames.DeviceManagementView);
        Assert.True(vm.Cycle(false));
        Assert.Equal(ViewNames.Dashboard, nav.Target);
        Assert.False(vm.Cycle(false));
        nav.Complete(false);
        Assert.Equal(ViewNames.DeviceManagementView, vm.ActiveRoute);
        Assert.True(vm.Cycle(true));
        nav.Complete(true);
        Assert.Equal(ViewNames.Dashboard, vm.ActiveRoute);
        session.Lock("test");
        Assert.False(vm.Cycle(false));
        Assert.False(vm.CloseOthersCommand.CanExecute(ViewNames.Dashboard));
    }

}
