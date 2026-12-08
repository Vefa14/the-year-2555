#!/usr/bin/env bash
# Gemeinsame Einstellungen der Werkzeuge: Projektordner, Unity-Editor und gebautes Spiel –
# für macOS, Windows (Git Bash) und Linux. Wird von den anderen Skripten eingelesen.
# Liegt Unity woanders, vor dem Aufruf setzen:  export UNITY_EXE="/Pfad/zum/Unity-Programm"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY_VERSION="$(sed -n 's/^m_EditorVersion: //p' "$ROOT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
case "$(uname -s)" in
  Darwin)
    SYSTEM=mac
    UNITY_DEFAULT="/Applications/Unity/Hub/Editor/$UNITY_VERSION/Unity.app/Contents/MacOS/Unity"
    PLAYER="$ROOT/Builds/THE YEAR 2555.app/Contents/MacOS/THE YEAR 2555" ;;
  MINGW*|MSYS*|CYGWIN*)
    SYSTEM=windows
    UNITY_DEFAULT="/c/Program Files/Unity/Hub/Editor/$UNITY_VERSION/Editor/Unity.exe"
    PLAYER="$ROOT/Builds/Windows/THE YEAR 2555.exe" ;;
  *)
    SYSTEM=linux
    UNITY_DEFAULT="$HOME/Unity/Hub/Editor/$UNITY_VERSION/Editor/Unity"
    PLAYER="$ROOT/Builds/Linux/THE YEAR 2555.x86_64" ;;
esac
UNITY="${UNITY_EXE:-$UNITY_DEFAULT}"

# Pfad so, wie ihn ein Windows-Programm erwartet (unter macOS und Linux unverändert)
natuerlich() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s' "$1"; fi; }
