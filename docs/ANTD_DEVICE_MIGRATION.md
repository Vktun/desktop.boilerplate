# Device module Antd migration (phase 1)

Opt-in integration of Vktun.Antd.Wpf 2.0.0-preview.1 into the actual Prism DeviceModule. Default builds retain the original XAML and do not restore Antd.

| View | Replacement | Retained |
|---|---|---|
| DeviceManagementView | ProTable, three Table controls, Antd buttons, scoped theme, resizable master/detail | Existing Prism view class, ViewModel, device/point/command services, selection and command bindings, native tabs, existing enable switch and execute button |
| HistoryQueryView | Searchable Select (device and point code), range Select, Antd buttons and Table | Existing date/time pickers, ScottPlot TrendPlot and bridge, history query/export commands, status and statistics |

DeviceManagement currently fetches the full catalog; ProTable pagination is explicitly disabled. History is limited by the existing ViewModel's 2000-point sampling, not a new paging scheme. No changes to device writes, permissions, navigation registration, logging or persisted data.

## Build the real host

On Windows, with .NET 10 and local Core/Wpf preview packages:

```powershell
pwsh ./scripts/build-antd-device-preview.ps1 -PackageDirectory 'D:\NuGet\AntdPreview'
```

This builds the real host with `UseAntdPreview=true`. It does not start the app or connect to a database. For local GUI validation, use your existing configuration/startup procedure and the opt-in Release executable. Do not execute commands against real equipment during UI acceptance; use a test environment. Default rebuild (without the flag) restores legacy views; clean/rebuild when switching flags.

CI verifies command/data binding strings and builds both the default host and the opt-in host from locally packed pinned upstream source. Runtime selection/command behavior, mixed HandyControl/Antd popups and actual dark/light visuals remain manual gates. Scope uses the existing host theme marker, maps Light to Enterprise and Dark to IndustrialDark, and never installs Antd resources globally.

## Next phases

1. Validate these two views with simulated/test devices and real permissions.
2. Migrate read-only monitoring and report query views, retaining charts and export.
3. Migrate edit dialogs only after validation and safe write paths are tested.
4. Migrate shell and global themes last; retire HandyControl only after all remaining dependencies are audited.
