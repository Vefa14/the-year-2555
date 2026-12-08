#!/usr/bin/env bash
# Baut das Spiel einmal und spielt danach alle Probeläufe durch. Ausgabe: je Lauf Fehler, Kernwerte und Bildrate.
# (macOS, Linux, Windows mit Git Bash – unter Windows ohne Git Bash: Tools\alle_laeufe.ps1)
. "$(dirname "$0")/umgebung.sh"
cd "$ROOT"
mkdir -p "$ROOT/Logs"
Tools/unity.sh Y2555.EditorTools.BuildForge.Build > "$ROOT/Logs/build_ausgabe.txt" 2>&1; CODE=$?
tail -2 "$ROOT/Logs/build_ausgabe.txt"
if [ $CODE -ne 0 ] || grep -qE "error CS[0-9]+|Scripts have compiler errors|Y2555-FEHLER" "$ROOT/Logs/build_ausgabe.txt" "$ROOT/Logs/Y2555.EditorTools.BuildForge.Build.log" 2>/dev/null; then echo "BUILD GESCHEITERT"; exit 1; fi
FAILED=0
for SZ in start leben galerie kampf freunde kapseln warden artillerie regeln begegnungen rundflug nacht zuhause drohne; do
  echo "=== $SZ ==="
  LIMIT=${LIMIT:-420} Tools/probelauf.sh --kein-build $SZ > "$ROOT/Logs/lauf_$SZ.txt" 2>&1
  OUT="$ROOT/Screenshots/Spiel-$SZ"; [ "$SZ" = "start" ] && OUT="$ROOT/Screenshots/Spiel"
  if ! grep -q "^ENDE" "$OUT/protokoll.txt" 2>/dev/null; then echo "  NICHT BEENDET"; FAILED=1; fi
  if grep -qE "^FEHLER|^FEHLT" "$OUT/protokoll.txt" 2>/dev/null; then grep -E "^FEHLER|^FEHLT" "$OUT/protokoll.txt" | head -5; FAILED=1; fi
  grep -E "^FPS|ERGEBNIS|Besiegt|aufgesessen|besetzt|bestiegen|abgeschossen|angeschlossen|Gefolge am Ende|F:|Spiegel|Schlaf|Drohne|Radio|Rakete" "$OUT/protokoll.txt" 2>/dev/null | cut -c1-110 | head -14
done
[ $FAILED -eq 0 ] && echo "ALLE LÄUFE BESTANDEN" || echo "ES GIBT FEHLER"
exit $FAILED
