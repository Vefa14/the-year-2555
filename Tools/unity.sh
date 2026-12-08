#!/usr/bin/env bash
# Startet Unity im Batchmode und führt eine Editor-Methode aus (macOS, Linux, Windows mit Git Bash).
# Aufruf: Tools/unity.sh <Klasse.Methode> [weitere Unity-Argumente]
# Ohne Methode: nur importieren + kompilieren.  Unter Windows ohne Git Bash: Tools\unity.ps1
. "$(dirname "$0")/umgebung.sh"
if [ ! -x "$UNITY" ] && [ ! -f "$UNITY" ]; then
  echo "[unity.sh] Unity $UNITY_VERSION nicht gefunden unter: $UNITY"
  echo "           Im Unity Hub installieren oder UNITY_EXE auf das Programm setzen."
  exit 2
fi
METHOD="$1"; [ $# -gt 0 ] && shift
NAME="${METHOD:-compile}"
LOG="$ROOT/Logs/${NAME//\//_}.log"
mkdir -p "$ROOT/Logs"
ARGS=(-batchmode -projectPath "$(natuerlich "$ROOT")" -logFile "$(natuerlich "$LOG")" -quit)
[ -n "$METHOD" ] && ARGS+=(-executeMethod "$METHOD")
START=$(date +%s)
"$UNITY" "${ARGS[@]}" "$@"
CODE=$?
END=$(date +%s)
echo "[unity.sh] $NAME exit=$CODE in $((END-START))s  log=$LOG"
grep -nE "error CS[0-9]+|Exception:|^Assertion failed|Shader error|error: |Y2555-FEHLER|Scripts have compiler errors|Aborting batchmode" "$LOG" | sort -u -t: -k2 | head -${ERRLINES:-40}
grep -n "Y2555:" "$LOG" | tail -${OUTLINES:-30}
exit $CODE
