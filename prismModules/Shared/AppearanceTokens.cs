using System;
using Vk.Dbp.Contracts.Services;
using Vktun.Antd;

namespace Dbp.Preview.Internal;

/// <summary>One shared mapping from persisted appearance markers to upstream theme tokens.</summary>
internal static class AppearanceTokens
{
    internal static AntdThemeOptions Resolve(string? marker)
    {
        var appearance = DesktopAppearance.Parse(marker);
        var profile = appearance.Profile switch
        {
            DesktopAppearance.IndustrialDark => AntdDesktopThemes.IndustrialDark,
            DesktopAppearance.ModernFluent => AntdDesktopThemes.ModernFluent,
            DesktopAppearance.Minimal => AntdDesktopThemes.Minimal,
            _ => AntdDesktopThemes.Enterprise
        };
        return appearance.Density switch
        {
            DesktopAppearance.Comfortable => profile with { Density = AntdDensity.Comfortable },
            DesktopAppearance.Compact => profile with { Density = AntdDensity.Compact },
            DesktopAppearance.Touch => profile with { Density = AntdDensity.Touch },
            _ => profile
        };
    }
}
