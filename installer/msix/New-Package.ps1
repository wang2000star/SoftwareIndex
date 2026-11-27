[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Payload,
    [Parameter(Mandatory)][string]$Staging,
    [Parameter(Mandatory)][string]$OutputFile,
    [Parameter(Mandatory)][string]$PackageVersion,
    [string]$IdentityName,
    [string]$Publisher,
    [string]$PublisherDisplayName
)

$ErrorActionPreference = "Stop"
$makeAppx = $env:MAKEAPPX_PATH
if (-not $makeAppx) {
    $makeAppx = (Get-Command MakeAppx.exe -ErrorAction SilentlyContinue).Source
}
if (-not $makeAppx) {
    $sdkRoot = Join-Path ([Environment]::GetFolderPath("ProgramFilesX86")) "Windows Kits\10\bin"
    if (Test-Path -LiteralPath $sdkRoot) {
        $makeAppx = Get-ChildItem -LiteralPath $sdkRoot -Directory |
            Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' } |
            Sort-Object { [version]$_.Name } -Descending |
            ForEach-Object { Join-Path $_.FullName "x64\MakeAppx.exe" } |
            Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
            Select-Object -First 1
    }
}
if (-not $makeAppx -or -not (Test-Path -LiteralPath $makeAppx -PathType Leaf)) {
    throw "找不到 MakeAppx.exe。请安装 Windows SDK，或设置 MAKEAPPX_PATH。"
}
$makePri = $env:MAKEPRI_PATH
if (-not $makePri) {
    $makePri = Join-Path (Split-Path -Parent $makeAppx) "MakePri.exe"
}
if (-not (Test-Path -LiteralPath $makePri -PathType Leaf)) {
    throw "找不到 MakePri.exe。请安装 Windows SDK，或设置 MAKEPRI_PATH。"
}

Copy-Item -LiteralPath $Payload -Destination $Staging -Recurse
$manifestFile = Join-Path $Staging "AppxManifest.xml"
$manifest = [xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot "AppxManifest.xml") -Raw)
$manifest.Package.Identity.Version = $PackageVersion
if (-not [string]::IsNullOrWhiteSpace($IdentityName)) {
    $manifest.Package.Identity.Name = $IdentityName
    $manifest.Package.Identity.Publisher = $Publisher
    $manifest.Package.Properties.PublisherDisplayName = $PublisherDisplayName
}
$manifest.Save($manifestFile)

& $makePri new /pr (Join-Path $PSScriptRoot "Strings") /cf (Join-Path $PSScriptRoot "priconfig.xml") `
    /in $manifest.Package.Identity.Name /of (Join-Path $Staging "resources.pri") /o
if ($LASTEXITCODE -ne 0) { throw "MakePri 编译失败" }

Add-Type -AssemblyName System.Drawing.Common
$assetDir = Join-Path $Staging "MSIXAssets"
New-Item -ItemType Directory -Path $assetDir | Out-Null
$logo = [Drawing.Image]::FromFile((Join-Path $Staging "Assets\app.png"))
$sizes = @{
    "StoreLogo.png" = 50
    "Square44x44Logo.png" = 44
    "Square150x150Logo.png" = 150
}
try {
    foreach ($file in $sizes.Keys) {
        $size = $sizes[$file]
        $image = [Drawing.Bitmap]::new($size, $size)
        try {
            $graphics = [Drawing.Graphics]::FromImage($image)
            try {
                $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.DrawImage($logo, 0, 0, $size, $size)
            } finally {
                $graphics.Dispose()
            }
            $image.Save((Join-Path $assetDir $file), [Drawing.Imaging.ImageFormat]::Png)
        } finally {
            $image.Dispose()
        }
    }
} finally {
    $logo.Dispose()
}

& $makeAppx pack /d $Staging /p $OutputFile /o
if ($LASTEXITCODE -ne 0) { throw "MakeAppx 编译失败" }
