# Mitarbeit

## Der Grundsatz: Inhalte entstehen aus Code

Gelände, Bauten, Roboter, Klänge, Texturen, Prefabs und Szenen werden von Editor-Skripten erzeugt (`Assets/Editor/*Forge.cs`). Die Szene ist ein **Erzeugnis**, keine Quelle: Wer in der geöffneten Szene etwas von Hand verschiebt, verliert es beim nächsten Bau. Änderungen gehören ins Skript – danach den passenden Ablauf laufen lassen.

| Was geändert wurde | Danach bauen | So |
|---|---|---|
| Spielcode (`Assets/Game/Scripts`) | nichts | Play drücken |
| Besiedlung, Stadt, Straßen, Landschaftsdetails | Abschnitte und Hauptszene | Menü **Y2555 → Welt erzeugen** bzw. `Pipeline.Bootstrap` |
| Roboter (Bau, Größen, Waffen) | Roboter, Abschnitte, Hauptszene | `Pipeline.LifeAndWorld` |
| Zuhause, Wahrzeichen, Hauptszene | Hauptszene | `Pipeline.WorldOnly` |
| Materialien, Requisiten, Klänge, Oberfläche | Inhalte, Abschnitte, Hauptszene | `Pipeline.ContentSectionsWorld` |
| Bäume | Bäume und Hauptszene | `Pipeline.TreesAndWorld` |
| Gelände, Bewuchs | Gelände bzw. Bewuchs, Hauptszene | `Pipeline.TerrainWorldShots`, `Pipeline.VegetationWorldShots` |

Aufruf jeweils `Tools/unity.sh Y2555.EditorTools.<Ablauf>` (PowerShell: `.\Tools\unity.ps1 …`) oder über das Menü **Y2555** im Editor.

## Was im Repository liegt – und was nicht

| | im Repository | warum |
|---|---|---|
| Code, Shader, Werkzeuge, Dokumente | ja | |
| Erzeugte Texturen, Klänge, Modelle, Gelände, Bewuchs, Prefabs | ja | teuer zu erzeugen, ändern sich selten |
| Hauptszene, 16 Abschnitte, ihre Netze, Szenenliste des Builds | **nein** | groß (bis 190 MB je Datei), bei jedem Bau neu; in einer Minute erzeugt |
| `Library/`, `Builds/`, `Logs/`, Aufnahmen der Probeläufe | nein | entstehen lokal |
| `Quellen/` (heruntergeladene Ausgangsdaten) | nein | 1,3 GB; siehe README |

Alle Unity-Inhalte sind **binär** gespeichert (Editor-Einstellung „Force Binary“, gesetzt in `ProjectSetup`). Sie lassen sich nicht zusammenführen – das ist gewollt: Gemischt wird im Code, erzeugt wird daraus.

## Ablauf einer Änderung

1. Eigenen Zweig anlegen: `git switch -c thema/kurzer-name` (wer keine Schreibrechte hat, arbeitet in einer eigenen Kopie – auf GitHub „Fork“ – und stellt von dort den Pull Request)
2. Ändern, bauen, im Spiel ansehen.
3. Prüfen: den Probelauf, der zur Änderung passt (`Tools/probelauf.sh leben`, `kampf`, `zuhause` …); vor größeren Zusammenführungen alle (`Tools/alle_laeufe.sh`, rund 20 Minuten). Kein `FEHLER`, kein `FEHLT`.
4. Einchecken, hochladen, Pull Request stellen. In `PROGRESS.md` eine Zeile ergänzen; neue Aufgaben und Erledigtes in `ROADMAP.md`; Entscheidungen mit Begründung in `DECISIONS.md`.

## Regeln beim Einchecken

- **`.meta`-Dateien gehören immer dazu.** Neue Datei ohne `.meta` oder umgekehrt bricht Verweise bei allen anderen.
- **Erzeugte Dateien nur einchecken, wenn sich ihr Erzeuger geändert hat.** `git status` zeigt nach einem Bau manchmal Dateien, die nur neu geschrieben wurden. Bekannt: Die Roboter-Prefabs bekommen bei jedem Bau neue innere Kennungen. Wer nicht am Roboterbau gearbeitet hat, verwirft sie:
  `git restore Assets/Game/Prefabs/Roboter Assets/Game/Art/Meshes/Roboter` – und erzeugt danach die Welt neu, damit die Abschnitte wieder zu den Prefabs passen.
- **Konflikt in einer Binärdatei:** nicht versuchen zu mischen. Eine Seite nehmen (`git checkout --theirs <Datei>` oder `--ours`), dann neu erzeugen.
- **Nach dem Holen fremder Änderungen** an Editor-Skripten die Welt neu erzeugen (Menü **Y2555 → Welt erzeugen**); sie liegt ja nur lokal.
- Unity-Version und Pakete (`Packages/manifest.json`, `ProjectSettings/`) nur nach Absprache ändern.
- Dateinamen ohne Umlaute und Sonderzeichen, keine Namen, die sich nur in Groß-/Kleinschreibung unterscheiden (Windows und macOS unterscheiden sie nicht).
- Nichts Persönliches einchecken: keine Zugangsdaten, keine Pfade aus dem eigenen Benutzerordner (Exportprogramme wie Blender schreiben sie gern in FBX-Dateien).
- Fremdinhalte nur mit Lizenz, die die Weitergabe erlaubt (CC0, CC BY, OFL …) – und Eintrag in `CREDITS.md`.

## Gestaltungsregeln des Spiels

Sie gelten für alles, was der Spieler sieht und hört:

- Kein Tutorial, keine Einblendungen, keine Hinweistexte, kein „Drücke E“ – für Interaktionen nur ein kleines Zeichen.
- Wenig Oberfläche: Minimap, Leben, Munition, Besänftigen mit Chance.
- Roboter sprechen höchstens einen kurzen Satz. Keine Questmarker, kein Questlog, keine Textsequenzen.
- Nichts darf nach Platzhalter aussehen. Der Nahbereich wird nie für die Bildrate verschlechtert; gespart wird in der Ferne.
- Spieltexte auf Deutsch.

## Code

- Ein `MonoBehaviour` je Datei; Namensräume `Y2555.*` (Spiel) und `Y2555.EditorTools` (Editor).
- Kommentare erklären das Warum, auf Deutsch.
- Zufall in Editor-Skripten immer mit festem Startwert (`Y2555.Core.Rng`), sonst ändern sich erzeugte Dateien bei jedem Bau.
- Editor-Code darf nichts voraussetzen, was es nur auf einem System gibt (kein `UnityEditor.OSXStandalone…`, keine festen Pfade, keine Aufrufe von Systemprogrammen).

## Unter Windows

- PowerShell-Skripte liegen neben den Shell-Skripten (`Tools\*.ps1`); mit Git Bash laufen auch die `.sh`-Fassungen.
- Zeilenenden regelt `.gitattributes`; `core.autocrlf` muss niemand umstellen.
- Die Windows-Seite ist vorbereitet, aber noch nicht erprobt (siehe README, „Stand unter Windows“). Erste Erfahrungen bitte als Issue.
