# Bewusst reines ASCII: Windows PowerShell 5 liest Skripte ohne Kennung nicht als UTF-8.
# Startet Unity im Batchmode und fuehrt eine Editor-Methode aus (Windows, PowerShell).
# Aufruf:  .\Tools\unity.ps1 <Klasse.Methode> [weitere Unity-Argumente]
# Ohne Methode: nur importieren + kompilieren.
# Liegt Unity woanders:  $env:UNITY_EXE = "D:\Unity\6000.6.11f1\Editor\Unity.exe"
# Blockiert Windows das Skript:  powershell -ExecutionPolicy Bypass -File .\Tools\unity.ps1 ...
$Root = Split-Path -Parent $PSScriptRoot
$Method = if ($args.Count -gt 0) { [string]$args[0] } else { "" }
$Rest = @(); if ($args.Count -gt 1) { $Rest = $args[1..($args.Count - 1)] }

$Version = ""
foreach ($line in Get-Content -LiteralPath (Join-Path $Root "ProjectSettings\ProjectVersion.txt")) {
    if ($line -match '^m_EditorVersion:\s*(.+)$') { $Version = $Matches[1].Trim() }
}
$Unity = $env:UNITY_EXE
if (-not $Unity) { $Unity = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$Version\Editor\Unity.exe" }
if (-not (Test-Path -LiteralPath $Unity)) {
    Write-Host "[unity.ps1] Unity $Version nicht gefunden unter: $Unity"
    Write-Host "            Im Unity Hub installieren oder `$env:UNITY_EXE auf Unity.exe setzen."
    exit 2
}

$Name = if ($Method) { $Method } else { "compile" }
$LogDir = Join-Path $Root "Logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$Log = Join-Path $LogDir (($Name -replace '[\\/]', '_') + ".log")

# Start-Process setzt die Argumente zu einer Zeile zusammen: alles mit Leerzeichen braucht eigene Anfuehrungszeichen.
function Quote([string]$a) { if ($a -match '[\s"]') { '"' + ($a -replace '"', '\"') + '"' } else { $a } }
$List = @("-batchmode", "-projectPath", $Root, "-logFile", $Log, "-quit")
if ($Method) { $List += @("-executeMethod", $Method) }
$List += $Rest
$Line = ($List | ForEach-Object { Quote ([string]$_) }) -join " "

$Start = Get-Date
# Nicht "-Wait": das wartet auch auf Hilfsprozesse, die Unity offen laesst (Lizenzdienst) - und haengt dann.
$Process = Start-Process -FilePath $Unity -ArgumentList $Line -PassThru
$null = $Process.Handle        # sonst kennt PowerShell den Rueckgabewert nach dem Ende nicht
$Process.WaitForExit()
$Code = $Process.ExitCode
$Seconds = [int]((Get-Date) - $Start).TotalSeconds
Write-Host "[unity.ps1] $Name exit=$Code in ${Seconds}s  log=$Log"
if (Test-Path -LiteralPath $Log) {
    $ErrLines = if ($env:ERRLINES) { [int]$env:ERRLINES } else { 40 }
    $OutLines = if ($env:OUTLINES) { [int]$env:OUTLINES } else { 30 }
    Select-String -LiteralPath $Log -Pattern 'error CS[0-9]+|Exception:|^Assertion failed|Shader error|error: |Y2555-FEHLER|Scripts have compiler errors|Aborting batchmode' |
        ForEach-Object { $_.Line } | Sort-Object -Unique | Select-Object -First $ErrLines
    Select-String -LiteralPath $Log -Pattern 'Y2555:' | ForEach-Object { $_.Line } | Select-Object -Last $OutLines
}
exit $Code
