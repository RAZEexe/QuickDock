param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "QuickDock\QuickDock.csproj"
$output = Join-Path $root "dist"

# .NET SDK ni topish (PATH yangilanmagan bo'lsa ham ishlashi uchun)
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

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"

Write-Host "QuickDock build qilinmoqda..." -ForegroundColor Cyan

& $dotnet publish $project `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none `
    -o $output

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build xato bilan tugadi." -ForegroundColor Red
    exit $LASTEXITCODE
}

$exe = Join-Path $output "QuickDock.exe"
$size = [math]::Round((Get-Item $exe).Length / 1MB, 1)

Write-Host ""
Write-Host "Tayyor: $exe ($size MB)" -ForegroundColor Green
Write-Host "Bu bitta faylni xohlagan papkaga ko'chirib ishlatsangiz bo'ladi." -ForegroundColor Gray
