using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using Dabp.WpfWindow.Services;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;
using Vk.Dbp.Contracts.Constants;
using Vk.Dbp.Contracts.Navigation;
using Vk.Dbp.Contracts.Services;
using Vk.Dbp.Services.Session;

namespace Dabp.WpfWindow.ViewModels;

/// <summary>
/// Session-scoped shortcut tabs over the existing single ContentRegion.
/// The controller never owns or disposes business views.
/// </summary>
public sealed class WorkspaceTabsViewModel : BindableBase, IDisposable
{
    private readonly INavigationService _navigation;
    private readonly IMenuPermissionFilter _permissions;
    private readonly IUserSession _session;
    private readonly INotifyPropertyChanged? _sessionNotifier;
    private readonly WorkspaceRouteState _state = new();
    private WorkspaceRequest? _pending;
    private (bool LoggedIn, int UserId, DateTime LoginTime) _identity;
    private bool _disposed;

    // Empty Prism parameters carry only reference identity in NavigationCompleted.
    // They contain no route parameters and cannot be mistaken for a detail route.
    private sealed class WorkspaceRequest : NavigationParameters
    {
        public WorkspaceRequest(WorkspaceTabsViewModel owner, string route, WorkspaceClosePlan? close, string[]? bulkClose)
        {
            Owner = owner;
            Route = route;
            Close = close;
            BulkClose = bulkClose;
        }
        public WorkspaceTabsViewModel Owner { get; }
        public string Route { get; }
        public WorkspaceClosePlan? Close { get; }
        public string[]? BulkClose { get; }
    }

    private IReadOnlyList<WorkspaceTabItem> _tabs = Array.Empty<WorkspaceTabItem>();
    public IReadOnlyList<WorkspaceTabItem> Tabs
    {
        get => _tabs;
        private set => SetProperty(ref _tabs, value);
    }

    public string? ActiveRoute => _state.ActiveRoute;
    public bool HasTabs => Tabs.Count > 0;
    public bool CanInteract => !_disposed && _session.IsLoggedIn && !_session.IsLocked && _pending is null;
    public DelegateCommand<string> ActivateCommand { get; }
    public DelegateCommand<string> CloseCommand { get; }
    public DelegateCommand<string> CloseOthersCommand { get; }
    public DelegateCommand<string> CloseRightCommand { get; }

    public WorkspaceTabsViewModel(INavigationService navigation, IMenuPermissionFilter permissions, IUserSession session)
    {
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _permissions = permissions ?? throw new ArgumentNullException(nameof(permissions));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _identity = CurrentIdentity();
        ActivateCommand = new DelegateCommand<string>(Activate, CanActivate);
        CloseCommand = new DelegateCommand<string>(Close, CanClose);
        CloseOthersCommand = new DelegateCommand<string>(route => CloseGroup(route, false), route => CanCloseGroup(route, false));
        CloseRightCommand = new DelegateCommand<string>(route => CloseGroup(route, true), route => CanCloseGroup(route, true));
        _navigation.NavigationCompleted += OnNavigationCompleted;
        _sessionNotifier = session as INotifyPropertyChanged;
        if (_sessionNotifier is not null)
            _sessionNotifier.PropertyChanged += OnSessionChanged;
        Refresh();
    }

    private (bool, int, DateTime) CurrentIdentity() => (_session.IsLoggedIn, _session.UserId, _session.LoginTime);

    private bool CanOpen(string route) => _session.IsLoggedIn &&
        MenuPermissionConfig.GetMenuItem(route) is not null && _permissions.IsMenuVisible(route);

    private bool CanActivate(string? route) => CanInteract && route is not null &&
        route != _state.ActiveRoute && _state.OpenRoutes.Contains(route) && CanOpen(route);

    private bool CanClose(string? route) => CanInteract && route is not null &&
        route != ViewNames.Dashboard && _state.OpenRoutes.Contains(route) && CanOpen(route);

    private void Activate(string route)
    {
        SynchronizeSession();
        if (!CanActivate(route)) { Refresh(); return; }
        Request(route, null);
    }

    private void Close(string route)
    {
        SynchronizeSession();
        if (!CanClose(route)) { Refresh(); return; }
        if (_state.ActiveRoute != route)
        {
            _state.RemoveInactive(route);
            Refresh();
            return;
        }
        var plan = _state.PlanActiveClose(route, ViewNames.Dashboard, CanOpen);
        if (plan is not null) Request(plan.TargetRoute, plan);
        else Refresh();
    }

    private string[] GetCloseGroup(string? anchor, bool rightOnly)
    {
        var routes = _state.OpenRoutes.ToArray();
        var index = Array.IndexOf(routes, anchor);
        if (index < 0) return Array.Empty<string>();
        return routes.Where((route, i) => route != ViewNames.Dashboard && route != anchor &&
            (!rightOnly || i > index)).ToArray();
    }

    private bool CanCloseGroup(string? anchor, bool rightOnly) =>
        CanInteract && anchor is not null && CanOpen(anchor) && GetCloseGroup(anchor, rightOnly).Length > 0;

    private void CloseGroup(string anchor, bool rightOnly)
    {
        SynchronizeSession();
        if (!CanCloseGroup(anchor, rightOnly)) { Refresh(); return; }
        var candidates = GetCloseGroup(anchor, rightOnly);
        if (_state.ActiveRoute is { } active && candidates.Contains(active))
        {
            // Leave the active page through ordinary Prism navigation. Do not
            // remove even inactive shortcuts until the complete request succeeds.
            Request(anchor, null, candidates);
            return;
        }
        foreach (var route in candidates) _state.RemoveInactive(route);
        Refresh();
    }

    public bool Cycle(bool backwards)
    {
        SynchronizeSession();
        var routes = _state.OpenRoutes.Where(CanOpen).ToArray();
        if (!CanInteract || routes.Length < 2) { Refresh(); return false; }
        int index = Array.IndexOf(routes, _state.ActiveRoute);
        int next = index < 0 ? (backwards ? routes.Length - 1 : 0) :
            (index + (backwards ? -1 : 1) + routes.Length) % routes.Length;
        if (!CanActivate(routes[next])) return false;
        Request(routes[next], null);
        return true;
    }

    private void Request(string route, WorkspaceClosePlan? plan, string[]? bulkClose = null)
    {
        var request = new WorkspaceRequest(this, route, plan, bulkClose);
        _pending = request;
        Refresh();
        try { _navigation.NavigateTo(route, request); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            // The service normally reports a synchronous failure before throwing.
            // If an alternative navigator doesn't, release this exact pending plan.
            if (ReferenceEquals(_pending, request))
            {
                _pending = null;
                if (plan is not null) _state.CompleteActiveClose(plan, false, CanOpen);
                Refresh();
            }
            System.Diagnostics.Debug.WriteLine($"Workspace navigation failed: {ex.Message}");
        }
    }

    private void OnNavigationCompleted(object? sender, NavigationEventArgs e) => OnUi(() =>
    {
        if (_disposed) return;
        SynchronizeSession();
        if (!_session.IsLoggedIn) { Refresh(); return; }

        if (e.Parameters is WorkspaceRequest own)
        {
            // Ignore stale completions from a previous session or superseded request.
            if (!ReferenceEquals(own.Owner, this) || !ReferenceEquals(_pending, own)) { Refresh(); return; }
            _pending = null;
            bool success = e.Success && e.ViewName == own.Route && CanOpen(own.Route);
            if (own.Close is { } close)
                _state.CompleteActiveClose(close, success, CanOpen);
            else
            {
                _state.OnNavigationCompleted(own.Route, success, CanOpen);
                if (success && own.BulkClose is { } candidates)
                    foreach (var route in candidates)
                        if (route != ViewNames.Dashboard) _state.RemoveInactive(route);
            }
        }
        else if (e.Success)
        {
            _pending = null;
            // Only parameterless menu routes can be replayed safely.
            _state.OnNavigationCompleted(e.Parameters is null ? e.ViewName : string.Empty, true, CanOpen);
        }
        Refresh();
    });

    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IUserSession.IsLoggedIn) or nameof(IUserSession.UserId) or
            nameof(IUserSession.LoginTime) or nameof(IUserSession.Permissions) or nameof(IUserSession.IsLocked)
            or null or "")
            OnUi(() => { if (!_disposed) { SynchronizeSession(); Refresh(); } });
    }

    private void SynchronizeSession()
    {
        var current = CurrentIdentity();
        if (current != _identity || !current.Item1)
        {
            _identity = current;
            _pending = null;
            _state.Reset();
        }
        _permissions.RefreshPermissions();
        _state.Prune(CanOpen);
        if (_pending is { } pending && (!CanOpen(pending.Route) ||
            (pending.Close is not null && !_state.IsClosePending)))
            _pending = null;
    }

    private void Refresh()
    {
        Tabs = _state.OpenRoutes.Select(route => new WorkspaceTabItem(route,
            MenuPermissionConfig.GetMenuItem(route)?.DisplayName ?? route,
            route == _state.ActiveRoute, route != ViewNames.Dashboard)).ToArray();
        RaisePropertyChanged(nameof(ActiveRoute));
        RaisePropertyChanged(nameof(HasTabs));
        RaisePropertyChanged(nameof(CanInteract));
        ActivateCommand.RaiseCanExecuteChanged();
        CloseCommand.RaiseCanExecuteChanged();
        CloseOthersCommand.RaiseCanExecuteChanged();
        CloseRightCommand.RaiseCanExecuteChanged();
    }

    private static void OnUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
            dispatcher.BeginInvoke(action);
        else
            action();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _navigation.NavigationCompleted -= OnNavigationCompleted;
        if (_sessionNotifier is not null)
            _sessionNotifier.PropertyChanged -= OnSessionChanged;
        _pending = null;
        _state.Reset();
        Refresh();
    }
}

public sealed record WorkspaceTabItem(string Route, string Title, bool IsActive, bool CanClose);
