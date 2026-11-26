[CmdletBinding()]
param(
    [string]$Version = "1.0.0",
    [switch]$SkipInstaller
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root "dist"
$buildId = "$Version-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
$buildRoot = Join-Path $root "artifacts\$buildId"
$payload = Join-Path $buildRoot "payload"
$portable = Join-Path $buildRoot "portable\软件索引"
$zipPath = Join-Path $dist "软件索引-$Version-便携版.zip"
$installerPath = Join-Path $dist "软件索引-$Version-安装版.exe"

if (Get-Process "软件索引", "SoftIndex" -ErrorAction SilentlyContinue) {
    throw "请先退出正在运行的软件索引，再执行打包。"
}

New-Item -ItemType Directory -Force -Path $dist, $payload, $portable | Out-Null

Write-Host "[1/4] 发布自包含单文件程序..."
dotnet publish (Join-Path $root "SoftwareIndex.csproj") -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false `
    -p:Version=$Version -o $payload -v minimal
if ($LASTEXITCODE -ne 0) { throw "dotnet publish 失败" }

$publishedExe = Join-Path $payload "SoftIndex.exe"
$payloadExe = Join-Path $payload "软件索引.exe"
if (Test-Path $publishedExe) {
    Move-Item -LiteralPath $publishedExe -Destination $payloadExe -Force
}
Copy-Item -LiteralPath (Join-Path $root "README.md") -Destination (Join-Path $payload "使用说明.md") -Force
Copy-Item -LiteralPath (Join-Path $root "LICENSE") -Destination (Join-Path $payload "LICENSE") -Force
Copy-Item -LiteralPath (Join-Path $root "THIRD-PARTY-NOTICES.md") -Destination (Join-Path $payload "THIRD-PARTY-NOTICES.md") -Force
$payloadLicenses = Join-Path $payload "licenses"
New-Item -ItemType Directory -Force -Path $payloadLicenses | Out-Null
Copy-Item -Path (Join-Path $root "licenses\*") -Destination $payloadLicenses -Recurse -Force
$payloadDocs = Join-Path $payload "docs"
New-Item -ItemType Directory -Force -Path $payloadDocs | Out-Null
Copy-Item -Path (Join-Path $root "docs\*") -Destination $payloadDocs -Recurse -Force

Write-Host "[2/4] 组装便携版..."
foreach ($name in @("软件索引.exe", "Assets", "wwwroot", "使用说明.md", "LICENSE", "THIRD-PARTY-NOTICES.md", "licenses", "docs")) {
    $source = Join-Path $payload $name
    $target = Join-Path $portable $name
    if (Test-Path $source -PathType Container) {
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        Copy-Item -Path (Join-Path $source "*") -Destination $target -Recurse -Force
    } else {
        Copy-Item -LiteralPath $source -Destination $target -Force
    }
}
New-Item -ItemType File -Force -Path (Join-Path $portable "portable.flag") | Out-Null

Compress-Archive -Path (Join-Path $portable "*") -DestinationPath $zipPath -CompressionLevel Optimal -Force

Write-Host "[3/4] 编译安装版..."
if (-not $SkipInstaller) {
    $isccCandidates = @(
        @(
            $env:ISCC_PATH,
            "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
            "C:\Program Files\Inno Setup 6\ISCC.exe",
            "C:\Program Files (x86)\Inno Setup 7\ISCC.exe",
            "C:\Program Files\Inno Setup 7\ISCC.exe",
            (Join-Path $root "tools\inno-install\ISCC.exe")
        ) | Where-Object { $_ -and (Test-Path $_) }
    )

    if ($isccCandidates.Count -eq 0) {
        throw "找不到 Inno Setup 的 ISCC.exe。请安装 Inno Setup 6，或设置 ISCC_PATH。"
    }

    $iscc = $isccCandidates[0]
    & $iscc "/DMyAppVersion=$Version" "/DPayloadDir=$payload" (Join-Path $root "installer\SoftwareIndex.iss")
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup 编译失败" }
}

$hashFiles = @($zipPath, $installerPath) | Where-Object { Test-Path $_ }
$hashFiles | ForEach-Object {
    $hash = (Get-FileHash $_ -Algorithm SHA256).Hash.ToLower()
    "$hash  $([IO.Path]::GetFileName($_))"
} | Set-Content -Encoding utf8 (Join-Path $dist "SHA256SUMS.txt")

Write-Host "[4/4] 完成。"
Get-Item $zipPath, $installerPath, (Join-Path $dist "SHA256SUMS.txt") -ErrorAction SilentlyContinue |
    Select-Object Name, @{n = "大小(MB)"; e = { [math]::Round($_.Length / 1MB, 1) } } |
    Format-Table -AutoSize
