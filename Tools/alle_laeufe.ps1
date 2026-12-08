# Bewusst reines ASCII: Windows PowerShell 5 liest Skripte ohne Kennung nicht als UTF-8.
# Baut das Spiel einmal und spielt danach alle Probelaeufe durch (Windows, PowerShell).
# Ausgabe: je Lauf Fehler, Kernwerte und Bildrate.  Aufruf:  .\Tools\alle_laeufe.ps1
$Root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $Root
$LogDir = Join-Path $Root "Logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

$Ausgabe = Join-Path $LogDir "build_ausgabe.txt"
& (Join-Path $PSScriptRoot "unity.ps1") "Y2555.EditorTools.BuildForge.Build" *> $Ausgabe
$Code = $LASTEXITCODE
Get-Content -LiteralPath $Ausgabe -Tail 2
$BuildLog = Join-Path $LogDir "Y2555.EditorTools.BuildForge.Build.log"
$Fehler = Select-String -LiteralPath $Ausgabe, $BuildLog -Pattern 'error CS[0-9]+|Scripts have compiler errors|Y2555-FEHLER' -ErrorAction SilentlyContinue
if ($Code -ne 0 -or $Fehler) { Write-Host "BUILD GESCHEITERT"; exit 1 }

if (-not $env:LIMIT) { $env:LIMIT = "420" }
$Failed = $false
foreach ($Sz in "start", "leben", "galerie", "kampf", "freunde", "kapseln", "warden", "artillerie", "regeln", "begegnungen", "rundflug", "nacht", "zuhause", "drohne") {
    Write-Host "=== $Sz ==="
    & (Join-Path $PSScriptRoot "probelauf.ps1") -KeinBuild $Sz *> (Join-Path $LogDir "lauf_$Sz.txt")
    $Out = Join-Path $Root "Screenshots\Spiel-$Sz"
    if ($Sz -eq "start") { $Out = Join-Path $Root "Screenshots\Spiel" }
    $Protokoll = Join-Path $Out "protokoll.txt"
    $Zeilen = @(); if (Test-Path -LiteralPath $Protokoll) { $Zeilen = Get-Content -LiteralPath $Protokoll -Encoding UTF8 }
    if (-not ($Zeilen | Where-Object { $_ -match '^ENDE' })) { Write-Host "  NICHT BEENDET"; $Failed = $true }
    $Offen = $Zeilen | Where-Object { $_ -match '^FEHLER|^FEHLT' }
    if ($Offen) { $Offen | Select-Object -First 5; $Failed = $true }
    $Zeilen | Where-Object { $_ -match '^FPS|ERGEBNIS|Besiegt|aufgesessen|besetzt|bestiegen|abgeschossen|angeschlossen|Gefolge am Ende|F:|Spiegel|Schlaf|Drohne|Radio|Rakete' } |
        Select-Object -First 14 | ForEach-Object { if ($_.Length -gt 110) { $_.Substring(0, 110) } else { $_ } }
}
if ($Failed) { Write-Host "ES GIBT FEHLER"; exit 1 } else { Write-Host "ALLE LAEUFE BESTANDEN"; exit 0 }
