#!/usr/bin/env bash
# Lädt die Poly-Haven-Modelle (CC0) und vereinfacht sie mit Blender zu FBX-Dateien in Quellen/polyhaven_fbx.
# Aufruf: Tools/prepare_props.sh  (die Liste steht in Tools/props.txt: <id> <dreiecke> <dreiecke grobe Stufe> <auflösung>)
# Blender liegt woanders?  export BLENDER_EXE="/Pfad/zu/blender"
. "$(dirname "$0")/umgebung.sh"
case "$SYSTEM" in
  mac) BLENDER_DEFAULT="/Applications/Blender.app/Contents/MacOS/Blender" ;;
  windows) BLENDER_DEFAULT="$(ls -d "/c/Program Files/Blender Foundation/Blender"*/blender.exe 2>/dev/null | tail -1)" ;;
  *) BLENDER_DEFAULT="$(command -v blender)" ;;
esac
BLENDER="${BLENDER_EXE:-$BLENDER_DEFAULT}"
[ -n "$BLENDER" ] && [ -f "$BLENDER" ] || { echo "Blender fehlt: ${BLENDER:-nicht gefunden} (BLENDER_EXE setzen)"; exit 1; }
mkdir -p "$ROOT/Quellen/polyhaven_modelle" "$ROOT/Quellen/polyhaven_fbx"
grep -v '^#' "$ROOT/Tools/props.txt" | while read -r ID TRIS TRIS1 RES; do
  [ -z "$ID" ] && continue
  python3 -I "$ROOT/Tools/fetch_polyhaven_model.py" "$ROOT/Quellen/polyhaven_modelle" "${RES:-1k}" "$ID" | grep -v vorhanden
  OUT="$ROOT/Quellen/polyhaven_fbx/$ID.fbx"
  GLTF=$(ls "$ROOT/Quellen/polyhaven_modelle/$ID"/*.gltf 2>/dev/null | head -1)
  if [ -n "$GLTF" ] && [ ! -f "$OUT" ]; then
    "$BLENDER" --factory-startup --disable-autoexec -b -P "$ROOT/Tools/blender_prop.py" -- "$GLTF" "$OUT" "$TRIS" "$TRIS1" 2>&1 | grep -E "Y2555-PROP|Traceback|Error" | head -30
  fi
done
echo "Requisiten vorbereitet: $(ls "$ROOT/Quellen/polyhaven_fbx" | wc -l | tr -d ' ') FBX-Dateien"
