# Verify that the alternate views preserve the existing command and data contracts.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$modules = @{
    'Vk.Dbp.DeviceModule' = @('DeviceManagementView','HistoryQueryView','DeviceMonitorView','ReportCenterView','DeviceEditDialog','PointEditDialog','CommandEditDialog')
    'Vk.Dbp.AccountModule' = @('UserManagementView','RoleManagementView','OrganizationManagementView','AuditLogView','SystemSettingsView','AlarmConfigView','PermissionManagementView','PermissionAssignDialog','UserEditDialog','RoleEditDialog')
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
    $difference = Compare-Object (Get-Contract $legacy) (Get-Contract $preview)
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
    Write-Host "$($view): binding contract preserved."
}
}
