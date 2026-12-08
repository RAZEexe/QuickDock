param(
    [string]$Version = "1.0.0",
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "QuickDock\QuickDock.csproj"
$publishDir = Join-Path $root "publish"
$releasesDir = Join-Path $root "Releases"
$iconPath = Join-Path $root "QuickDock\Assets\app.ico"

# .NET SDK ni topish
$dotnet = $null
$command = Get-Command dotnet -ErrorAction SilentlyContinue
if ($command) {
    $dotnet = $command.Source
}
else {
    $candidates = @(
        (Join-Path $env:ProgramFiles "dotnet\dotnet.exe"),
        (Join-Path ${env:ProgramFiles(x86)} "dotnet\dotnet.exe")
    )
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path $candidate)) {
            $dotnet = $candidate
            break
        }
    }
}

if (-not $dotnet) {
    Write-Host "dotnet SDK topilmadi. Avval .NET 8 SDK o'rnating:" -ForegroundColor Red
    Write-Host "  winget install Microsoft.DotNet.SDK.8" -ForegroundColor Yellow
    exit 1
}

$vpk = Get-Command vpk -ErrorAction SilentlyContinue
if (-not $vpk) {
    $userTools = Join-Path $env:USERPROFILE ".dotnet\tools\vpk.exe"
    if (Test-Path $userTools) {
        $vpk = $userTools
    }
    else {
        Write-Host "vpk topilmadi. Avval o'rnating:" -ForegroundColor Red
        Write-Host "  dotnet tool install -g vpk" -ForegroundColor Yellow
        exit 1
    }
}
else {
    $vpk = $vpk.Source
}

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"

if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}

Write-Host "1. QuickDock publish qilinmoqda (v$Version)..." -ForegroundColor Cyan

& $dotnet publish $project `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:Version=$Version `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    Write-Host "Publish xato bilan tugadi." -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host "2. Velopack paketlari yaratilmoqda..." -ForegroundColor Cyan

& $vpk pack `
    --packId QuickDock `
    --packVersion $Version `
    --packDir $publishDir `
    --mainExe QuickDock.exe `
    --runtime $Runtime `
    --icon $iconPath `
    --outputDir $releasesDir

if ($LASTEXITCODE -ne 0) {
    Write-Host "vpk pack xato bilan tugadi." -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host ""
Write-Host "Tayyor! Paketlar papkasi: $releasesDir" -ForegroundColor Green
Write-Host "GitHub Releases'ga Releases/ ichidagi barcha fayllarni (Setup.exe, RELEASES, .nupkg) yuklang." -ForegroundColor Gray
