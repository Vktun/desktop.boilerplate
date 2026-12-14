using System;
using System.Linq;
using System.Windows;
using Vk.Dbp.Services.Session;
using Prism.Navigation;
using Prism.Navigation.Regions;
using Vk.Dbp.Contracts.Services;
using Vk.Dbp.Contracts.Constants;

namespace Dabp.WpfWindow.Services;

public class PrismNavigationService : INavigationService
{
    private readonly IRegionManager _regionManager;
    private readonly IUserSession? _session;
    private (bool LoggedIn, int UserId, DateTime LoginTime) _regionIdentity;

    public PrismNavigationService(IRegionManager regionManager, IUserSession? session = null)
    {
        _regionManager = regionManager ?? throw new ArgumentNullException(nameof(regionManager));
        _session = session;
        _regionIdentity = CurrentIdentity();
    }

    private (bool, int, DateTime) CurrentIdentity() =>
        (_session?.IsLoggedIn ?? false, _session?.UserId ?? 0, _session?.LoginTime ?? default);

    private void ResetContentForSessionBoundary(string target)
    {
        if (_session is null) return;
        var identity = CurrentIdentity();
        bool signedOutLogin = !identity.Item1 && target == ViewNames.LoginView;
        if (identity == _regionIdentity && !signedOutLogin) return;

        // This is a session boundary, not ordinary page navigation. Remove
        // active and inactive views before loading the next account's page.
        // Do not dispose arbitrary container-owned objects or abort DB writes.
        if (_regionManager.Regions.ContainsRegionWithName(RegionNames.ContentRegion))
        {
            var region = _regionManager.Regions[RegionNames.ContentRegion];
            foreach (var view in region.Views.ToArray())
                region.Remove(view);
            region.NavigationService.Journal.Clear();
        }
        _regionIdentity = identity;
    }

    public event EventHandler<NavigationEventArgs>? NavigationCompleted;

    public void NavigateTo(string viewName, object? parameters = null)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => NavigateTo(viewName, parameters));
            return;
        }

        var requestIdentity = CurrentIdentity();
        int completed = 0;

        // Prism may defer navigation for an unsaved-changes confirmation.
        // Only its callback can confirm that the requested view was activated.
        void Complete(bool success, string? errorMessage)
        {
            if (System.Threading.Interlocked.Exchange(ref completed, 1) != 0)
                return;
            // Do not publish a success notification from a previous account.
            if (requestIdentity != CurrentIdentity())
            {
                success = false;
                errorMessage = "Session changed during navigation.";
            }
            NavigationCompleted?.Invoke(this, new NavigationEventArgs
            {
                ViewName = viewName,
                Parameters = parameters,
                Success = success,
                ErrorMessage = errorMessage
            });
        }

        try
        {
            var target = new Uri(viewName, UriKind.RelativeOrAbsolute);
            ResetContentForSessionBoundary(viewName);
            // Use the Prism 9 interface overload, not the convenience extension.
            _regionManager.RequestNavigate(RegionNames.ContentRegion, target,
                result => Complete(result.Success, result.Exception?.Message),
                parameters as INavigationParameters ?? new NavigationParameters());
        }
        catch (InvalidOperationException ex)
        {
            Complete(false, ex.Message);
            throw;
        }
        catch (ArgumentException ex)
        {
            Complete(false, ex.Message);
            throw;
        }
    }

    public void NavigateTo<TView>(object? parameters = null)
    {
        NavigateTo(typeof(TView).Name, parameters);
    }

    public void GoBack()
    {
        throw new NotSupportedException("Prism region navigation back stack is not implemented in this service.");
    }
}
