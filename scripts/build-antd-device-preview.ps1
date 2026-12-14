[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PackageDirectory,
    [switch]$RequireNoHandyControl,
    [switch]$RequirePatchedDependencies,
    [string]$EvidenceDirectory
)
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
  <auditSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </auditSources>
  <packageSourceMapping>
    <packageSource key="local-preview"><package pattern="Vktun.Antd.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content -LiteralPath $config -Encoding utf8
    $hostProject = Join-Path $root 'src/Vk.Dbp.WpfWindow/Vk.Dbp.WpfWindow.csproj'
    $auditArgs = @()
    if ($RequirePatchedDependencies) { $auditArgs += '-p:DbpStrictDependencyAudit=true' }
    & dotnet restore $hostProject --configfile $config --packages (Join-Path $temp 'packages') -p:UseAntdPreview=true @auditArgs
    if ($LASTEXITCODE -ne 0) { throw 'Opt-in host restore failed.' }
    # Inspect the resolved host dependency graph rather than counting source strings.
    $assetsPath = Join-Path (Split-Path -Parent $hostProject) 'obj/project.assets.json'
    if ($RequirePatchedDependencies) {
        & (Join-Path $PSScriptRoot 'verify-pilot-dependency-security.ps1') -Manifest $assetsPath
    }
    $assets = Get-Content -LiteralPath $assetsPath -Raw | ConvertFrom-Json
    $handyPackages = @($assets.libraries.PSObject.Properties.Name | Where-Object { $_ -match '^HandyControl(?:[./]|$)' })
    if ($handyPackages.Count -gt 0) {
        Write-Warning ("Preview still resolves compatibility packages: " + ($handyPackages -join ', '))
        if ($RequireNoHandyControl) { throw 'Strict preview dependency gate: HandyControl remains in the restore graph.' }
    } else {
        Write-Host 'Strict preview dependency graph is free of HandyControl packages.'
    }
    & dotnet build $hostProject -c Release --no-restore -p:UseAntdPreview=true
    if ($LASTEXITCODE -ne 0) { throw 'Opt-in host build failed.' }
    # Verify the runtime manifest as well as the restored package graph. Existing
    # bin files from a legacy build may linger; the manifest is the actual runtime dependency list.
    $depsPath = Join-Path (Split-Path -Parent $hostProject) 'bin/Release/net10.0-windows/Vk.Dbp.WpfWindow.deps.json'
    if (!(Test-Path -LiteralPath $depsPath)) { throw 'Missing preview runtime dependency manifest.' }
    if ($RequirePatchedDependencies) {
        & (Join-Path $PSScriptRoot 'verify-pilot-dependency-security.ps1') -Manifest $depsPath
    }
    $deps = Get-Content -LiteralPath $depsPath -Raw | ConvertFrom-Json
    $runtimeHandy = @($deps.libraries.PSObject.Properties.Name | Where-Object { $_ -match '^HandyControl(?:[./]|$)' })
    if ($runtimeHandy.Count -gt 0) {
        Write-Warning ("Runtime compatibility dependency: " + ($runtimeHandy -join ', '))
        if ($RequireNoHandyControl) { throw 'Strict preview runtime gate: HandyControl remains in deps.json.' }
    } else {
        Write-Host 'Preview runtime manifest is free of HandyControl.'
    }
    if ($RequireNoHandyControl) {
        # A fresh framework-dependent deployment must not carry a stale legacy DLL.
        $publishDir = Join-Path $temp 'strict-publish'
        & dotnet publish $hostProject -c Release --no-build --no-restore --self-contained false -p:UseAntdPreview=true -o $publishDir
        if ($LASTEXITCODE -ne 0) { throw 'Strict preview publish failed.' }
        $legacyFiles = @(Get-ChildItem -LiteralPath $publishDir -Recurse -File |
            Where-Object { $_.Name -match '^HandyControl(?:[.]|$)' })
        if ($legacyFiles.Count -gt 0) {
            $legacyFiles.FullName | Write-Host
            throw 'Strict preview deployment contains HandyControl files.'
        }
        $publishedDepsPath = Join-Path $publishDir 'Vk.Dbp.WpfWindow.deps.json'
        if ($RequirePatchedDependencies) {
            & (Join-Path $PSScriptRoot 'verify-pilot-dependency-security.ps1') -Manifest $publishedDepsPath
        }
        $publishedDeps = Get-Content -LiteralPath $publishedDepsPath -Raw | ConvertFrom-Json
        $publishedHandy = @($publishedDeps.libraries.PSObject.Properties.Name | Where-Object { $_ -match '^HandyControl(?:[./]|$)' })
        if ($publishedHandy.Count -gt 0) { throw 'Strict preview published dependency manifest contains HandyControl.' }
        Write-Host "Strict preview fresh deployment contains no HandyControl files or dependencies: $publishDir"
        $exe = Join-Path $publishDir 'Vk.Dbp.WpfWindow.exe'
        $smokeLog = Join-Path $temp 'preview-smoke.txt'
        $process = Start-Process -FilePath $exe -WorkingDirectory $publishDir -ArgumentList @('--antd-preview-smoke', ('"' + $smokeLog + '"')) -PassThru
        if (!$process.WaitForExit(300000)) {
            $process.Kill()
            if (Test-Path $smokeLog) { Get-Content $smokeLog | Write-Host }
            throw 'Preview smoke test exceeded 300 seconds.'
        }
        if (Test-Path $smokeLog) { Get-Content $smokeLog | Write-Host }
        if ($RequirePatchedDependencies -and (!(Test-Path $smokeLog) -or
            !(Select-String -Path $smokeLog -Pattern '^PASS: Runtime security floor;' -Quiet))) {
            throw 'Preview smoke did not verify the loaded cryptography assembly.'
        }
        if (!(Test-Path $smokeLog) -or !(Select-String -Path $smokeLog -Pattern '^PASS: 4 monitor event-to-chart cases;' -Quiet)) {
            throw 'Preview smoke did not verify the real monitor event-to-chart binding.'
        }
        if (!(Test-Path $smokeLog) -or !(Select-String -Path $smokeLog -Pattern '^PASS: 4 history query-to-chart cases;' -Quiet)) {
            throw 'Preview smoke did not verify the real history query-to-chart binding.'
        }
        if (!(Test-Path $smokeLog) -or !(Select-String -Path $smokeLog -Pattern '^PASS: 8 chart rendering cases;' -Quiet)) {
            throw 'Preview smoke did not verify populated and cleared trend renders.'
        }
        if ($process.ExitCode -ne 0 -or !(Test-Path $smokeLog) -or !(Select-String -Path $smokeLog -Pattern '^PASS: 128 layout cases;' -Quiet)) {
            throw "Preview smoke failed (exit code $($process.ExitCode))."
        }
    }
    # Preserve restore/build assets until a developer chooses to clean them.
    # The isolated package cache is needed by a subsequent --no-restore build.
    Write-Host "Opt-in host built. Temporary package cache: $temp"
} catch {
    Write-Warning "Build failed; diagnostic files and package cache retained at $temp."
    throw
} finally {
    if (![string]::IsNullOrWhiteSpace($EvidenceDirectory)) {
        New-Item -ItemType Directory -Force -Path $EvidenceDirectory | Out-Null
        $report = Join-Path $temp 'preview-smoke.txt'
        if (Test-Path -LiteralPath $report) {
            Copy-Item -LiteralPath $report -Destination $EvidenceDirectory
        }
        $charts = Join-Path $temp 'charts'
        if (Test-Path -LiteralPath $charts) {
            Copy-Item -LiteralPath $charts -Destination $EvidenceDirectory -Recurse -Force
        }
    }
}
