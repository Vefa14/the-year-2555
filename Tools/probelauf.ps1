# Bewusst reines ASCII: Windows PowerShell 5 liest Skripte ohne Kennung nicht als UTF-8.
# Baut das Spiel (optional) und spielt es mit dem Autopiloten durch (Windows, PowerShell).
# Aufruf:  .\Tools\probelauf.ps1 [-KeinBuild] [szenario]
# Umgebung: $env:BREITE, $env:HOEHE, $env:VOLLBILD (Aufloesung), $env:LIMIT (Sekunden), $env:EXTRA (weitere Argumente, z. B. '-orte Wald,Zuhause')
# Hinweis: Das Spiel merkt sich die zuletzt benutzte Aufloesung (Registrierung, HKCU\Software\<Firma>\THE YEAR 2555).
param([switch]$KeinBuild, [string]$Szenario = "start")
$Root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $Root
$LogDir = Join-Path $Root "Logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

if (-not $KeinBuild) {
    # Scheitert der Build (z. B. Kompilierfehler), darf der Lauf nicht still mit dem alten Stand weitermachen
    $Ausgabe = Join-Path $LogDir "build_ausgabe.txt"
    & (Join-Path $PSScriptRoot "unity.ps1") "Y2555.EditorTools.BuildForge.Build" *> $Ausgabe
    $Code = $LASTEXITCODE
    Get-Content -LiteralPath $Ausgabe -Tail 4
    $BuildLog = Join-Path $LogDir "Y2555.EditorTools.BuildForge.Build.log"
    $Fehler = Select-String -LiteralPath $Ausgabe, $BuildLog -Pattern 'error CS[0-9]+|Scripts have compiler errors|Y2555-FEHLER' -ErrorAction SilentlyContinue
    if ($Code -ne 0 -or $Fehler) { Write-Host "[probelauf] BUILD GESCHEITERT - kein Lauf"; exit 1 }
}

$Player = Join-Path $Root "Builds\Windows\THE YEAR 2555.exe"
if (-not (Test-Path -LiteralPath $Player)) { Write-Host "[probelauf] Kein gebautes Spiel unter $Player - erst bauen (ohne -KeinBuild)."; exit 1 }
$Out = Join-Path $Root "Screenshots\Spiel"
if ($Szenario -ne "start") { $Out = Join-Path $Root "Screenshots\Spiel-$Szenario" }
if (Test-Path -LiteralPath $Out) { Remove-Item -LiteralPath $Out -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Out | Out-Null

$Breite = if ($env:BREITE) { $env:BREITE } else { "1920" }
$Hoehe = if ($env:HOEHE) { $env:HOEHE } else { "1080" }
$Vollbild = if ($env:VOLLBILD) { $env:VOLLBILD } else { "0" }
$Limit = if ($env:LIMIT) { [int]$env:LIMIT } else { 200 }
$PlayerLog = Join-Path $LogDir "player.log"
$Line = "-screen-fullscreen $Vollbild -screen-width $Breite -screen-height $Hoehe -autopilot `"$Out`" -szenario $Szenario $($env:EXTRA) -logFile `"$PlayerLog`""

$Start = Get-Date
$Process = Start-Process -FilePath $Player -ArgumentList $Line -PassThru
if (-not $Process.WaitForExit($Limit * 1000)) { try { $Process.Kill() } catch { } }
$Seconds = [int]((Get-Date) - $Start).TotalSeconds
Write-Host "[probelauf] $Szenario beendet nach ${Seconds}s"
$Protokoll = Join-Path $Out "protokoll.txt"
if (Test-Path -LiteralPath $Protokoll) { Get-Content -LiteralPath $Protokoll -Encoding UTF8 }
if (Test-Path -LiteralPath $PlayerLog) {
    Select-String -LiteralPath $PlayerLog -Pattern 'Exception|NullReference|Shader error' | Select-Object -First 12 | ForEach-Object { "$($_.LineNumber):$($_.Line)" }
}
(Get-ChildItem -LiteralPath $Out -Name) -join " "
