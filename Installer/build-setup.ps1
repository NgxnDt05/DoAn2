# =============================================================================
# Script đóng gói 1 chạm: Publish Self-Contained (.NET 8 win-x64) -> Setup.exe
# =============================================================================
$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$csproj   = Join-Path $repoRoot "TourManagerPro\TourManagerPro.csproj"
$pubDir   = Join-Path $repoRoot "publish\win-x64"
$issFile  = Join-Path $PSScriptRoot "TourManagerPro.iss"
$outExe   = Join-Path $repoRoot "TourManagerPro_Setup.exe"

Write-Host "[1/3] Dong cac tien trinh TourManagerPro dang chay (neu co)..." -ForegroundColor Cyan
Get-Process TourManagerPro -ErrorAction SilentlyContinue | Stop-Process -Force

Write-Host "[2/3] Publish ung dung Release Self-Contained (win-x64)..." -ForegroundColor Cyan
if (Test-Path $pubDir) {
    Remove-Item $pubDir -Recurse -Force
}
dotnet publish $csproj -c Release -r win-x64 --self-contained true -p:IncludeNativeLibrariesForSelfExtract=true -o $pubDir
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish that bai voi ma loi $LASTEXITCODE"
}

Write-Host "[3/3] Bien dich bo cai dat bang Inno Setup 6..." -ForegroundColor Cyan
$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { $iscc = $cmd.Source }
}
if (-not $iscc) {
    throw "Khong tim thay ISCC.exe (Inno Setup 6). Hay cai dat bang: winget install JRSoftware.InnoSetup"
}

& $iscc $issFile
if ($LASTEXITCODE -ne 0) {
    throw "Bien dich Inno Setup that bai voi ma loi $LASTEXITCODE"
}

$info = Get-Item $outExe
$sizeMb = [Math]::Round($info.Length / 1MB, 2)
Write-Host ""
Write-Host "HOAN TAT DONG GOI FILE SETUP!" -ForegroundColor Green
Write-Host "Duong dan: $($info.FullName)" -ForegroundColor Green
Write-Host "Dung luong: $sizeMb MB" -ForegroundColor Green
