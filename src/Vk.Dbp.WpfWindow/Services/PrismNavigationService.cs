using System;
using Prism.Navigation.Regions;
using Vk.Dbp.Contracts.Services;
using Vk.Dbp.Contracts.Constants;

namespace Dabp.WpfWindow.Services;

public class PrismNavigationService : INavigationService
{
    private readonly IRegionManager _regionManager;

    public PrismNavigationService(IRegionManager regionManager)
    {
        _regionManager = regionManager ?? throw new ArgumentNullException(nameof(regionManager));
    }

    public event EventHandler<NavigationEventArgs>? NavigationCompleted;

    public void NavigateTo(string viewName, object? parameters = null)
    {
        int completed = 0;

        // Prism may defer navigation for an unsaved-changes confirmation.
        // Only its callback can confirm that the requested view was activated.
        void Complete(bool success, string? errorMessage)
        {
            if (System.Threading.Interlocked.Exchange(ref completed, 1) != 0)
                return;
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
            if (parameters is NavigationParameters navigationParameters)
            {
                _regionManager.RequestNavigate(RegionNames.ContentRegion, target,
                    result => Complete(result.Result == true, result.Error?.Message), navigationParameters);
            }
            else
            {
                _regionManager.RequestNavigate(RegionNames.ContentRegion, target,
                    result => Complete(result.Result == true, result.Error?.Message));
            }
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
