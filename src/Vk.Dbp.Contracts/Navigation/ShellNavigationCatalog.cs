using System;
using System.Collections.Generic;
using System.Linq;

namespace Vk.Dbp.Contracts.Navigation;

public sealed record ShellNavigationItem(string Route, string Title, bool IsActive);
public sealed record ShellNavigationGroup(string Title, IReadOnlyList<ShellNavigationItem> Items);

/// <summary>Projects the existing permission catalog; no new permission grants.</summary>
public static class ShellNavigationCatalog
{
    public static IReadOnlyList<ShellNavigationGroup> Build(
        Func<string, bool> isVisible, string? query, string? activeRoute)
    {
        ArgumentNullException.ThrowIfNull(isVisible);
        var terms = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return ShellMenuDefinitions.All
            .Where(item => item.IsShellMenu && isVisible(item.Name))
            .Where(item => terms.All(term => Matches(item, term)))
            .OrderBy(item => item.Order)
            .GroupBy(item => item.Group)
            .Select(group => new ShellNavigationGroup(group.Key,
                group.Select(item => new ShellNavigationItem(item.Name, item.DisplayName,
                    string.Equals(item.Name, activeRoute, StringComparison.Ordinal))).ToArray()))
            .ToArray();
    }

    private static bool Matches(ShellMenuDefinition item, string term) =>
        item.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        item.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        item.Group.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        item.SearchAliases.Contains(term, StringComparison.OrdinalIgnoreCase);
}
