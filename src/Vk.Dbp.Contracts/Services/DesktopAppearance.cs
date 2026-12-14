using System;

namespace Vk.Dbp.Contracts.Services;

/// <summary>Library-neutral desktop appearance preference. Profile density is the preset default.</summary>
public sealed record DesktopAppearance(string Profile, string Density)
{
    public const string Enterprise = "Enterprise";
    public const string IndustrialDark = "IndustrialDark";
    public const string ModernFluent = "ModernFluent";
    public const string Minimal = "Minimal";
    public const string ProfileDefault = "Profile";
    public const string Comfortable = "Comfortable";
    public const string Compact = "Compact";
    public const string Touch = "Touch";

    public string ColorMode => Profile == IndustrialDark ? "Dark" : "Light";
    public string Marker => Profile + "|" + Density;

    public static string? NormalizeProfile(string? value)
    {
        if (string.Equals(value, "Light", StringComparison.OrdinalIgnoreCase)) return Enterprise;
        if (string.Equals(value, "Dark", StringComparison.OrdinalIgnoreCase)) return IndustrialDark;
        foreach (var option in new[] { Enterprise, IndustrialDark, ModernFluent, Minimal })
            if (string.Equals(value, option, StringComparison.OrdinalIgnoreCase)) return option;
        return null;
    }

    public static string? NormalizeDensity(string? value)
    {
        foreach (var option in new[] { ProfileDefault, Comfortable, Compact, Touch })
            if (string.Equals(value, option, StringComparison.OrdinalIgnoreCase)) return option;
        return null;
    }

    public static DesktopAppearance Parse(string? marker, string? legacyColor = null)
    {
        var parts = marker?.Split('|');
        var profile = parts is { Length: 1 or 2 } ? NormalizeProfile(parts[0]) : null;
        var fallback = NormalizeProfile(legacyColor) ?? Enterprise;
        var density = parts is { Length: 2 } ? NormalizeDensity(parts[1]) : null;
        return new DesktopAppearance(profile ?? fallback, density ?? ProfileDefault);
    }
}
