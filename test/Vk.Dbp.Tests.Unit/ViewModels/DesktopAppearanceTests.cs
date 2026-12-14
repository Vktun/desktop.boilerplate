using FluentAssertions;
using Vk.Dbp.Contracts.Services;
using Xunit;

namespace Vk.Dbp.Tests.Unit.ViewModels;

public sealed class DesktopAppearanceTests
{
    [Theory]
    [InlineData(null, "Dark", "IndustrialDark", "Profile", "Dark")]
    [InlineData(null, "Light", "Enterprise", "Profile", "Light")]
    [InlineData("modernfluent|touch", "Dark", "ModernFluent", "Touch", "Light")]
    [InlineData("Minimal|Compact", null, "Minimal", "Compact", "Light")]
    [InlineData("IndustrialDark|Comfortable", "Light", "IndustrialDark", "Comfortable", "Dark")]
    [InlineData("unknown|unknown", "Dark", "IndustrialDark", "Profile", "Dark")]
    [InlineData("Enterprise|garbage", null, "Enterprise", "Profile", "Light")]
    public void Parse_NormalizesAndMigrates(string? marker, string? legacy, string profile, string density, string mode)
    {
        var preference = DesktopAppearance.Parse(marker, legacy);
        preference.Profile.Should().Be(profile);
        preference.Density.Should().Be(density);
        preference.ColorMode.Should().Be(mode);
        DesktopAppearance.Parse(preference.Marker).Should().Be(preference);
    }
}
