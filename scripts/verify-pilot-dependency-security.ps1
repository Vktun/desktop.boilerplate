# Assert the actual host graph and shared-framework runtime floor.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Manifest)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Manifest -PathType Leaf)) { throw "Missing dependency manifest: $Manifest" }
$data = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
if (!$data.libraries) { throw "Missing libraries in dependency manifest: $Manifest" }
$keys = @($data.libraries.PSObject.Properties.Name)
$mysql = @($keys | Where-Object { $_ -match '^MySqlConnector/' })
if ($mysql.Count -ne 1 -or $mysql[0] -ine 'MySqlConnector/2.6.1') {
    throw "Expected MySqlConnector/2.6.1; resolved: $($mysql -join ', ') in $Manifest"
}
Write-Host "Verified $($mysql[0]) in $([IO.Path]::GetFileName($Manifest))"

# .NET 10 prunes packages supplied by Microsoft.WindowsDesktop.App.
# Do not disable pruning or treat an absent package as proof of security.
$pkcs = @($keys | Where-Object { $_ -match '^System.Security.Cryptography.Pkcs/' })
if ($pkcs.Count -gt 1 -or ($pkcs.Count -eq 1 -and $pkcs[0] -ine 'System.Security.Cryptography.Pkcs/8.0.2')) {
    throw "Unexpected Pkcs package: $($pkcs -join ', ') in $Manifest"
}
if ($pkcs.Count -eq 1) { Write-Host "Verified $($pkcs[0]) in $([IO.Path]::GetFileName($Manifest))" }
else { Write-Host "Pkcs package absent in $([IO.Path]::GetFileName($Manifest)); require patched shared framework at runtime." }

if ($Manifest.EndsWith('.deps.json', [StringComparison]::OrdinalIgnoreCase)) {
    $configPath = $Manifest.Substring(0, $Manifest.Length - '.deps.json'.Length) + '.runtimeconfig.json'
    if (!(Test-Path -LiteralPath $configPath -PathType Leaf)) { throw "Missing runtimeconfig: $configPath" }
    $config = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json
    $frameworks = @($config.runtimeOptions.frameworks) + @($config.runtimeOptions.framework)
    foreach ($name in @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App')) {
        $matches = @($frameworks | Where-Object { $_ -and $_.name -ceq $name })
        if ($matches.Count -ne 1) { throw "Missing or duplicate $name in $configPath" }
        $version = [version]$matches[0].version
        if ($version.Major -ne 10 -or $version -lt [version]'10.0.13') {
            throw "Unpatched minimum runtime for $name : $version"
        }
        Write-Host "Verified minimum $name $version in $([IO.Path]::GetFileName($configPath))"
    }
}
