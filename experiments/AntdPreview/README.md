# DBP Admin / Antd 2.0 preview pilot

This opt-in WPF .NET 10 experiment is outside the normal desktop.boilerplate solution. It links the existing AdminShellViewModel and AdminMenuItem sources, without duplicating the navigation model or referencing the production executable. It does not modify existing startup, HandyControl resources, Prism regions, authentication, database or device configuration. Navigation selection is shown but does not route actual business pages; the device table is synthetic.

The window exercises AntdWindow, four shared theme profiles, Input/Select, ProTable with local simulated server paging, TreeSelect and PropertyGrid with an independent DTO. It is a compatibility pilot, not a production migration.

## Build

Download/extract the upstream integration PR #14 CI artifact when its package gate passes, or locally pack the pinned upstream source using the upstream verify-preview-packages.ps1 script. Then use Windows with .NET 10 SDK and PowerShell:

```powershell
pwsh ./experiments/AntdPreview/build-preview.ps1 -PackageDirectory 'C:\local\antd-packages' -Run
```

The script restores the exact preview from a local feed and public dependencies from nuget.org using an isolated cache. It runs the app only when -Run is passed. Normal solution builds do not require unpublished packages.

CI checks out upstream commit 94a79c4574b98d854980c4dbe11c387ac57ff384 and builds local Core/Wpf packages, then restores/builds this pilot against them. It does not publish or start a GUI. Manual verification on real Windows and actual business integration are still required.

## Migration order

1. Validate this isolated window and DPI/theme switching.
2. Introduce Antd resource scope in a real module view while retaining existing HandyControl and Prism navigation.
3. Migrate the device query page with existing IPagedQuery/PagedResult contracts; keep service calls, permissions and audit behavior.
4. Migrate the shell only after checking header/region behavior, window commands, dialog ownership and theme persistence.
