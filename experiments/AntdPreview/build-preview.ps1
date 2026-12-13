[CmdletBinding()]
param([Parameter(Mandatory)][string]$PackageDirectory, [switch]$Run)
$ErrorActionPreference = 'Stop'
$feed = (Resolve-Path -LiteralPath $PackageDirectory).Path
foreach ($id in @('Vktun.Antd.Core','Vktun.Antd.Wpf')) {
    if (!(Test-Path (Join-Path $feed "$id.2.0.0-preview.1.nupkg"))) {
        throw "Missing $id.2.0.0-preview.1.nupkg"
    }
}
$project = Join-Path $PSScriptRoot 'AntdPreview.csproj'
$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("dbp-antd-preview-" + [guid]::NewGuid().ToString('N'))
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
    & dotnet restore $project --configfile $config --packages (Join-Path $temp 'packages')
    if ($LASTEXITCODE -ne 0) { throw 'Preview restore failed.' }
    & dotnet build $project -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Preview build failed.' }
    if ($Run) {
        & dotnet run --project $project -c Release --no-build --no-restore
        if ($LASTEXITCODE -ne 0) { throw 'Preview execution failed.' }
    }
}
finally { Remove-Item -LiteralPath $temp -Recurse -Force }
