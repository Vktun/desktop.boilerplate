using System.Linq;
using Vk.Dbp.Contracts.Navigation;
using Xunit;

namespace Vk.Dbp.Tests.Unit.ViewModels;

public sealed class ShellNavigationCatalogTests
{
    [Fact]
    public void FullMenu_ContainsEveryOriginalShellRouteInStableGroupOrder()
    {
        var groups = ShellNavigationCatalog.Build(_ => true, null, "DeviceManagementView");
        Assert.Equal(new[] { "工作空间", "设备与数据", "告警与管理" }, groups.Select(g => g.Title));
        var items = groups.SelectMany(g => g.Items).ToArray();
        Assert.Equal(ShellMenuDefinitions.All.Where(d => d.IsShellMenu).Select(d => d.Name), items.Select(i => i.Route));
        Assert.Single(items.Where(i => i.IsActive));
        Assert.Equal("DeviceManagementView", items.Single(i => i.IsActive).Route);
    }

    [Fact]
    public void Filter_RemovesUnauthorizedRoutesAndEmptyGroupsBeforeSearch()
    {
        var groups = ShellNavigationCatalog.Build(r => r == "Dashboard" || r == "HistoryQueryView", "设备", null);
        var group = Assert.Single(groups);
        Assert.Equal("设备与数据", group.Title);
        Assert.Equal("HistoryQueryView", Assert.Single(group.Items).Route);
        Assert.Empty(ShellNavigationCatalog.Build(r => r == "Dashboard", "admin", null));
    }

    [Theory]
    [InlineData("  REPORT excel  ", "ReportCenterView")]
    [InlineData("报警 alarm", "AlarmRecord")]
    [InlineData("趋势 history", "HistoryQueryView")]
    [InlineData("DeviceManagementView", "DeviceManagementView")]
    public void Search_MatchesAllTermsAcrossNamesAndAliases(string query, string expected)
    {
        var groups = ShellNavigationCatalog.Build(_ => true, query, null);
        Assert.Equal(expected, Assert.Single(groups.SelectMany(g => g.Items)).Route);
    }
}
