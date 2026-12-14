using System.Linq;
using Vk.Dbp.Contracts.Navigation;
using Xunit;

namespace Vk.Dbp.Tests.Unit.ViewModels;

public sealed class WorkspaceRouteStateTests
{
    private static bool Allowed(string route) => route is "Dashboard" or "DeviceManagementView" or "HistoryQueryView";

    [Fact]
    public void ConfirmedNavigation_DeduplicatesAndIgnoresFailure()
    {
        var state = new WorkspaceRouteState();
        state.OnNavigationCompleted("Dashboard", true, Allowed);
        state.OnNavigationCompleted("DeviceManagementView", true, Allowed);
        state.OnNavigationCompleted("Dashboard", true, Allowed);
        state.OnNavigationCompleted("HistoryQueryView", false, Allowed);
        Assert.Equal(new[] { "Dashboard", "DeviceManagementView" }, state.OpenRoutes);
        Assert.Equal("Dashboard", state.ActiveRoute);
    }

    [Fact]
    public void NonWorkspaceAndParameterizedRoutes_ClearSelectionWithoutOpeningShortcut()
    {
        var state = new WorkspaceRouteState();
        state.OnNavigationCompleted("Dashboard", true, Allowed);
        state.OnNavigationCompleted("LoginView", true, Allowed);
        Assert.Null(state.ActiveRoute);
        state.OnNavigationCompleted("DeviceManagementView?id=42", true, _ => true);
        Assert.Null(state.ActiveRoute);
        Assert.Equal(new[] { "Dashboard" }, state.OpenRoutes);
    }

    [Fact]
    public void ActiveClose_WaitsForNavigationAndPreservesOnCancel()
    {
        var state = new WorkspaceRouteState();
        state.OnNavigationCompleted("Dashboard", true, Allowed);
        state.OnNavigationCompleted("DeviceManagementView", true, Allowed);
        var plan = state.PlanActiveClose("DeviceManagementView", "Dashboard", Allowed);
        Assert.NotNull(plan);
        Assert.Equal("Dashboard", plan!.TargetRoute);
        Assert.True(state.IsClosePending);
        Assert.False(state.RemoveInactive("Dashboard"));
        Assert.False(state.CompleteActiveClose(plan, false, Allowed));
        Assert.Equal("DeviceManagementView", state.ActiveRoute);
        Assert.Equal(2, state.OpenRoutes.Count);

        plan = state.PlanActiveClose("DeviceManagementView", "Dashboard", Allowed);
        Assert.True(state.CompleteActiveClose(plan!, true, Allowed));
        Assert.Equal("Dashboard", state.ActiveRoute);
        Assert.Equal(new[] { "Dashboard" }, state.OpenRoutes);
    }

    [Fact]
    public void ClosingLastRoute_UsesPermittedFallbackButCannotCloseFallbackItself()
    {
        var state = new WorkspaceRouteState();
        state.OnNavigationCompleted("HistoryQueryView", true, Allowed);
        var plan = state.PlanActiveClose("HistoryQueryView", "Dashboard", Allowed);
        Assert.NotNull(plan);
        Assert.True(state.CompleteActiveClose(plan!, true, Allowed));
        Assert.Equal(new[] { "Dashboard" }, state.OpenRoutes);
        Assert.Null(state.PlanActiveClose("Dashboard", "Dashboard", Allowed));
    }

    [Fact]
    public void PermissionChangeAndSessionReset_InvalidatePendingPlans()
    {
        var state = new WorkspaceRouteState();
        state.OnNavigationCompleted("Dashboard", true, Allowed);
        state.OnNavigationCompleted("DeviceManagementView", true, Allowed);
        var pending = state.PlanActiveClose("DeviceManagementView", "Dashboard", Allowed)!;
        state.Prune(route => route == "Dashboard");
        Assert.Equal(new[] { "Dashboard" }, state.OpenRoutes);
        Assert.Null(state.ActiveRoute);
        Assert.False(state.CompleteActiveClose(pending, true, Allowed));

        state.OnNavigationCompleted("DeviceManagementView", true, Allowed);
        pending = state.PlanActiveClose("DeviceManagementView", "Dashboard", Allowed)!;
        state.Reset();
        Assert.Empty(state.OpenRoutes);
        Assert.Null(state.ActiveRoute);
        Assert.False(state.CompleteActiveClose(pending, true, Allowed));
    }

    [Fact]
    public void InactiveClose_RemovesOnlyShortcutAndKeepsActiveSelection()
    {
        var state = new WorkspaceRouteState();
        state.OnNavigationCompleted("Dashboard", true, Allowed);
        state.OnNavigationCompleted("DeviceManagementView", true, Allowed);
        Assert.False(state.RemoveInactive("DeviceManagementView"));
        Assert.True(state.RemoveInactive("Dashboard"));
        Assert.Equal("DeviceManagementView", state.ActiveRoute);
        Assert.Equal(new[] { "DeviceManagementView" }, state.OpenRoutes);
    }

    [Fact]
    public void IndependentNavigation_SupersedesOldClosePlan()
    {
        var state = new WorkspaceRouteState();
        state.OnNavigationCompleted("Dashboard", true, Allowed);
        state.OnNavigationCompleted("DeviceManagementView", true, Allowed);
        var pending = state.PlanActiveClose("DeviceManagementView", "Dashboard", Allowed)!;
        state.OnNavigationCompleted("HistoryQueryView", true, Allowed);
        Assert.False(state.CompleteActiveClose(pending, true, Allowed));
        Assert.Contains("DeviceManagementView", state.OpenRoutes);
        Assert.Equal("HistoryQueryView", state.ActiveRoute);
    }
}
