using System;
using System.Collections.Generic;
using Dabp.WpfWindow.Services;
using Moq;
using Prism.Navigation.Regions;
using Vk.Dbp.Contracts.Constants;
using Vk.Dbp.Contracts.Services;
using Xunit;

namespace Vk.Dbp.Tests.Unit.Services;

public sealed class PrismNavigationServiceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NavigateTo_ReportsOnlyTheActualCallbackResult(bool success)
    {
        var manager = new Mock<IRegionManager>();
        Action<NavigationResult>? completion = null;
        Uri? requestedTarget = null;
        manager.Setup(m => m.RequestNavigate(RegionNames.ContentRegion,
                It.IsAny<Uri>(), It.IsAny<Action<NavigationResult>>()))
            .Callback<string, Uri, Action<NavigationResult>>((_, target, callback) =>
            {
                requestedTarget = target;
                completion = callback;
            });

        var service = new PrismNavigationService(manager.Object);
        var events = new List<NavigationEventArgs>();
        service.NavigationCompleted += (_, args) => events.Add(args);

        service.NavigateTo("DeviceManagementView");
        Assert.Empty(events);
        Assert.NotNull(completion);
        Assert.Equal("DeviceManagementView", requestedTarget!.OriginalString);

        var result = new NavigationResult(new NavigationContext(null, requestedTarget), success);
        completion!(result);
        completion(result); // duplicate completion must not advance UI state twice

        var actual = Assert.Single(events);
        Assert.Equal("DeviceManagementView", actual.ViewName);
        Assert.Equal(success, actual.Success);
        Assert.Null(actual.ErrorMessage);
    }

    [Fact]
    public void NavigateTo_SynchronousFailure_ReportsFailureAndPreservesException()
    {
        var manager = new Mock<IRegionManager>();
        manager.Setup(m => m.RequestNavigate(RegionNames.ContentRegion,
                It.IsAny<Uri>(), It.IsAny<Action<NavigationResult>>()))
            .Throws(new InvalidOperationException("Region unavailable"));

        var service = new PrismNavigationService(manager.Object);
        var events = new List<NavigationEventArgs>();
        service.NavigationCompleted += (_, args) => events.Add(args);

        Assert.Throws<InvalidOperationException>(() => service.NavigateTo("Dashboard"));
        var actual = Assert.Single(events);
        Assert.False(actual.Success);
        Assert.Equal("Region unavailable", actual.ErrorMessage);
    }
}
