[CmdletBinding()]
param([Parameter(Mandatory)][string]$PackageDirectory, [switch]$RequireNoHandyControl)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$feed = (Resolve-Path -LiteralPath $PackageDirectory).Path
foreach ($id in @('Vktun.Antd.Core','Vktun.Antd.Wpf')) {
    if (!(Test-Path (Join-Path $feed "$id.2.0.0-preview.1.nupkg"))) {
        throw "Missing $id.2.0.0-preview.1.nupkg"
    }
}
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("dbp-antd-device-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
    $escaped = [System.Security.SecurityElement]::Escape($feed)
    $config = Join-Path $temp 'NuGet.Config'
    @"
<configuration>
  <packageSources>
    <clear />
    <add key="local-preview" value="$escaped" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local-preview"><package pattern="Vktun.Antd.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content -LiteralPath $config -Encoding utf8
    $hostProject = Join-Path $root 'src/Vk.Dbp.WpfWindow/Vk.Dbp.WpfWindow.csproj'
    & dotnet restore $hostProject --configfile $config --packages (Join-Path $temp 'packages') -p:UseAntdPreview=true
    if ($LASTEXITCODE -ne 0) { throw 'Opt-in host restore failed.' }
    & dotnet build $hostProject -c Release --no-restore -p:UseAntdPreview=true
    if ($LASTEXITCODE -ne 0) { throw 'Opt-in host build failed.' }
    # Inspect the resolved host dependency graph rather than counting source strings.
    $assetsPath = Join-Path (Split-Path -Parent $hostProject) 'obj/project.assets.json'
    $assets = Get-Content -LiteralPath $assetsPath -Raw | ConvertFrom-Json
    $handyPackages = @($assets.libraries.PSObject.Properties.Name | Where-Object { $_ -match '^HandyControl(?:[./]|$)' })
    if ($handyPackages.Count -gt 0) {
        Write-Warning ("Preview still resolves compatibility packages: " + ($handyPackages -join ', '))
        if ($RequireNoHandyControl) { throw 'Strict preview dependency gate: HandyControl remains in the restore graph.' }
    } else {
        Write-Host 'Strict preview dependency graph is free of HandyControl packages.'
    }
    # Preserve restore/build assets until a developer chooses to clean them.
    # The isolated package cache is needed by a subsequent --no-restore build.
    Write-Host "Opt-in host built. Temporary package cache: $temp"
} catch {
    Write-Warning "Build failed; diagnostic files and package cache retained at $temp."
    throw
}
