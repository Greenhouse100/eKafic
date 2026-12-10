# eKafic - jednokratno generisanje platformskih foldera za Flutter aplikacije
# (windows/ za desktop i android/ za mobilnu aplikaciju) i preuzimanje paketa.
# Pokretanje (iz root foldera repozitorija):  powershell -ExecutionPolicy Bypass -File scripts\flutter-setup.ps1
# Postojeci fajlovi (lib/, pubspec.yaml, README.md, AndroidManifest.xml...) se ne mijenjaju osim navedenih podesavanja.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$ui = Join-Path $root "UI"
$utf8BezBom = New-Object System.Text.UTF8Encoding($false)

# flutter create pravi testni widget_test.dart i README.md; uklanjaju se samo ako su iz sablona.
function Ukloni-Sablone {
    if (Test-Path "test\widget_test.dart") { Remove-Item "test" -Recurse -Force }
    if ((Test-Path "README.md") -and (Select-String -Path "README.md" -Pattern "A new Flutter project" -Quiet)) {
        Remove-Item "README.md" -Force
    }
}

Write-Host "== Desktop (Windows) ==" -ForegroundColor Cyan
Push-Location (Join-Path $ui "ekafic_desktop")
flutter create --platforms=windows --org ba.ekafic --project-name ekafic_desktop .
Ukloni-Sablone
flutter pub get
Pop-Location

Write-Host "== Mobilna (Android) ==" -ForegroundColor Cyan
Push-Location (Join-Path $ui "ekafic_mobile")
flutter create --platforms=android --org ba.ekafic --project-name ekafic_mobile .
Ukloni-Sablone

# Android: dozvola za internet, HTTP (bez SSL-a) prema API-ju na 10.0.2.2 i naziv aplikacije.
# Datoteka se cita i pise kao UTF-8, a naziv "eKafic" sa slovom c-akut zadaje se kodom znaka (U+0107),
# kako Windows PowerShell 5.1 ne bi pokvario kodiranje.
$manifest = Join-Path (Get-Location) "android\app\src\main\AndroidManifest.xml"
$xml = [System.IO.File]::ReadAllText($manifest, [System.Text.Encoding]::UTF8)
if ($xml -notmatch "android.permission.INTERNET") {
    $xml = $xml -replace '(<manifest[^>]*>)', "`$1`r`n    <uses-permission android:name=`"android.permission.INTERNET`" />"
}
if ($xml -notmatch "usesCleartextTraffic") {
    $xml = $xml -replace '<application', '<application android:usesCleartextTraffic="true"'
}
$naziv = "eKafi" + [char]0x0107
$xml = $xml -replace 'android:label="[^"]*"', "android:label=`"$naziv`""
[System.IO.File]::WriteAllText($manifest, $xml, $utf8BezBom)
flutter pub get
Pop-Location

Push-Location (Join-Path $ui "ekafic_shared")
flutter pub get
Pop-Location

Write-Host "Gotovo. Platformski folderi su generisani." -ForegroundColor Green
