using Vk.Dbp.Contracts.Navigation;
using Xunit;

namespace Vk.Dbp.Tests.Unit.ViewModels;

public sealed class SidebarLayoutTests
{
    [Theory]
    [InlineData(null, 240, false)]
    [InlineData("280.5|1", 280.5, true)]
    [InlineData("10|0", 200, false)]
    [InlineData("999|1", 340, true)]
    [InlineData("NaN|1", 240, false)]
    [InlineData("Infinity|0", 240, false)]
    [InlineData("280|bad", 240, false)]
    public void Parse_ValidatesAndRoundTrips(string? marker, double width, bool collapsed)
    {
        var layout = SidebarLayout.Parse(marker);
        Assert.Equal(width, layout.Width);
        Assert.Equal(collapsed, layout.Collapsed);
        Assert.Equal(layout, SidebarLayout.Parse(layout.Marker));
    }
}
