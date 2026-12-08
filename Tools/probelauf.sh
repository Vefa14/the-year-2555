#!/usr/bin/env bash
# Baut das Spiel (optional) und spielt es mit dem Autopiloten durch (macOS, Linux, Windows mit Git Bash).
# Aufruf: Tools/probelauf.sh [--kein-build] [szenario]
# Umgebung: BREITE, HOEHE, VOLLBILD (Auflösung), LIMIT (Sekunden), EXTRA (weitere Argumente, z. B. '-orte Wald,Zuhause')
# Unter Windows ohne Git Bash: Tools\probelauf.ps1
. "$(dirname "$0")/umgebung.sh"
cd "$ROOT"
BUILD=1
if [ "$1" = "--kein-build" ]; then BUILD=0; shift; fi
SZ="${1:-start}"
if [ $BUILD -eq 1 ]; then
  # Scheitert der Build (z. B. Kompilierfehler), darf der Lauf nicht still mit dem alten Stand weitermachen
  Tools/unity.sh Y2555.EditorTools.BuildForge.Build > "$ROOT/Logs/build_ausgabe.txt" 2>&1; CODE=$?
  tail -4 "$ROOT/Logs/build_ausgabe.txt"
  if [ $CODE -ne 0 ] || grep -qE "error CS[0-9]+|Scripts have compiler errors|Y2555-FEHLER" "$ROOT/Logs/build_ausgabe.txt" "$ROOT/Logs/Y2555.EditorTools.BuildForge.Build.log" 2>/dev/null; then
    echo "[probelauf] BUILD GESCHEITERT – kein Lauf"; exit 1
  fi
fi
if [ ! -f "$PLAYER" ]; then echo "[probelauf] Kein gebautes Spiel unter $PLAYER – erst bauen (ohne --kein-build)."; exit 1; fi
OUT="$ROOT/Screenshots/Spiel"
[ "$SZ" != "start" ] && OUT="$ROOT/Screenshots/Spiel-$SZ"
# macOS: Das Spiel merkt sich die Auflösung, in der es zuletzt lief. Der Probelauf stellt danach wieder her, was eingestellt war.
SCHLUESSEL=("Screenmanager Fullscreen mode" "Screenmanager Resolution Width" "Screenmanager Resolution Height" "Screenmanager Resolution Use Native")
WERTE=("" "" "" "")
APP_ID=""
if [ "$SYSTEM" = mac ]; then
  APP_ID=$(defaults read "$ROOT/Builds/THE YEAR 2555.app/Contents/Info" CFBundleIdentifier 2>/dev/null)
  if [ -n "$APP_ID" ]; then
    for i in 0 1 2 3; do WERTE[$i]=$(defaults read "$APP_ID" "${SCHLUESSEL[$i]}" 2>/dev/null); done
  fi
fi
rm -rf "$OUT"; mkdir -p "$OUT" "$ROOT/Logs"
# $EXTRA bewusst ohne Anführungszeichen: mehrere Argumente
"$PLAYER" -screen-fullscreen ${VOLLBILD:-0} -screen-width ${BREITE:-1920} -screen-height ${HOEHE:-1080} -autopilot "$(natuerlich "$OUT")" -szenario "$SZ" $EXTRA -logFile "$(natuerlich "$ROOT/Logs/player.log")" >/dev/null 2>&1 &
PID=$!
i=0
while [ $i -lt ${LIMIT:-200} ]; do sleep 1; i=$((i+1)); kill -0 $PID 2>/dev/null || break; done
kill $PID 2>/dev/null
sleep 1
if [ -n "$APP_ID" ]; then
  for k in 0 1 2 3; do [ -n "${WERTE[$k]}" ] && defaults write "$APP_ID" "${SCHLUESSEL[$k]}" -int "${WERTE[$k]}"; done
fi
echo "[probelauf] $SZ beendet nach ${i}s"
cat "$OUT/protokoll.txt" 2>/dev/null
grep -nE "Exception|NullReference|Shader error" "$ROOT/Logs/player.log" | head -12
ls "$OUT" | tr '\n' ' '
