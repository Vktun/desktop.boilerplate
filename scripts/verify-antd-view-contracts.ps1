# Verify that the alternate views preserve the existing command and data contracts.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$modules = @{
    'Vk.Dbp.WorkshopModule' = @('Dashboard','Production','ProductionRecord','AlarmRecord','AuditRecord','SelfCheck')
    'Vk.Dbp.DeviceModule' = @('DeviceManagementView','HistoryQueryView','DeviceMonitorView','ReportCenterView','DeviceEditDialog','PointEditDialog','CommandEditDialog')
    'Vk.Dbp.AccountModule' = @('UserManagementView','RoleManagementView','OrganizationManagementView','AuditLogView','SystemSettingsView','AlarmConfigView','PermissionManagementView','PermissionAssignDialog','UserEditDialog','RoleEditDialog','LoginView','ChangePasswordView','AdminSettingView')
}
foreach ($module in $modules.Keys) {
  $views = Join-Path $root "prismModules/$module/Views"
  foreach ($view in $modules[$module]) {
    [xml]$legacy = Get-Content (Join-Path $views "$view.xaml") -Raw
    [xml]$preview = Get-Content (Join-Path $views "$view.Antd.xaml") -Raw
    $ns = 'http://schemas.microsoft.com/winfx/2006/xaml'
    if ($legacy.DocumentElement.GetAttribute('Class', $ns) -ne $preview.DocumentElement.GetAttribute('Class', $ns)) {
        throw "$view x:Class changed."
    }
    function Get-Contract([xml]$document) {
        @($document.SelectNodes('//@*') | Where-Object {
            $_.LocalName -in @('Command','RefreshCommand','SearchCommand','ExportCommand','CommandParameter','ItemsSource','SelectedItem','Source') -and
            $_.Value.StartsWith('{Binding ')
        } | ForEach-Object { $_.Value } | Sort-Object -Unique)
    }
    $invalidPropertyElements = @($preview.SelectNodes('//*') | Where-Object {
        $_.LocalName.Contains('.') -and @($_.Attributes | Where-Object { $_.NamespaceURI -ne 'http://www.w3.org/2000/xmlns/' }).Count -gt 0
    })
    if ($invalidPropertyElements.Count -gt 0) {
        throw "$view has attributes on XAML property elements: $($invalidPropertyElements.Name -join ', ')"
    }
    # Add the same sentinel to both arrays: Compare-Object rejects a null input
    # when a view legitimately has no command/data-source contract.
    $beforeContract = @('__contract_sentinel__') + @(Get-Contract $legacy)
    $afterContract = @('__contract_sentinel__') + @(Get-Contract $preview)
    $difference = Compare-Object $beforeContract $afterContract
    if ($view -eq 'PermissionAssignDialog') {
        # The exact same Permissions collection is now exposed via CollectionViewSource.
        $difference = @($difference | Where-Object {
            -not ($_.SideIndicator -eq '=>' -and $_.InputObject -eq '{Binding Source={StaticResource PermissionGroups}}')
        })
    }
    if ($view -eq 'OrganizationManagementView') {
        $difference = @($difference | Where-Object {
            -not ($_.SideIndicator -eq '=>' -and $_.InputObject -eq '{Binding Children}')
        })
    }
    if ($difference) { $difference | Out-String | Write-Host; throw "$view binding contract changed." }
    if ($view -in @('HistoryQueryView','DeviceMonitorView') -and -not ($preview.SelectNodes('//@*') | Where-Object {
        $_.LocalName -eq 'Name' -and $_.Value -eq 'TrendPlot'
    })) { throw 'ScottPlot bridge name changed.' }
    if ($view -eq 'OrganizationManagementView' -and -not ($preview.SelectNodes('//@*') | Where-Object {
        $_.LocalName -eq 'SelectedItemChanged' -and $_.Value -eq 'TreeView_SelectedItemChanged'
    })) { throw 'Organization selection bridge changed.' }
    if ($view -eq 'DeviceEditDialog' -and -not ($preview.SelectNodes('//@*') | Where-Object {
        $_.LocalName -eq 'SelectionChanged' -and $_.Value -eq 'Protocol_SelectionChanged'
    })) { throw 'Device protocol selection bridge changed.' }
    if ($view -in @('LoginView','ChangePasswordView')) {
        $passwordNames = @($legacy.SelectNodes("//*[local-name()='PasswordBox']") | ForEach-Object { $_.GetAttribute('Name', $ns) } | Sort-Object)
        $previewNames = @($preview.SelectNodes("//*[local-name()='PasswordBox']") | ForEach-Object { $_.GetAttribute('Name', $ns) } | Sort-Object)
        if (Compare-Object $passwordNames $previewNames) { throw "$view native password control contract changed." }
        $legacyRefs = @($legacy.SelectNodes('//@ElementName') | ForEach-Object { $_.Value } | Sort-Object)
        $previewRefs = @($preview.SelectNodes('//@ElementName') | ForEach-Object { $_.Value } | Sort-Object)
        if (Compare-Object $legacyRefs $previewRefs) { throw "$view password parameter references changed." }
        if ($view -eq 'LoginView') {
            foreach ($eventName in @('PasswordChanged','TextChanged','Click')) {
                $before = @($legacy.SelectNodes("//@$eventName") | ForEach-Object { $_.Value } | Sort-Object)
                $after = @($preview.SelectNodes("//@$eventName") | ForEach-Object { $_.Value } | Sort-Object)
                if (Compare-Object $before $after) { throw "LoginView $eventName bridge changed." }
            }
        }
    }
    if ($view -eq 'AdminSettingView') {
        $before = @($legacy.SelectNodes("//*[local-name()='TabItem']/*") | ForEach-Object { $_.LocalName } | Sort-Object)
        $after = @($preview.SelectNodes("//*[local-name()='TabPane']/*") | ForEach-Object { $_.LocalName } | Sort-Object)
        if (Compare-Object $before $after) { throw 'Admin settings child pages changed.' }
    }
    if ($view -eq 'AlarmRecord') {
        $before = @($legacy.SelectNodes('//@CommandParameter') | ForEach-Object { $_.Value } | Sort-Object)
        $after = @($preview.SelectNodes('//@CommandParameter') | ForEach-Object { $_.Value } | Sort-Object)
        if (Compare-Object $before $after) { throw 'Alarm action or paging parameters changed.' }
    }
    Write-Host "$($view): binding contract preserved."
}
}
