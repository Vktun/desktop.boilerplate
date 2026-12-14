using System;
using System.Globalization;

namespace Vk.Dbp.Contracts.Navigation;

/// <summary>Local visual preference only. No account or route information is persisted.</summary>
public sealed record SidebarLayout(double Width, bool Collapsed)
{
    public const double DefaultWidth = 240;
    public static double NormalizeWidth(double width) =>
        double.IsFinite(width) ? Math.Clamp(width, 200, 340) : DefaultWidth;

    public string Marker => NormalizeWidth(Width).ToString("R", CultureInfo.InvariantCulture) +
        "|" + (Collapsed ? "1" : "0");

    public static SidebarLayout Parse(string? marker)
    {
        var parts = marker?.Split('|');
        if (parts is not { Length: 2 } ||
            !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var width) ||
            !double.IsFinite(width) || (parts[1] != "0" && parts[1] != "1"))
            return new SidebarLayout(DefaultWidth, false);
        return new SidebarLayout(NormalizeWidth(width), parts[1] == "1");
    }
}
