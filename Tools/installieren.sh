#!/usr/bin/env bash
# Nur macOS: bringt den aktuellen Build an den Ort, auf den das Dock zeigt: ~/Applications/THE YEAR 2555.app
# (gleicht den Inhalt ab, statt das Bündel zu ersetzen – der Dock-Eintrag bleibt gültig).
# Aufruf: Tools/installieren.sh   (vorher bauen: Tools/unity.sh Y2555.EditorTools.BuildForge.Build)
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SRC="$ROOT/Builds/THE YEAR 2555.app"
DEST="$HOME/Applications/THE YEAR 2555.app"
[ -d "$SRC" ] || { echo "Kein Build unter $SRC"; exit 1; }
if pgrep -f "$DEST/Contents/MacOS" >/dev/null; then echo "Das Spiel läuft gerade – erst beenden."; exit 1; fi
mkdir -p "$HOME/Applications"
rsync -a --delete "$SRC/" "$DEST/" || exit 1
codesign --verify --deep "$DEST" && echo "Installiert: $DEST"
