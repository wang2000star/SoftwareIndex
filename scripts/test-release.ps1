[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Version,
    [string]$Distribution = "dist",
    [string]$PreviousPortable,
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
if ($TestInstaller -or $checksums.ContainsKey($setupName)) {
    $expectedPackages += $setupName
}
$msixNames = @("SoftwareIndex-$Version-win-x64-local-test.msix", "SoftwareIndex-$Version-win-x64-unsigned.msix")
$expectedPackages += @($msixNames | Where-Object { $checksums.ContainsKey($_) })
if ($checksums.Count -ne $expectedPackages.Count) {
    throw "校验清单中的附件数量与测试模式不符。"
}
foreach ($name in $expectedPackages) {
    $package = Get-Item -LiteralPath (Join-Path $dist $name)
    if ((Get-FileHash -LiteralPath $package.FullName).Hash -ne $checksums[$name]) {
        throw "校验未通过：$name"
    }
    if ($name -in $msixNames) {
        $archive = [IO.Compression.ZipFile]::OpenRead($package.FullName)
        try {
            $manifest = [xml]::new()
            $stream = $archive.GetEntry("AppxManifest.xml").Open()
            try { $manifest.Load($stream) } finally { $stream.Dispose() }
            $identity = $manifest.Package.Identity
            $languages = $manifest.Package.Resources.Resource.Language
            if ($identity.Version -ne $fileVersion -or $identity.ProcessorArchitecture -ne "x64" -or
                "zh-CN" -notin $languages -or "en-US" -notin $languages -or
                ($name -like "*-local-test.msix") -ne ($identity.Name -eq "SoftwareIndex.LocalTest")) {
                throw "MSIX 版本、架构、语言或测试身份不符。"
            }
            $paths = $archive.Entries | ForEach-Object { [Uri]::UnescapeDataString($_.FullName) }
            foreach ($asset in @($exeName, "resources.pri", "wwwroot/search.js", "wwwroot/app.js", "wwwroot/index.html",
                    "wwwroot/localization.js", "wwwroot/styles.css")) {
                if ($asset -notin $paths) { throw "MSIX 缺少 $asset。" }
            }
            Write-Host "MSIX 包结构和清单校验通过 ($($identity.Version))。"
        } finally {
            $archive.Dispose()
        }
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

function Test-PortableUpgrade([string]$OldZip, [string]$NewExe, [string]$Root) {
    $old = Join-Path $Root "previous"
    Expand-Archive -LiteralPath $OldZip -DestinationPath $old
    $oldExe = Join-Path $old $exeName
    if (-not (Test-Path -LiteralPath (Join-Path $old "portable.flag") -PathType Leaf)) {
        throw "旧版压缩包缺少便携标记，已停止测试。"
    }
    $oldData = Join-Path $old "data"
    $newData = Join-Path (Split-Path -Parent $NewExe) "data"
    $before = Invoke-Scan $oldExe $oldData
    $sample = foreach ($kind in @("appsfolder", "exe")) {
        $entry = $before.apps | Where-Object { $_.launchKind -eq $kind } | Select-Object -First 1
        if (-not $entry) { throw "旧版索引没有 $kind 测试样本。" }
        $entry
    }
    New-Item -ItemType Directory -Path $newData -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $oldData "apps.json") -Destination $newData
    $preferences = @{
        favorites = @{}
        categoryOverrides = @{}
        recent = @()
        language = "en-US"
    }
    foreach ($entry in $sample) {
        $preferences.favorites[$entry.id] = $true
        $preferences.categoryOverrides[$entry.id] = if ($entry.launchKind -eq "exe") { "office" } else { "study" }
        $preferences.recent += @{ id = $entry.id; usedAt = [DateTime]::UtcNow.AddMinutes(-$preferences.recent.Count) }
    }
    $settingsPath = Join-Path $newData "settings.json"
    $preferences | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $settingsPath -Encoding utf8
    $cache = Invoke-Scan $NewExe $newData
    $settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json -AsHashtable
    foreach ($entry in $sample) {
        $match = @($cache.apps | Where-Object {
            $_.launchKind -eq $entry.launchKind -and $_.launchTarget -eq $entry.launchTarget -and
            $_.arguments -eq $entry.arguments
        })
        if ($match.Count -ne 1) { throw "升级后无法唯一定位原有入口 $($entry.launchKind)。" }
        $id = $match[0].id
        if (-not $settings.favorites[$id] -or $settings.categoryOverrides[$id] -ne $preferences.categoryOverrides[$entry.id] -or
            $id -notin $settings.recent.id -or $settings.language -ne "en-US") {
            throw "便携版更换目录后未保留收藏、手动分类、最近使用记录或语言。"
        }
    }
    $hash = (Get-FileHash -LiteralPath $settingsPath).Hash
    $restarted = Invoke-Scan $NewExe $newData
    if ((Get-FileHash -LiteralPath $settingsPath).Hash -ne $hash -or
        @($restarted.apps | Where-Object { $settings.favorites[$_.id] }).Count -ne $sample.Count) {
        throw "便携版重启后设置或收藏不一致。"
    }
    $oldReview = @($before.apps | Where-Object categoryReviewReason).Count
    $newReview = @($restarted.apps | Where-Object categoryReviewReason).Count
    Write-Host "便携版跨目录升级及重启通过，旧版 $($before.apps.Count) 项（待确认 $oldReview），新版 $($restarted.apps.Count) 项（待确认 $newReview）。"
    return $restarted
}

$testRoot = [IO.Directory]::CreateTempSubdirectory("SoftIndex-release-")
$installDir = Join-Path $testRoot.FullName "installed"
$quiet = @("/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART")
try {
    $portable = Join-Path $testRoot.FullName "portable"
    Expand-Archive -LiteralPath (Join-Path $dist $zipName) -DestinationPath $portable
    $portableExe = Join-Path $portable $exeName
    Assert-ExecutableVersion $portableExe $Version $fileVersion
    foreach ($name in @("portable.flag", "wwwroot/index.html", "wwwroot/app.js", "wwwroot/search.js",
            "wwwroot/localization.js", "wwwroot/styles.css", "Assets/app.png", "LICENSE", "THIRD-PARTY-NOTICES.md")) {
        if (-not (Test-Path -LiteralPath (Join-Path $portable $name) -PathType Leaf)) {
            throw "便携版缺少 $name。"
        }
    }
    $portableCache = if ($PreviousPortable) {
        Test-PortableUpgrade $PreviousPortable $portableExe $testRoot.FullName
    } else {
        Invoke-Scan $portableExe (Join-Path $portable "data")
    }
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
            $id = ($oldCache.apps | Where-Object launchKind -eq "exe" | Select-Object -First 1).id
            if (-not $id) { throw "旧版索引没有可用于安装升级测试的 EXE 入口。" }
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
