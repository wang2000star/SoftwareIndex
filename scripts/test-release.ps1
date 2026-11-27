[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Version,
    [string]$Distribution = "dist",
    [switch]$TestInstaller,
    [string]$PreviousInstaller
)

$ErrorActionPreference = "Stop"
$dist = (Resolve-Path -LiteralPath $Distribution).Path
$zipName = "SoftwareIndex-$Version-win-x64-portable.zip"
$setupName = "SoftwareIndex-$Version-win-x64-setup.exe"
$fileVersion = (($Version -split '-', 2)[0]) + '.0'
$exeName = "软件索引.exe"
$checksums = @{}
$installData = Join-Path ([Environment]::GetFolderPath("LocalApplicationData")) "SoftIndex"
$uninstallKey = "Registry::HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6ACEBB3F-0FD4-4B59-A3C2-1D1BA881C39F}_is1"

foreach ($line in Get-Content -LiteralPath (Join-Path $dist "SHA256SUMS.txt")) {
    if ($line -notmatch '^([0-9a-f]{64})  ([a-zA-Z0-9.-]+)$') {
        throw "无效的 SHA256 清单条目：$line"
    }
    $checksums.Add($Matches[2], $Matches[1])
}
$expectedPackages = @($zipName)
if ($TestInstaller) {
    $expectedPackages += $setupName
}
if ($checksums.Count -ne $expectedPackages.Count) {
    throw "校验清单中的附件数量与测试模式不符。"
}
foreach ($name in $expectedPackages) {
    $package = Get-Item -LiteralPath (Join-Path $dist $name)
    if ((Get-FileHash -LiteralPath $package.FullName).Hash -ne $checksums[$name]) {
        throw "校验未通过：$name"
    }
}
if (Get-Process "软件索引", "SoftIndex" -ErrorAction SilentlyContinue) {
    throw "请先退出正在运行的软件索引。"
}
if ($TestInstaller -and ((Test-Path -LiteralPath $installData) -or (Test-Path -LiteralPath $uninstallKey))) {
    throw "安装测试需要未安装软件索引且没有已有用户数据的环境。"
}
if ($PreviousInstaller -and -not $TestInstaller) {
    throw "升级测试需要指定 -TestInstaller。"
}

function Assert-ExecutableVersion([string]$Path, [string]$ExpectedVersion, [string]$ExpectedFileVersion) {
    $info = (Get-Item -LiteralPath $Path).VersionInfo
    if ($info.FileVersion.Trim() -ne $ExpectedFileVersion -or
        ($info.ProductVersion.Trim() -split '\+', 2)[0] -ne $ExpectedVersion) {
        throw "版本不匹配：$Path，文件版本 $($info.FileVersion)，产品版本 $($info.ProductVersion)"
    }
}

function Invoke-Scan([string]$Executable, [string]$DataFolder) {
    $cachePath = Join-Path $DataFolder "apps.json"
    $initialWrite = if (Test-Path -LiteralPath $cachePath) { (Get-Item -LiteralPath $cachePath).LastWriteTimeUtc }
    $process = Start-Process -FilePath $Executable -WorkingDirectory (Split-Path -Parent $Executable) -WindowStyle Hidden -PassThru
    try {
        $deadline = [DateTime]::UtcNow.AddMinutes(3)
        while ([DateTime]::UtcNow -lt $deadline) {
            if ($process.HasExited) {
                throw "软件索引扫描前退出，退出码为 $($process.ExitCode)。"
            }
            if (Test-Path -LiteralPath $cachePath) {
                $cacheFile = Get-Item -LiteralPath $cachePath
                if (-not $initialWrite -or $cacheFile.LastWriteTimeUtc -gt $initialWrite) {
                    $cache = Get-Content -LiteralPath $cachePath -Raw -Encoding utf8 | ConvertFrom-Json
                    if ($cache.scannedAt -and $cache.apps.Count -gt 0) {
                        return $cache
                    }
                }
            }
            Start-Sleep -Milliseconds 500
        }
        throw "软件索引未在限定时间内完成扫描。"
    } finally {
        if (-not $process.HasExited) {
            $closing = $process.CloseMainWindow()
            if (-not $closing -or -not $process.WaitForExit(5000)) {
                $process.Kill($true)
                $process.WaitForExit()
            }
        }
        $process.Dispose()
    }
}

function Invoke-Inno([string]$Path, [string[]]$Arguments) {
    $process = Start-Process -FilePath $Path -ArgumentList $Arguments -WindowStyle Hidden -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        throw "安装或卸载失败：$Path，退出码为 $($process.ExitCode)。"
    }
    $process.Dispose()
}

$testRoot = [IO.Directory]::CreateTempSubdirectory("SoftIndex-release-")
$installDir = Join-Path $testRoot.FullName "installed"
$quiet = @("/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART")
try {
    $portable = Join-Path $testRoot.FullName "portable"
    Expand-Archive -LiteralPath (Join-Path $dist $zipName) -DestinationPath $portable
    $portableExe = Join-Path $portable $exeName
    Assert-ExecutableVersion $portableExe $Version $fileVersion
    foreach ($name in @("portable.flag", "wwwroot/index.html", "Assets/app.png", "LICENSE", "THIRD-PARTY-NOTICES.md")) {
        if (-not (Test-Path -LiteralPath (Join-Path $portable $name) -PathType Leaf)) {
            throw "便携版缺少 $name。"
        }
    }
    $portableCache = Invoke-Scan $portableExe (Join-Path $portable "data")
    if (-not $portableCache.sources -or
        $null -eq $portableCache.sources.registry -or $null -eq $portableCache.sources.shortcuts -or
        $null -eq $portableCache.sources.startApps) {
        throw "便携版缺少完整的扫描来源数据。"
    }
    Write-Host "便携版扫描通过，共 $($portableCache.apps.Count) 项。"

    if ($TestInstaller) {
        $setup = Join-Path $dist $setupName
        $installedExe = Join-Path $installDir $exeName
        Assert-ExecutableVersion $setup $Version $fileVersion
        $setupArgs = $quiet + @("/SP-", "/NOICONS", ('/DIR="{0}"' -f $installDir))
        if ($PreviousInstaller) {
            Invoke-Inno (Resolve-Path -LiteralPath $PreviousInstaller).Path $setupArgs
            $oldCache = Invoke-Scan $installedExe $installData
            $id = $oldCache.apps[0].id
            $settingsPath = Join-Path $installData "settings.json"
            $settings = @{
                favorites = @{ $id = $true }
                categoryOverrides = @{ $id = "office" }
                recent = @()
                sort = "name"
            }
            $settings | ConvertTo-Json | Set-Content -LiteralPath $settingsPath -Encoding utf8
            $settingsHash = (Get-FileHash -LiteralPath $settingsPath).Hash
        }

        Invoke-Inno $setup $setupArgs
        Assert-ExecutableVersion $installedExe $Version $fileVersion
        $installedCache = Invoke-Scan $installedExe $installData
        if ($PreviousInstaller -and (
            (Get-FileHash -LiteralPath $settingsPath).Hash -ne $settingsHash -or $id -notin $installedCache.apps.id)) {
            throw "覆盖升级后设置文件发生变化，或旧收藏对应的应用已丢失。"
        }

        $uninstaller = Get-ChildItem -LiteralPath $installDir -Filter "unins*.exe" -File | Select-Object -First 1
        if (-not $uninstaller) {
            throw "未找到卸载程序。"
        }
        Invoke-Inno $uninstaller.FullName $quiet
        if ((Test-Path -LiteralPath $installedExe) -or (Test-Path -LiteralPath $uninstallKey)) {
            throw "卸载后应用或注册表记录仍然存在。"
        }
        if ($PreviousInstaller -and (Get-FileHash -LiteralPath $settingsPath).Hash -ne $settingsHash) {
            throw "卸载时用户设置未保留。"
        }
        Write-Host "安装、扫描和卸载验证通过。"
    }
} finally {
    if ($TestInstaller -and (Test-Path -LiteralPath $installDir)) {
        $uninstaller = Get-ChildItem -LiteralPath $installDir -Filter "unins*.exe" -File | Select-Object -First 1
        if ($uninstaller) {
            Invoke-Inno $uninstaller.FullName $quiet
        }
    }
    for ($attempt = 1; $attempt -le 10; $attempt++) {
        try {
            $testRoot.Delete($true)
            break
        } catch [IO.IOException] {
            # WebView2 may briefly keep its profile open after the app has exited.
            if ($attempt -eq 10) {
                Write-Warning "未能删除测试目录 $($testRoot.FullName)：$($_.Exception.Message)"
            } else {
                Start-Sleep -Milliseconds 500
            }
        }
    }
}
