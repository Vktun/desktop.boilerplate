using System;
using System.Collections.Generic;
using Dabp.WpfWindow.Services;
using Moq;
using Prism.Navigation;
using Prism.Navigation.Regions;
using Vk.Dbp.Contracts.Constants;
using Vk.Dbp.Contracts.Services;
using Xunit;
using Vk.Dbp.Services.Session;
using System.Linq;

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
                It.IsAny<Uri>(), It.IsAny<Action<NavigationResult>>(), It.IsAny<INavigationParameters>()))
            .Callback<string, Uri, Action<NavigationResult>, INavigationParameters>((_, target, callback, _) =>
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
    public void NavigateTo_ReportsCallbackExceptionAndPreservesParameters()
    {
        var manager = new Mock<IRegionManager>();
        var parameters = new NavigationParameters { { "sample", 42 } };
        manager.Setup(m => m.RequestNavigate(RegionNames.ContentRegion,
                It.IsAny<Uri>(), It.IsAny<Action<NavigationResult>>(), parameters))
            .Callback<string, Uri, Action<NavigationResult>, INavigationParameters>((_, uri, callback, _) =>
                callback(new NavigationResult(new NavigationContext(null!, uri), new InvalidOperationException("Target failed"))));
        var service = new PrismNavigationService(manager.Object);
        NavigationEventArgs? actual = null;
        service.NavigationCompleted += (_, args) => actual = args;

        service.NavigateTo("Dashboard", parameters);

        Assert.NotNull(actual);
        Assert.False(actual!.Success);
        Assert.Equal("Target failed", actual.ErrorMessage);
        Assert.Same(parameters, actual.Parameters);
    }

    [Fact]
    public void NavigateTo_SynchronousFailure_ReportsFailureAndPreservesException()
    {
        var manager = new Mock<IRegionManager>();
        manager.Setup(m => m.RequestNavigate(RegionNames.ContentRegion,
                It.IsAny<Uri>(), It.IsAny<Action<NavigationResult>>(), It.IsAny<INavigationParameters>()))
            .Throws(new InvalidOperationException("Region unavailable"));

        var service = new PrismNavigationService(manager.Object);
        var events = new List<NavigationEventArgs>();
        service.NavigationCompleted += (_, args) => events.Add(args);

        Assert.Throws<InvalidOperationException>(() => service.NavigateTo("Dashboard"));
        var actual = Assert.Single(events);
        Assert.False(actual.Success);
        Assert.Equal("Region unavailable", actual.ErrorMessage);
    }

    [Fact]
    public void SessionBoundary_RemovesAllContentViewsAndClearsJournalBeforeRequest()
    {
        var session = new UserSession();
        session.Login(1, "first", "First", "", "");
        var manager = new Mock<IRegionManager>();
        var region = new Mock<IRegion>();
        var regions = new Mock<IRegionCollection>();
        var journal = new Mock<IRegionNavigationJournal>();
        var regionNavigation = new Mock<IRegionNavigationService>();
        regionNavigation.SetupGet(n => n.Journal).Returns(journal.Object);
        region.SetupGet(n => n.NavigationService).Returns(regionNavigation.Object);
        var oldViews = new List<object> { new object(), new object() };
        var snapshot = oldViews.ToArray();
        var views = new Mock<IViewsCollection>();
        views.Setup(v => v.GetEnumerator()).Returns(() => oldViews.GetEnumerator());
        region.SetupGet(v => v.Views).Returns(views.Object);
        region.Setup(v => v.Remove(It.IsAny<object>())).Callback<object>(view => oldViews.Remove(view));
        regions.Setup(v => v.ContainsRegionWithName(RegionNames.ContentRegion)).Returns(true);
        regions.Setup(v => v[RegionNames.ContentRegion]).Returns(region.Object);
        manager.SetupGet(v => v.Regions).Returns(regions.Object);
        var service = new PrismNavigationService(manager.Object, session);

        service.NavigateTo(ViewNames.Dashboard);
        Assert.Equal(2, oldViews.Count);
        journal.Verify(j => j.Clear(), Times.Never);

        session.Logout();
        manager.Setup(m => m.RequestNavigate(RegionNames.ContentRegion,
                It.IsAny<Uri>(), It.IsAny<Action<NavigationResult>>(), It.IsAny<INavigationParameters>()))
            .Callback<string, Uri, Action<NavigationResult>, INavigationParameters>((_, uri, callback, _) =>
            {
                Assert.Empty(oldViews);
                journal.Verify(j => j.Clear(), Times.Once);
                callback(new NavigationResult(new NavigationContext(null!, uri), true));
            });
        service.NavigateTo(ViewNames.LoginView);
        foreach (var view in snapshot) region.Verify(v => v.Remove(view), Times.Once);
    }

    [Fact]
    public void DelayedCallbackFromPriorSession_IsNotReportedAsSuccess()
    {
        var session = new UserSession();
        session.Login(1, "first", "First", "", "");
        var manager = new Mock<IRegionManager>();
        Action<NavigationResult>? complete = null;
        manager.Setup(m => m.RequestNavigate(RegionNames.ContentRegion, It.IsAny<Uri>(),
                It.IsAny<Action<NavigationResult>>(), It.IsAny<INavigationParameters>()))
            .Callback<string, Uri, Action<NavigationResult>, INavigationParameters>((_, _, callback, _) => complete = callback);
        var service = new PrismNavigationService(manager.Object, session);
        NavigationEventArgs? actual = null;
        service.NavigationCompleted += (_, e) => actual = e;
        service.NavigateTo(ViewNames.DeviceManagementView);
        session.Logout();
        session.Login(2, "second", "Second", "", "");
        complete!(new NavigationResult(true));
        Assert.NotNull(actual);
        Assert.False(actual!.Success);
    }

}
