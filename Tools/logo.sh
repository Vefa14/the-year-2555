#!/usr/bin/env bash
# Logo des Spiels neu erzeugen: Porträt von UNIT-7 im Spiel rendern, zur macOS-Kachel zusammensetzen, als Programmsymbol setzen.
# Aufruf: Tools/logo.sh   (danach Tools/unity.sh Y2555.EditorTools.BuildForge.Build, damit die App das Symbol trägt)
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
Tools/unity.sh Y2555.EditorTools.LogoForge.Render -datei roh | tail -2 || exit 1
mkdir -p "$ROOT/Assets/Game/Art/Logo"
swift Tools/logo.swift Screenshots/Logo/roh.png Screenshots/Logo/roh_maske.png Screenshots/Logo/roh.txt "$ROOT/Assets/Game/Art/Logo/AppIcon.png" 1.3 0.04 -0.045 || exit 1
Tools/unity.sh Y2555.EditorTools.LogoForge.Apply | tail -2
