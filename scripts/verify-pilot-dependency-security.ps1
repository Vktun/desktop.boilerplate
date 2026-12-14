# Assert the actual resolved dependency graph, not just the declared references.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Manifest)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Manifest -PathType Leaf)) { throw "Missing dependency manifest: $Manifest" }
$data = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
if (!$data.libraries) { throw "Missing libraries in dependency manifest: $Manifest" }
$keys = @($data.libraries.PSObject.Properties.Name)
# Pin the reviewed versions precisely; a later upgrade must update this gate
# after reviewing its security advisories and downstream compatibility.
$expected = [ordered]@{
    'MySqlConnector' = '2.6.1'
    'System.Security.Cryptography.Pkcs' = '8.0.2'
}
foreach ($entry in $expected.GetEnumerator()) {
    $prefix = "$($entry.Key)/"
    $actual = @($keys | Where-Object { $_.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) })
    if ($actual.Count -ne 1 -or $actual[0] -ine ($prefix + $entry.Value)) {
        throw "Expected $prefix$($entry.Value); resolved: $($actual -join ', ') in $Manifest"
    }
    Write-Host "Verified $($actual[0]) in $([IO.Path]::GetFileName($Manifest))"
}
