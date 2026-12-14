using System;
using System.Collections.Generic;
using System.Linq;

namespace Vk.Dbp.Contracts.Navigation;

/// <summary>
/// Route-only workspace state for a single Prism content region.
/// No WPF views, view models, credentials or navigation parameters are retained.
/// A host must serialize mutations on its UI thread and recheck permission at navigation time.
/// </summary>
public sealed class WorkspaceRouteState
{
    private readonly List<string> _openRoutes = new();
    private readonly IReadOnlyList<string> _readOnlyRoutes;
    private WorkspaceClosePlan? _pendingClose;

    public WorkspaceRouteState() => _readOnlyRoutes = _openRoutes.AsReadOnly();

    public IReadOnlyList<string> OpenRoutes => _readOnlyRoutes;
    public string? ActiveRoute { get; private set; }
    public bool IsClosePending => _pendingClose is not null;

    /// <summary>
    /// Record only a confirmed successful, permitted and parameterless shell route.
    /// A successful navigation outside the workspace clears selection, not its shortcuts.
    /// </summary>
    public void OnNavigationCompleted(string route, bool success, Func<string, bool> canOpen)
    {
        ArgumentNullException.ThrowIfNull(canOpen);
        if (!success) return;
        // An independent successful navigation supersedes an outstanding close plan.
        _pendingClose = null;
        Select(route, canOpen);
    }

    /// <summary>Remove an inactive shortcut; this does not dispose a Prism view.</summary>
    public bool RemoveInactive(string route)
    {
        if (IsClosePending || ActiveRoute == route) return false;
        return _openRoutes.Remove(route);
    }

    /// <summary>
    /// Plan closing the active route by first navigating to a permitted neighbor
    /// or the fallback route. Do not remove anything until the callback confirms success.
    /// </summary>
    public WorkspaceClosePlan? PlanActiveClose(string route, string fallbackRoute, Func<string, bool> canOpen)
    {
        ArgumentNullException.ThrowIfNull(canOpen);
        if (IsClosePending || route != ActiveRoute || !_openRoutes.Contains(route)) return null;
        int index = _openRoutes.IndexOf(route);
        // Prefer the preceding tab, then the next, then a safe default.
        string? target = _openRoutes.Take(index).Reverse().Concat(_openRoutes.Skip(index + 1))
            .FirstOrDefault(canOpen);
        if (target is null && fallbackRoute != route && IsValidRoute(fallbackRoute) && canOpen(fallbackRoute))
            target = fallbackRoute;
        if (target is null) return null;
        return _pendingClose = new WorkspaceClosePlan(route, target);
    }

    /// <summary>Only the exact current plan can close its original route.</summary>
    public bool CompleteActiveClose(WorkspaceClosePlan plan, bool success, Func<string, bool> canOpen)
    {
        ArgumentNullException.ThrowIfNull(canOpen);
        if (!ReferenceEquals(_pendingClose, plan)) return false;
        _pendingClose = null;
        if (!success) return false;

        // The host reports real navigation completion, then applies current authorization.
        // If permissions changed while waiting, never create a forbidden shortcut.
        if (ActiveRoute != plan.RouteToClose || !canOpen(plan.TargetRoute)) return false;
        _openRoutes.Remove(plan.RouteToClose);
        Select(plan.TargetRoute, canOpen);
        return true;
    }

    /// <summary>Remove unauthorized shortcuts and invalidate pending close operations.</summary>
    public void Prune(Func<string, bool> canOpen)
    {
        ArgumentNullException.ThrowIfNull(canOpen);
        _openRoutes.RemoveAll(route => !canOpen(route));
        if (ActiveRoute is not null && !_openRoutes.Contains(ActiveRoute))
            ActiveRoute = null;
        if (_pendingClose is { } pending &&
            (ActiveRoute != pending.RouteToClose || !canOpen(pending.TargetRoute)))
            _pendingClose = null;
    }

    /// <summary>Called on logout or account/session replacement. No state is persisted.</summary>
    public void Reset()
    {
        _pendingClose = null;
        _openRoutes.Clear();
        ActiveRoute = null;
    }

    private void Select(string route, Func<string, bool> canOpen)
    {
        if (!IsValidRoute(route) || !canOpen(route))
        {
            ActiveRoute = null;
            return;
        }
        if (!_openRoutes.Contains(route))
            _openRoutes.Add(route);
        ActiveRoute = route;
    }

    // Parameterized/detail routes need their own identity scheme. Never collapse
    // differing entity IDs into a tab that can reopen with incorrect parameters.
    private static bool IsValidRoute(string route) =>
        !string.IsNullOrWhiteSpace(route) && route.IndexOfAny(new[] { '?', '#', '/', '\\' }) < 0;
}

/// <summary>A reference-identity token for one close operation; invalid after reset or supersession.</summary>
public sealed class WorkspaceClosePlan
{
    internal WorkspaceClosePlan(string routeToClose, string targetRoute)
    {
        RouteToClose = routeToClose;
        TargetRoute = targetRoute;
    }
    public string RouteToClose { get; }
    public string TargetRoute { get; }
}
