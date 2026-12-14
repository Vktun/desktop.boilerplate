using System.Collections.Generic;

namespace Vk.Dbp.Contracts.Navigation;

public sealed class ShellMenuDefinition
{
    public required string Name { get; init; }

    public required string DisplayName { get; init; }

    public required string PermissionCode { get; init; }

    public required int ProviderId { get; init; }

    public string Group { get; init; } = string.Empty;
    public int Order { get; init; }
    public string SearchAliases { get; init; } = string.Empty;
    public bool IsShellMenu { get; init; }

    public bool RequireAuthentication { get; init; } = true;

    public bool DefaultUserVisible { get; init; }
}

public static class ShellMenuDefinitions
{
    public const int MenuPermissionProviderId = 1;

    public static IReadOnlyList<ShellMenuDefinition> All { get; } =
    [
        new ShellMenuDefinition { Name = "Dashboard", DisplayName = "驾驶舱", PermissionCode = "Dashboard", ProviderId = MenuPermissionProviderId, Group = "工作空间", Order = 10, SearchAliases = "首页 概览 dashboard", IsShellMenu = true, RequireAuthentication = false, DefaultUserVisible = true },
        new ShellMenuDefinition { Name = "SelfCheck", DisplayName = "自检", PermissionCode = "SelfCheck", ProviderId = MenuPermissionProviderId, Group = "工作空间", Order = 20, SearchAliases = "自检 检查 selfcheck", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = true },
        new ShellMenuDefinition { Name = "Production", DisplayName = "生产信息", PermissionCode = "Production", ProviderId = MenuPermissionProviderId, Group = "工作空间", Order = 30, SearchAliases = "生产 工况 production", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = true },
        new ShellMenuDefinition { Name = "ProductionRecord", DisplayName = "生产记录", PermissionCode = "ProductionRecord", ProviderId = MenuPermissionProviderId, Group = "工作空间", Order = 40, SearchAliases = "生产 历史 record", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = true },
        new ShellMenuDefinition { Name = "DeviceMonitorView", DisplayName = "实时监控", PermissionCode = "DeviceMonitorView", ProviderId = MenuPermissionProviderId, Group = "设备与数据", Order = 50, SearchAliases = "设备 实时 采集 monitor", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = true },
        new ShellMenuDefinition { Name = "HistoryQueryView", DisplayName = "趋势查询", PermissionCode = "HistoryQueryView", ProviderId = MenuPermissionProviderId, Group = "设备与数据", Order = 60, SearchAliases = "历史 曲线 趋势 history", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = true },
        new ShellMenuDefinition { Name = "ReportCenterView", DisplayName = "报表中心", PermissionCode = "ReportCenterView", ProviderId = MenuPermissionProviderId, Group = "设备与数据", Order = 70, SearchAliases = "报表 导出 report excel", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = true },
        new ShellMenuDefinition { Name = "DeviceManagementView", DisplayName = "设备管理", PermissionCode = "DeviceManagementView", ProviderId = MenuPermissionProviderId, Group = "设备与数据", Order = 80, SearchAliases = "设备 点位 配置 device", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = false },
        new ShellMenuDefinition { Name = "AlarmRecord", DisplayName = "报警记录", PermissionCode = "AlarmRecord", ProviderId = MenuPermissionProviderId, Group = "告警与管理", Order = 90, SearchAliases = "告警 报警 alarm", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = true },
        new ShellMenuDefinition { Name = "AuditRecord", DisplayName = "审计追踪", PermissionCode = "AuditRecord", ProviderId = MenuPermissionProviderId, Group = "告警与管理", Order = 100, SearchAliases = "审计 日志 audit", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = false },
        new ShellMenuDefinition { Name = "AdminSettingView", DisplayName = "后台管理", PermissionCode = "AdminSettingView", ProviderId = MenuPermissionProviderId, Group = "告警与管理", Order = 110, SearchAliases = "后台 系统 管理 admin", IsShellMenu = true, RequireAuthentication = true, DefaultUserVisible = false },
        new ShellMenuDefinition { Name = "UserManagement", DisplayName = "用户管理", PermissionCode = "UserManagement", ProviderId = MenuPermissionProviderId, IsShellMenu = false, RequireAuthentication = true, DefaultUserVisible = false },
        new ShellMenuDefinition { Name = "RoleManagement", DisplayName = "角色管理", PermissionCode = "RoleManagement", ProviderId = MenuPermissionProviderId, IsShellMenu = false, RequireAuthentication = true, DefaultUserVisible = false },
        new ShellMenuDefinition { Name = "PermissionManagement", DisplayName = "权限管理", PermissionCode = "PermissionManagement", ProviderId = MenuPermissionProviderId, IsShellMenu = false, RequireAuthentication = true, DefaultUserVisible = false },
        new ShellMenuDefinition { Name = "OrganizationManagement", DisplayName = "组织管理", PermissionCode = "OrganizationManagement", ProviderId = MenuPermissionProviderId, IsShellMenu = false, RequireAuthentication = true, DefaultUserVisible = false },
        new ShellMenuDefinition { Name = "AuditLog", DisplayName = "审计日志", PermissionCode = "AuditLog", ProviderId = MenuPermissionProviderId, IsShellMenu = false, RequireAuthentication = true, DefaultUserVisible = false }
    ];
}
