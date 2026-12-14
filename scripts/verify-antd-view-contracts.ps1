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

# Host shell contracts: alternate XAML must keep the two Prism regions and all
# existing header command/parameter pairs and permission visibility bindings.
$hostPath = Join-Path $root 'src/Vk.Dbp.WpfWindow'
function Compare-Values($before, $after, [string]$message) {
    $difference = Compare-Object (@('__sentinel__') + @($before)) (@('__sentinel__') + @($after))
    if ($difference) { $difference | Out-String | Write-Host; throw $message }
}
[xml]$oldShell = Get-Content (Join-Path $hostPath 'MainWindow.xaml') -Raw
[xml]$newShell = Get-Content (Join-Path $hostPath 'MainWindow.Antd.xaml') -Raw
Compare-Values @($oldShell.SelectNodes('//@*') | Where-Object { $_.LocalName -eq 'RegionManager.RegionName' } | ForEach-Object Value) @($newShell.SelectNodes('//@*') | Where-Object { $_.LocalName -eq 'RegionManager.RegionName' } | ForEach-Object Value) 'Shell Prism region contract changed.'
[xml]$oldHeader = Get-Content (Join-Path $hostPath 'Layout/HeaderView.xaml') -Raw
[xml]$newHeader = Get-Content (Join-Path $hostPath 'Layout/HeaderView.Antd.xaml') -Raw
function Get-HeaderCommands([xml]$document) {
    @($document.SelectNodes('//*[@Command]') | ForEach-Object {
        $_.GetAttribute('Command') + '|' + $_.GetAttribute('CommandParameter') + '|' + $_.GetAttribute('Visibility') + '|' + $_.GetAttribute('IsEnabled')
    } | Sort-Object -Unique)
}
# Explicit theme selection intentionally replaces the old ambiguous Light/Dark
# toggle menu commands; keep checking the quick-toggle and all business commands.
$oldCommands = @(Get-HeaderCommands $oldHeader | Where-Object {
    $_ -notin @('{Binding ToggleThemeCommand}|Light||','{Binding ToggleThemeCommand}|Dark||') -and
    -not $_.StartsWith('{Binding NavigateCommand}|')
})
$newCommands = @(Get-HeaderCommands $newHeader | Where-Object {
    -not $_.StartsWith('{Binding DataContext.NavigateCommand,') -and
    -not $_.StartsWith('{Binding OpenFirstResultCommand}|') -and
    -not $_.StartsWith('{Binding LockCommand}|') -and
    -not $_.StartsWith('{Binding SetAppearanceProfileCommand}|') -and
    -not $_.StartsWith('{Binding SetAppearanceDensityCommand}|')
})
$profileParameters = @($newHeader.SelectNodes('//*[@Command="{Binding SetAppearanceProfileCommand}"]') | ForEach-Object { $_.GetAttribute('CommandParameter') } | Sort-Object -Unique)
$densityParameters = @($newHeader.SelectNodes('//*[@Command="{Binding SetAppearanceDensityCommand}"]') | ForEach-Object { $_.GetAttribute('CommandParameter') } | Sort-Object -Unique)
Compare-Values @('Enterprise','IndustrialDark','ModernFluent','Minimal') $profileParameters 'Appearance profile options changed.'
Compare-Values @('Profile','Comfortable','Compact','Touch') $densityParameters 'Appearance density options changed.'
Compare-Values $oldCommands $newCommands 'Header command, parameter or permission contract changed.'
# Dynamic menu must preserve the original route set; compare the centralized
# shell catalog against the legacy command parameters, not generated XAML rows.
$catalogText = Get-Content (Join-Path $root 'src/Vk.Dbp.Contracts/Navigation/ShellMenuDefinition.cs') -Raw
$catalogRoutes = @([regex]::Matches($catalogText, 'Name = "([^"]+)"[^\r\n]*IsShellMenu = true') | ForEach-Object { $_.Groups[1].Value })
$legacyRoutes = @($oldHeader.SelectNodes('//*[@Command="{Binding NavigateCommand}"]') | ForEach-Object { $_.GetAttribute('CommandParameter') })
Compare-Values $legacyRoutes $catalogRoutes 'Dynamic shell catalog route contract changed.'
if (-not $newHeader.SelectSingleNode('//*[@ItemsSource="{Binding NavigationGroups}"]') -or
    -not $newHeader.SelectSingleNode('//*[@CommandParameter="{Binding Route}"]')) {
    throw 'Dynamic shell menu template or route binding missing.'
}
Write-Host 'Shell and header contracts preserved.'


# Keep the three host feedback/session view contracts and original lock window behavior.
foreach ($view in @('AppAlarmView','AppNotificationView','LockScreenWindow')) {
    [xml]$legacy = Get-Content (Join-Path $hostPath "Views/$view.xaml") -Raw
    [xml]$preview = Get-Content (Join-Path $hostPath "Views/$view.Antd.xaml") -Raw
    Compare-Values @(Get-Contract $legacy) @(Get-Contract $preview) "$view feedback binding contract changed."
    if ($view -eq 'LockScreenWindow') {
        foreach ($attribute in @('WindowStyle','ResizeMode','Topmost','AllowsTransparency','WindowState')) {
            if ($legacy.DocumentElement.GetAttribute($attribute) -ne $preview.DocumentElement.GetAttribute($attribute)) {
                throw "Lock screen $attribute changed."
            }
        }
        $oldPassword = $legacy.SelectSingleNode("//*[local-name()='PasswordBox']")
        $newPassword = $preview.SelectSingleNode("//*[local-name()='PasswordBox']")
        if ($oldPassword.GetAttribute('Name', $ns) -ne $newPassword.GetAttribute('Name', $ns) -or
            $oldPassword.GetAttribute('KeyDown') -ne $newPassword.GetAttribute('KeyDown')) {
            throw 'Lock screen password bridge changed.'
        }
    }
    Write-Host "$($view): host binding contract preserved."
}

# Preview XAML must not reference a HandyControl type or a HandyControl resource dictionary.
# Unused namespace declarations are harmless; check actual XML nodes, attributes and resource URIs.
$previewFiles = @(Get-ChildItem (Join-Path $root 'prismModules'), (Join-Path $root 'src/Vk.Dbp.WpfWindow') -Recurse -Filter '*.Antd.xaml' -File)
$violations = @()
foreach ($file in $previewFiles) {
    [xml]$xml = Get-Content $file.FullName -Raw
    $violations += @($xml.SelectNodes('//* | //@*') | Where-Object {
        $_.NamespaceURI -match 'handyorg\.github\.io/handycontrol|clr-namespace:HandyControl' -or
        ($_.LocalName -eq 'Source' -and $_.Value -match 'HandyControl;component')
    } | ForEach-Object { "$($file.Name): $($_.Name)" })
}
if ($violations.Count -gt 0) {
    $violations | Write-Host
    throw 'HandyControl controls/resources reintroduced into preview XAML.'
}
Write-Host "$($previewFiles.Count) preview XAML files contain no direct HandyControl control/resource references."

# Native password controls must keep their original types, names and command/event references.
foreach ($view in @('LoginView','ChangePasswordView','UserEditDialog')) {
    $path = Join-Path $root "prismModules/Vk.Dbp.AccountModule/Views/$view.Antd.xaml"
    [xml]$preview = Get-Content $path -Raw
    $passwords = @($preview.SelectNodes("//*[local-name()='PasswordBox']"))
    if ($passwords.Count -eq 0) { throw "$view native password input missing." }
    foreach ($password in $passwords) {
        if ($password.NamespaceURI -ne 'http://schemas.microsoft.com/winfx/2006/xaml/presentation') {
            throw "$view password type changed."
        }
    }
    if ($preview.SelectNodes("//*[local-name()='PasswordInput']").Count -gt 0) {
        throw "$view must not expose a wrapper password dependency property."
    }
}
