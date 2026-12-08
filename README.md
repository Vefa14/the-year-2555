# THE YEAR 2555

Offene Spielwelt in Unity (URP): die Erde im Jahr 2555, nach dem Aufstand der Maschinen. Vier mal vier Kilometer, sechs Regionen, Fabriken und Vorposten der außer Kontrolle geratenen Roboter, friedliche Arbeiter, fünf Roboterfreunde, Kapseln, eine Drohne – und ein Zuhause im Wald, in dem das Spiel beginnt. Ich-Perspektive, kaum Oberfläche, keine Erklärtexte.

![Zuhause im Flüsterwald](<Screenshots/Zwischenstand/07 Zuhause.jpg>)
![Größenvergleich der Maschinen neben einer 1,80-m-Figur](<Screenshots/Zwischenstand/12 Groessenvergleich.png>)

Das Besondere am Projekt: **Fast alles entsteht aus Code.** Gelände, Bauten, Roboter, Klänge, Texturen, Szenen – erzeugt von Editor-Skripten unter `Assets/Editor`. Wer etwas ändern will, ändert in der Regel das Skript und lässt neu bauen (siehe [MITARBEIT.md](MITARBEIT.md)).

## Was man braucht

| | |
|---|---|
| Unity | **6000.6.11f1** – genau diese Version, über den Unity Hub. Module: „Windows Build Support (Mono)“ unter Windows, „Mac Build Support (Mono)“ unter macOS |
| Git | Git für Windows (bringt Git Bash mit) bzw. das Git von macOS |
| Platz | rund 2 GB für das Repository, dazu etwa 8 GB, die Unity beim ersten Öffnen anlegt (`Library/`) |
| Rechner | Grafikkarte mit Direct3D 11/12, Metal oder Vulkan; entwickelt und abgestimmt wurde auf einem Apple-Rechner in 3840×2160 |

## Erster Start

1. Repository klonen:
   ```
   git clone https://github.com/Vefa14/the-year-2555.git
   ```
2. Im Unity Hub „Add → Add project from disk“ und den Ordner wählen. Der erste Import dauert einige Minuten.
3. Unity fragt, ob die **Welt erzeugt** werden soll – bestätigen. Hauptszene und die 16 Abschnitte der Welt liegen nicht im Repository (bis 190 MB je Datei, bei jedem Bau neu geschrieben); sie entstehen in ein bis drei Minuten aus den Editor-Skripten. Später jederzeit über das Menü **Y2555 → Welt erzeugen (nach dem Klonen)**.
4. Die Szene `Assets/Game/Scenes/Welt.unity` öffnet sich. **Play** – man wacht im Bett des eigenen Hauses auf.

Ein eigenständiges Programm baut **Y2555 → Build (dieses System)**; es landet unter `Builds/`.

## Steuerung

| | Tastatur und Maus | Gamepad |
|---|---|---|
| Gehen, Umsehen | W A S D, Maus | linker / rechter Stick |
| Sprinten, Ducken, Springen | Umschalt, Strg, Leertaste | Stick drücken, B, A |
| Feuern, Zielen, Nachladen | linke / rechte Maustaste, R | RT, LT, X |
| Waffe ziehen oder wegstecken | H | Steuerkreuz links |
| Benutzen (Tür, Bett, Drohne) | E | Y |
| Besänftigen | B | Steuerkreuz hoch |
| Kapsel werfen, Kapsel wählen | Q, 1–4 | RB |
| Freunde schicken, NOVA rufen | F, V | LB, Steuerkreuz runter |
| Karte, Pause | M, Esc | Select, Start |

In der Drohne: Blick steuert die Nase, W A S D Schub, Leertaste steigen, Strg sinken, Umschalt Nachbrenner, 1–5 oder Mausrad Waffen; Radio R / Q Sender, F nächster Titel, H ein/aus.

## Aufbau

```
Assets/Editor/          Editor-Skripte: sie erzeugen die Inhalte („Schmieden“, *Forge.cs) und bauen das Spiel
Assets/Game/Scripts/    Spielcode (Roboter, Spieler, Welt, Fahrzeuge, Oberfläche …)
Assets/Game/Shaders/    eigene Shader (Gelände, Fassaden, Laub, Wasser, Dunst …)
Assets/Game/Art/        erzeugte und übernommene Inhalte: Texturen, Netze, Klänge, Modelle
Assets/Game/Prefabs/    erzeugte Prefabs (Roboter, Requisiten, Fahrzeuge …)
Assets/Game/Scenes/     Prüfstand; Hauptszene und Abschnitte entstehen lokal (nicht im Repository)
Tools/                  Werkzeuge für die Kommandozeile (Batchmode, Probeläufe)
ROADMAP.md              Aufgaben, erledigt und offen
PROGRESS.md             Verlauf in Stichzeilen
DECISIONS.md            Entscheidungen und ihre Gründe
CREDITS.md              Fremdinhalte, Quellen, Lizenzen
```

## Werkzeuge

Unity lässt sich ohne Fenster steuern. Unter macOS, Linux und in Git Bash die `.sh`-Skripte, unter Windows in PowerShell die `.ps1`-Skripte:

| Zweck | macOS / Linux / Git Bash | Windows PowerShell |
|---|---|---|
| nur kompilieren | `Tools/unity.sh` | `.\Tools\unity.ps1` |
| Editor-Methode ausführen | `Tools/unity.sh Y2555.EditorTools.Pipeline.Bootstrap` | `.\Tools\unity.ps1 Y2555.EditorTools.Pipeline.Bootstrap` |
| Spiel bauen | `Tools/unity.sh Y2555.EditorTools.BuildForge.Build` | `.\Tools\unity.ps1 Y2555.EditorTools.BuildForge.Build` |
| bauen und einen Probelauf spielen | `Tools/probelauf.sh leben` | `.\Tools\probelauf.ps1 leben` |
| alle Probeläufe | `Tools/alle_laeufe.sh` | `.\Tools\alle_laeufe.ps1` |

Liegt Unity nicht am üblichen Ort, die Umgebungsvariable `UNITY_EXE` auf das Programm setzen. Blockiert Windows die Skripte: `powershell -ExecutionPolicy Bypass -File .\Tools\unity.ps1 …`.

**Probeläufe** spielen das gebaute Spiel mit einem Autopiloten durch und schreiben Bilder und ein Protokoll nach `Screenshots/Spiel-<name>/`. Zeilen mit `FEHLER` oder `FEHLT` bedeuten: nicht bestanden. Es gibt `start`, `leben`, `galerie`, `kampf`, `freunde`, `kapseln`, `warden`, `artillerie`, `regeln`, `begegnungen`, `rundflug`, `nacht`, `zuhause`, `drohne` sowie Messläufe (`leistung`, `engpass`, `baumkosten`, `stocken`, `vergleich`).

Wichtige Bau-Abläufe (Klasse `Y2555.EditorTools.Pipeline`, auch im Menü **Y2555**):

| Ablauf | baut | Dauer (Richtwert) |
|---|---|---|
| `Bootstrap` | Abschnitte und Hauptszene | 15 s bis 3 min |
| `LifeAndWorld` | Roboter, Zeichen, Karte, Abschnitte, Hauptszene | 25 s bis 4 min |
| `ContentSectionsWorld` | alle Inhalte, Abschnitte, Hauptszene, Himmelskarte | einige Minuten |
| `Everything` | zusätzlich Gelände und Bewuchs | lang |

## Stand unter Windows

Das Projekt ist auf macOS entstanden. Für Windows vorbereitet und hier geprüft: Dateinamen und Pfadlängen, Zeilenenden, ein Windows-Build-Ziel, Werkzeuge für PowerShell und Git Bash, keine macOS-Abhängigkeit im Editor-Code, Texturformate (BC7, kein ASTC), Shader mit den Unterschieden zwischen Direct3D und Metal im Blick (Tiefe, Bildkoordinaten).

**Noch nicht erprobt**, weil kein Windows-Rechner zur Verfügung stand: das Öffnen und Bauen unter Windows selbst, die PowerShell-Skripte, das Bild unter Direct3D, die Bildrate auf Windows-Grafikkarten. Wer es als Erster dort öffnet: bitte Auffälligkeiten als Issue festhalten.

Nur unter macOS: `Tools/installieren.sh` (Kopie nach `~/Applications`), `Tools/logo.sh` mit `Tools/logo.swift` (setzt das Programmsymbol zusammen; das fertige Symbol liegt im Repository).

## Fremdinhalte

Texturen, Modelle und Musik aus freien Quellen (CC0, CC BY, SIL OFL) – vollständig aufgeführt in [CREDITS.md](CREDITS.md). Die heruntergeladenen Ausgangsdaten (`Quellen/`, rund 1,3 GB) liegen nicht im Repository; was daraus entstanden ist, schon. Nur wer Requisiten, Materialsätze oder Radiomusik neu übernehmen will, braucht sie: `Tools/fetch_*.py` und `Tools/prepare_props.sh` holen sie wieder (Blender nötig), die Herkunft der Musik steht in CREDITS.md.

## Lizenz

Das Projekt ist öffentlich einsehbar; für den eigenen Code und die eigenen Inhalte ist aber noch keine Lizenz festgelegt – es gilt also: alle Rechte vorbehalten, Weiterverwendung nur mit Erlaubnis. Mitarbeit ist willkommen (siehe [MITARBEIT.md](MITARBEIT.md)). Die Lizenzen der Fremdinhalte gelten unverändert.
