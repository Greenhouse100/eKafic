# eKafic - build za predaju: Android APK i Windows Release folder u jednoj ZIP arhivi za GitHub Release.
# Pokretanje (iz root foldera repozitorija):  powershell -ExecutionPolicy Bypass -File scripts\build-release.ps1
# Rezultat: fit-build-GGGG-MM-DD.zip u root folderu (ne commita se; postavlja se samo u GitHub Releases).
# Adrese API-ja su podrazumijevane: http://10.0.2.2:5000 (Android emulator) i http://localhost:5000 (Windows).

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$ui = Join-Path $root "UI"
$datum = Get-Date -Format "yyyy-MM-dd"
$zip = Join-Path $root "fit-build-$datum.zip"

function Build-Aplikacija([string]$folder, [string]$cilj) {
    Push-Location (Join-Path $ui $folder)
    try {
        flutter clean
        flutter build $cilj --release
        if ($LASTEXITCODE -ne 0) { throw "Build aplikacije $folder ($cilj) nije uspio." }
    }
    finally {
        Pop-Location
    }
}

Write-Host "== Mobilna (Android APK) ==" -ForegroundColor Cyan
Build-Aplikacija "ekafic_mobile" "apk"

Write-Host "== Desktop (Windows) ==" -ForegroundColor Cyan
Build-Aplikacija "ekafic_desktop" "windows"

# Arhiva zadrzava putanje iz uputa za predaju:
#   ekafic_mobile/build/app/outputs/flutter-apk/app-release.apk
#   ekafic_desktop/build/windows/x64/runner/Release/
$privremeni = Join-Path ([System.IO.Path]::GetTempPath()) "fit-build-$datum"
if (Test-Path $privremeni) { Remove-Item $privremeni -Recurse -Force }
$apkCilj = Join-Path $privremeni "ekafic_mobile\build\app\outputs\flutter-apk"
$exeCilj = Join-Path $privremeni "ekafic_desktop\build\windows\x64\runner"
New-Item -ItemType Directory -Force -Path $apkCilj, $exeCilj | Out-Null
Copy-Item (Join-Path $ui "ekafic_mobile\build\app\outputs\flutter-apk\app-release.apk") $apkCilj
Copy-Item (Join-Path $ui "ekafic_desktop\build\windows\x64\runner\Release") $exeCilj -Recurse

if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($privremeni, $zip)
Remove-Item $privremeni -Recurse -Force

Write-Host "Arhiva za GitHub Release je spremna: $zip" -ForegroundColor Green
