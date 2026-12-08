# THE YEAR 2555 – Roadmap

Legende: `[ ]` offen · `[x]` erledigt · `[~]` Übergangslösung (siehe PROGRESS.md)

## M1 – Setup
- [x] 1.1 Unity-Projekt (URP-Vorlage 6000.6.11f1) im Ordner anlegen
- [x] 1.2 Pakete: Input System, Cinemachine, ProBuilder, Shader Graph, VFX Graph, AI Navigation, Terrain Tools, Splines
- [x] 1.3 Git, .gitignore, Tools/unity.sh (Batchmode-Helfer)
- [x] 1.4 Ordnerstruktur + Assembly-Definitionen (Runtime / Editor / Tests)
- [x] 1.5 URP-Einstellungen: Forward+, GPU Resident Drawer, Schatten, HDR, SSAO, Qualitätsstufe „Mac“
- [x] 1.6 Screenshot-Skript (feste Kamerapunkte → Screenshots/)
- [x] 1.7 Erster Batchmode-Durchlauf ohne Fehler

## M2 – Spieler, Landekapsel, Panorama, UNIT-7, erster Stadtabschnitt
- [x] 2.1 Kern: Spielzustand, Ereignisbus, Eingabe-Abstraktion (VR-fähig)
- [x] 2.2 Shader-Bibliothek: Stahl/Rost, Beton, Fassade mit Fenstern, Laub, Wasser, Holo, Himmel
- [x] 2.3 Atmosphäre: Höhennebel, Sonnenstreuung, Lichtschächte als Vollbild-Pass
- [x] 2.4 Himmel: prozedural, Sonne, Sterne, Trümmerband der Orbitalstation, Wolken
- [x] 2.5 Mesh-Baukasten (abgefaste Körper, Rohre, Platten, Kabel, Ranken)
- [x] 2.6 Gebäudegenerator: Türme mit Rücksprüngen, Dachwäldern, Lianen, Holo-Reklamen
- [x] 2.7 Gelände Startzone + Stadtabschnitt, Hochbahn, Kabelbrücken, Lufttaxi-Wracks
- [x] 2.8 Vegetation: Bäume, Büsche, Gras, Wind
- [x] 2.9 Spieler: Bewegung mit Gewicht (laufen, sprinten, rutschen, Düsensprung, Kanten hochziehen)
- [x] 2.10 Kamera getrennt (Cinemachine), Hände und Füße sichtbar
- [x] 2.11 Startwaffe: Rückstoß, Mündungsfeuer, Treffer, Sound
- [x] 2.12 Landekapsel-Sequenz: Einschlag, Luke, Staub, Panorama
- [x] 2.13 UNIT-7: Modell aus Baukasten, Rollbeine, flackerndes Auge, Begrüßung
- [x] 2.14 UI minimal: Leben, Munition
- [x] 2.15 Audio-Grundlage: synthetische Klangerzeugung, Mixer, Umgebung
- [x] 2.16 Screenshots prüfen, Grafik nachschärfen bis der Maßstab stimmt

## M3 – Gesamte Welt
- [x] 3.1 Weltkarte 4×4 km: Regionenmaske, Höhenfeld, Flüsse, Küste
- [x] 3.2 Gelände-Kacheln (16 × 1 km), Bodenschichten pro Region
- [x] 3.3 Weltstreaming: Abschnitts-Szenen additiv, Fern-Stellvertreter
- [x] 3.4 THE OVERGROWTH vollständig (Straße, Brücken, Dächer begehbar)
- [x] 3.5 NEON DISTRICT (Neon, Regen, Pfützen, Gassen)
- [x] 3.6 WHISPERWOOD (Riesenbäume, Pilze, Bodennebel, Wasserfälle)
- [x] 3.7 THE HIGHLANDS (Berge, Flusstäler, Staudamm, Funkstation)
- [x] 3.8 THE RUST DUNES (begrabene Riesen, Frachterwrack, Solarfeld, Glas)
- [x] 3.9 THE DROWNED COAST (versunkene Türme, Containerschiffe, Leuchtturm)
- [x] 3.10 Drei Roboterfabriken mit Fließbändern und glühenden Schornsteinen
- [x] 3.11 Wahrzeichen: Weltraumlift-Kabel (begehbar), THE TITAN mit Siedlung, Trümmerband
- [x] 3.12 Zonenstruktur: friedlich / Grenze / feindlich – nur über Licht, Farbe, Klang
- [x] 3.13 Tag-Nacht-Zyklus
- [x] 3.14 Wetter: Regen + Pfützen, Sandsturm, Küstennebel, Fabrikgewitter
- [x] 3.15 Neutrale Roboter mit Routinen (Gärtner, Reinigung, Transport, Sammler, Reparatur)
- [x] 3.16 Robotertiere (Hirsche, Vögel, Fische, Krabben), Flucht bei Kampflärm
- [x] 3.17 Highways und Magnetbahntrassen
- [x] 3.18 Umgebungsgeschichten (Bank am Meer, Heckenschneider …)
- [x] 3.19 Minimap rund, drehend
- [x] 3.20 Große Karte mit Verhüllung
- [x] 3.21 Respawn-Punkte in friedlichen Zonen
- [x] 3.22 LODs, Occlusion, Performance-Messung 60 FPS

## M4 – Zustände, Besänftigen, Netzwerk, Ruf
- [x] 4.1 Roboterzustand (neutral/freundlich/feindlich), Augenlicht, Haltung
- [x] 4.2 Wahrnehmung (Sicht, Gehör), Gruppen
- [x] 4.3 Besänftigen (B): Hände hoch, Signal, Chance-Berechnung, UI mit Prozent
- [x] 4.4 Funknetz: Kill-Meldung mit Verzögerung, rotes Antennenblitzen
- [x] 4.5 Ruf pro Region, Erholung, Bestrafung bei sehr bösem Spiel
- [x] 4.6 Tests für Chance und Ruf

## M5 – Gegner und Kampf
- [x] 5.1 Schadensmodell: Panzerplatten, Kerne, Schwachstellen, Trümmerphysik
- [x] 5.2 WASPS
- [x] 5.3 SENTINELS (Deckung, Flanke, Granaten, Rückzug)
- [x] 5.4 CRUSHER (+ Artillerie-Transformation)
- [x] 5.5 WATCHTOWERS
- [x] 5.6 FABRIKWÄCHTER
- [x] 5.7 Feindliche Regionen bevölkern, Spawns an Fabriken
- [x] 5.8 Tod und Respawn
- [x] 5.9 Kampfmusik, Treffer-Feedback

## M6 – Roboterfreunde
- [x] 6.1 Transformationssystem (zwei Posen pro Teil, choreografierte Sequenz)
- [x] 6.2 Begleiter-KI: folgen, reagieren, selbstständig kämpfen, F = Ziel zuweisen
- [x] 6.3 UNIT-7: Infrarot-Scan durch Wände + Minimap
- [x] 6.4 SPECTER: Hacken, Spinnenform
- [x] 6.5 NOVA: Störsignal, Hover-Bike (V rufen, Driften, Boost)
- [x] 6.6 ATLAS: Feuer ziehen, Rammen, Panzerdeckung, Befreiung in der Wüste
- [x] 6.7 ECHO: Reparatur, Schutzschild
- [x] 6.8 Eigene Pieptöne pro Freund

## M7 – Holo- und Nano-Kapseln
- [x] 7.1 Kapseln aufheben, Q werfen, Projektor, Aufbau-Effekt
- [x] 7.2 THUNDERHEAD
- [x] 7.3 AEGIS
- [x] 7.4 HORNET
- [x] 7.5 Nano-Kapsel → Fahrzeug
- [x] 7.6 Zerfall in Lichtpixel

## M8 – THE WARDEN
- [x] 8.1 Arena in der größten Fabrik
- [x] 8.2 Mehrphasiger Kampf mit Transformationen
- [x] 8.3 Effekte, Musik, Abschluss

## M9 – Feinschliff
- [x] 9.1 Licht und Color Grading pro Region
- [x] 9.2 Effekte und Sound
- [x] 9.3 Performance (Profiling, 60 FPS auf Apple-Chip)
- [x] 9.4 Fehlerdurchgang
- [x] 9.5 macOS-Build in Builds/

## Danach – laufende Verbesserung
- [x] V1 NEON DISTRICT ausstatten: Neonröhren, Pfützen, enge Gassen, Dampf aus Schächten
- [x] V2 OVERGROWTH: Kabelbrücken zwischen Türmen, Lufttaxi-Wracks, geflutete U-Bahn-Eingänge, Straßenmöbel
- [x] V3 Kulisse jenseits der Karte (ferne Gebirgszüge, Inseln, Ruinenstädte am Horizont)
- [x] V4 Bodentexturen aus der Ferne: Kachelung im Wüstensand gemildert
- [x] V5 Pilze, gestürzte Stämme und Findlinge im WHISPERWOOD
- [x] V6 Bruchkante am Stausee: Becken schnitt eine gerade Kante in die Hänge
- [x] V7 Highways: liegengebliebene Fahrzeuge, Leitplanken, Schilderbrücken
- [x] V8 Tests für Besänftigungs-Chance und Ruf (4.6)
- [x] V9 Pause-Menü (Esc: WEITER / BEENDEN)
- [x] V10 Nachtsicht: Belichtung passt sich der Dunkelheit an
- [x] V11 Tastenbelegung vollständig im Build durchspielen (M große Karte, F Freunde schicken, R nachladen, V NOVA rufen)
- [x] V12 Alle Probeläufe als ein Aufruf (Tools/alle_laeufe.sh) mit Zusammenfassung
- [x] V13 Acht weitere Robotermodelle (Laternenträger, Bote, neue Bauarten) – 32 Arbeiter-/Gegnermodelle, dazu Freunde, WARDEN, HORNET, Tiere
- [x] V14 Regen sichtbar nass: Fassaden-, Stahl- und Felsshader reagieren auf Nässe, Pfützen und glänzender Asphalt im Neon District
- [x] V15 Mehr Umweltgeschichten: Angler am Stausee, Warteschlange am Frachterwrack, Windspiel in der Wüste
- [x] V16 Dachterrassen mit Feuertreppe: Kapseln als Fundstücke
- [x] V17 Begegnungen: alle vier Freunde an ihren Orten in der Welt gewinnen (Probelauf „begegnungen“), ATLAS befreien
- [x] V18 Schachbrettmuster der Bodentexturen in der Ferne beseitigt (Texturen ausgeglichen)
- [x] V19 Fernstufe der Laubbäume: Blattkarten statt Kugeln (sieht besser aus und ist schneller: Wald 98–101 statt 72–79 FPS frei)
- [x] V20 Gras dichter: geschlossene Wiesen, wo es kräftig wächst
- [ ] V21 Einzelne Innenräume (Lobby eines Turms, U-Bahn-Station) als Erkundungsziele
- [ ] V22 VR-Rig hinter IViewRig / IPlayerInput anschließen (Architektur steht, Gerät fehlt)
- [ ] V23 Spielstand sichern: Ruf, gewonnene Freunde, aufgedeckte Karte

## Grafik-Offensive (Maßstab sind Nahaufnahmen)

Grundlage
- [x] G1 Echte PBR-Textursätze (ambientCG, CC0) einbinden: Import nach Albedo/Normale/Maske, triplanarer Werkstoff-Shader mit Höhenkarte
- [x] G2 Himmelsverdeckung: gebackene Himmelskarte + Vollbild-Pass, Schluchten/Hallen/Wald werden dunkler
- [x] G3 Belichtung kalibrieren: Umgebungslicht, Rückstrahlung vom Boden, Blende öffnet sich im Schatten
- [x] G4 Wolkenschatten über der Landschaft
- [x] G5 Nachbearbeitung abstimmen (Tonwerte, Bloom, Schärfe, Körnung)

Stadt auf Augenhöhe
- [x] G6 Sockelgeschosse neu: Ladenfronten, Eingänge, Rolltore, Vordächer, Leitungen, Klimageräte, Schilder
- [x] G7 Straßen: Fahrbahnmarkierung, Zebrastreifen, Bordstein, Gehweg aus Pflaster (offen: Schachtdeckel, Ölflecken)
- [x] G8 Straßenmöbel und Unrat aus gescannten Modellen (Poly Haven, CC0)
- [x] G9 Fassaden: Tiefe hinter dem Glas (Innenräume), Rahmen, Brüstungen, Laufspuren, echter Efeu
- [x] G10 Dächer: Attika, Treppenhausköpfe, Klimageräte, Rohrtrassen, Kollektoren, Oberlichter

Natur
- [x] G11 Blatt- und Zweigatlanten aus gescannten Blättern komponieren
- [x] G12 Bäume neu: verzweigte Stämme mit Rinde, Zweigkarten, Fern-Darstellung
- [x] G13 Gras und Bodenbewuchs neu: dichtes Feld statt Büschel, Farne, Blumen, Laubstreu
- [x] G14 Gelände: Bodenschichten mit Höhenüberblendung, gescannte Felsen
- [x] G15 Wasser: gerichtete Wellen, Spiegelung im Bildraum, Lichtmuster am Grund, Brandungsbänder; nasse Straßen spiegeln Neon

Figuren und Wirkung
- [x] G16 Roboter: Baukasten neu (Schalen, Fugen, Hydraulik, Köpfe, Füße, Werkzeuge), Beschriftung, Bewegungsablauf
- [x] G17 Hände und Waffe: Form und Oberflächen neu (offen: Blick über Kimme, Beine/Stiefel)
- [x] G18 Effekte: Mündungsfeuer, Funken, Rauch, Einschläge, Trümmer, Brandflecken (offen: Roboter-Zerstörung, Wetter-Partikel prüfen)
- [x] G19a Titan mit Siedlung, versunkene Türme, Felsinseln, Gebirgskulisse, Liftkabel und Ankerturm, Wachturm
- [x] G19b Fabriken außen und innen, Staudamm, Zug der Magnetbahn, Arena, Solarfeld, Leuchtturm im Detail
- [x] G19c Lichtung im Wald neu, Pilzwald bei Nacht mit Leuchtpilzen und Glühwürmchen
- [x] G19d Hochland- und Dünenberge felsig, Glaskristalle
- [x] G23 Neon-Viertel weiter: Dunst mit Farbschein, Werbewände mit Bewegung, mehr Leben auf Straßenhöhe
- [x] G20 Nacht: Fensterlicht mit Streuung, Leuchtschilder mit Lichtschein (offen: Sterne/Mond prüfen)
- [x] G22 Bildneutrale Einsparung: Baumschatten einzeln mit eigenen Grenzen (Kaskaden lassen Abgedecktes aus); weitere Ideen: schlankeres Eckenformat der Baum-Meshes
- [x] G24 Tiere: Vögel, Krabben, Fische im Detail (Hirsche erledigt)
- [x] G25 Zerstörung der Roboter: Trümmer aus den neuen Bauteilen, Rauchfahne, Funkenflug, Brandfleck
- [ ] G21 Nahaufnahmen-Galerie prüfen, Leistung messen, alle Probeläufe, Build

## Zuhause, Drohne, Funk

Offene Punkte zuerst
- [x] H1 Vögel, Krabben, Fische neu: Modelle und Bewegungsbild (Schwarmflug, Landen, Picken, Krabbengang, Schwimmwelle)
- [x] H2 Arena im Detail (Bodenfelder, Säulen, Dock, Kran, Gießpfanne)
- [x] H3 Leuchtturm mit Wärterhaus und Hof, Sonnenkraftwerk mit Sammelturm, Tanks, Maschinenhaus
- [x] H4 Neon-Viertel: Garküchen mit Laternen und Hockern, deutlich mehr Roboter auf den Straßen (G23)
- [x] H5 Nachbearbeitung abgestimmt: Nachschärfung als eigener Pass, Bloom enger und später, Kontrast/Sättigung/Belichtung zurückgenommen (G5)

Zuhause im Flüsterwald
- [x] H6 Platz und Gelände: ovale, ebene, baumfreie Lichtung tief im Wald; dichter Waldrand; friedliche Zone
- [x] H7 Hütte außen: bewachsener Schalenbau mit Glasfront, Vordach, Terrasse
- [x] H8 Hütte innen: Rippengewölbe, Feuerstelle, Sofa, Bücherwand, Bettnische, Küche, Esstisch, Werkbank, Hygienezelle
- [x] H9 Schlafen: zwei Zeichen am Bett (8 / 15 Stunden), hinsetzen, hinlegen, Lider, Zeitlauf, aufwachen
- [x] H10 Spiegelring: 40 Scheiben, Rundumbilder des Waldes, fährt als Welle ein und hinter dem Spieler wieder hoch
- [x] H11 Landeplatz, Steg, Wasserbecken, Feuerschale, Beete, schwebende Gartenlichter

Drohne
- [x] H12 Modell außen
- [x] H13 Kanzel innen: Schalensitz, Instrumentenbrett, Waffenlampen, Radioanzeige, Knüppel, Schubhebel, Talisman
- [x] H14 Flugverhalten: Schubträgheit, Schräglage, Drift, Luftpolster, weiches Aufsetzen
- [x] H15 Drei Maschinengewehre (Zwilling, Rotorkanone, schwere Kanone)
- [x] H16 Impulslaser (Einzelschüsse)
- [x] H17 Zielsuchende Kleinraketen „Wespe“
- [x] H18 Bordradio: sechs Sender, 30 freie Titel

Ton
- [ ] H19 Ton im ganzen Spiel überarbeiten (erledigt: 60 neue Klänge für Zuhause und Drohne, Raumklang in Hütte und Gießhalle, Radio duckt die Spielmusik; offen: alte Klänge einzeln nachschärfen, Schritte je Untergrund)

Abschluss
- [ ] H20 Probeläufe für Zuhause und Drohne, alle Läufe, Build

Offen nach diesem Durchgang
- [x] H21 Chip am rechten Unterarm: Kupferfassung mit Glimmen, leuchtet auf, wenn der Ring ihn erkennt
- [ ] H22 Hände an Knüppel und Schubhebel (die vorhandenen Arme passen nicht in die Kanzel und bleiben vorerst unten)
- [ ] H23 Drohne rufen können, wenn sie fern vom Spieler steht

## Leistung in 4K (Ziel: stabile 30 bis 35 Bilder je Sekunde, ohne die Grafik herunterzuschrauben)

Gemessen wird in der Auflösung des Spielers (3840×2160, Vollbild): `BREITE=3840 HOEHE=2160 VOLLBILD=1 Tools/probelauf.sh engpass`.
Ausgangslage: Landeplatz 29,0 ms, Kante 23,6 ms, Stadtrand 31,3 ms, Stadtstraße 27,2 ms, Waldmitte 43,7 ms, Waldlichtung 39,2 ms, Zuhause 42,9 ms.

- [x] P1 Engpass-Messung in Originalauflösung (Probelauf „engpass“, schaltet System für System ab; Wetter fest, Regler angehalten)
- [x] P2 Dunst und Lichtschächte: Marsch in halber Auflösung, tiefenbewusst eingeblendet, ohne Bildkopie
- [x] P3 Umgebungsverdeckung, Leuchten, Nachschärfung an die Auflösung gebunden (in 4K so fein wie in Full-HD abgestimmt)
- [x] P4 Nässespiegelung: Strahlen in halber Auflösung, Masken in voller
- [x] P5 Bäume: vier Netzstufen aus einem Gerüst (kein Formwechsel beim Umschalten) + Fernbild; eigene lichte Schattenstufen für ferne Bäume; Laub von nah nach fern gezeichnet; Durchleuchten mit einem Schattenabgriff
- [x] P6 Lichter nach Entfernung staffeln (Lichterfeld: nur im Blickfeld und im Umkreis ihrer Wirkung, weich ausgeblendet, höchstens 200)
- [x] P7 Fassaden und Bauten: Innenräume, Scherben, Körnung enden nach Metern statt nach Pixeln; Rausch-Abtastung der Bauten ohne gewichtslose Ebenen; Nässestrahl nur, wo die Spiegelung sichtbar wäre
- [x] P8 Bildtakt-Regler gebaut, aber abgeschaltet (Unitys GPU-Zeit ist mit Bildsynchronisation unzuverlässig; siehe DECISIONS) – das Spiel läuft in voller Auflösung, so schnell es kann
- [x] P9 Drohnenflug und Flug quer durch die Welt in 4K gemessen (Probelauf „stocken“: 8,6 km, zweimal – im Schnitt 51 FPS, kein Bild über 100 ms; Drohnen-Probelauf 36,5 FPS)
- [x] P10 Bildvergleich in 4K (Probelauf „vergleich“: heutige gegen frühere Einstellungen, gleiche Ansicht, Uhr angehalten), alle Probeläufe, Build

Offen nach diesem Durchgang (Leistung)
- [ ] P11 Laubkarten enger an die Blattform schneiden (weniger leere Fläche zu füllen – hilft Bild und Schattenkarte, ohne etwas zu verändern)
- [ ] P12 Fernbilder der Bäume je Zelle zu einem Netz bündeln (über zehntausend Einzelinstanzen kosten Hauptthread, nicht Grafikkarte)
- [ ] P13 Probeläufe härten: Zielsuchrakete („drohne“) und Aufsitzen auf NOVA („freunde“) hängen an Zufall in Flugbahn bzw. Laufweg – je einmal in vier Läufen fehlgeschlagen, Wiederholungen bestanden
- [ ] P14 Regler für Takt und Auflösung auf eine verlässliche Messgröße stellen (eigene Zeitmessung der Grafikkarte), erst dann einschalten

## Logo und Installation
- [x] L1 Logo: Porträt von UNIT-7 vor tiefer Sonne, im Spiel gerendert, als macOS-Kachel (Tools/logo.sh)
- [x] L2 Programmsymbol im Build, Spiel nach ~/Applications, ans Dock geheftet (Tools/installieren.sh gleicht künftige Builds ab)


## Leben in der Welt (nach dem ersten langen Spielen: Welt wirkte leer, Maschinen zu klein, keine Feinde in Reichweite, Start nicht im Haus)

- [x] R1 Spielbeginn im Haus: Aufwachen im Bett, aufstehen, UNIT-7 wartet im Garten; Zuhause als eigenes Zeichen am Kartenrand; nach einem Ausfall wieder Aufwachen im Bett
- [x] R2 Größen: alle Maschinen deutlich größer (kein Arbeiter unter 1,80 m, Wächter gut 3 m, Crusher 4,7 m, Wachturm 5,4 m); Größenvergleich als Bild (ModelStage.Lineup)
- [x] R3 Besiedlung: Arbeitstrupps statt Einzelgänger, pendelnde Lastträger, rund viermal so viele Maschinen im Wald (59 statt etwa 15 im Umkreis von 350 m ums Zuhause)
- [x] R4 Feindgebiete in Reichweite: zwölf Vorposten über die Welt (drei 500–750 m ums Zuhause), Lager mit Wachturm, Sperrenring, Warnlicht; rote Zonen auf der Karte, rote Turm-Zeichen am Rand der Minimap
- [x] R5 Waffen: lange Rohre an allen Kampfmaschinen, neue Jäger (schnelle Vierbeiner mit Zwillings-MG bzw. Granaten)
- [x] R6 Verhalten: Streifen in Keilformation, Besprechungen, Neugier mit einem kurzen Satz, Nachsehen bei Schüssen, Aufgabenteilung im Gefecht (halten/umgehen), Funkruf um Verstärkung mit Lagemeldung, Durchkämmen nach dem Entwischen, Umkehr an der Grenze des Zuhauses; alter Stillstand-Fehler behoben
- [x] R7 Probelauf „leben“ (17 Prüfungen: Bestand, Größen, Neugier, Besprechung, Formation, Angriff, Verstärkung, Suche, Umkehr am Zuhause, Aufwachen im Bett), alle 14 Probeläufe bestanden, Leistung in 4K unverändert, Build

Offen nach diesem Durchgang (Leben)
- [ ] R8 UNIT-7 bleibt bewusst klein (Späher, 0,75 m) – falls gewünscht, größer bauen (Beine und Verwandlungen hängen an festen Maßen)
- [ ] R9 Gelände an den Vorposten nachziehen (verbrannter Boden, gerodeter Platz wie an den Fabriken) – braucht den Neubau von Gelände und Bewuchs
- [ ] R10 Weitere Waffengattungen der Gegner (Raketenwerfer mit sichtbarem Geschoss, Flammenwerfer im Nahbereich)
- [ ] R11 Kräfteverhältnis am Fabrikrand prüfen: Im Probelauf „kampf“ (Autopilot bleibt im Freien stehen und schießt) fällt der Spieler seit der dichteren Besiedlung binnen 20 Sekunden aus

## Zusammenarbeit: Windows-tauglich, gemeinsames Repository

- [x] Z1 Bestand geprüft: Dateinamen, Pfadlängen (höchstens 115 Zeichen), Groß-/Kleinschreibung, Texturformate, Editor-Code ohne macOS-Abhängigkeit (Build per Reflexion statt `UnityEditor.OSXStandalone`)
- [x] Z2 Build für Windows und Linux (`BuildForge.Build` wählt das System), Werkzeuge als Bash (macOS, Linux, Git Bash) und PowerShell
- [x] Z3 Hauptszene und Abschnitte aus dem Repository genommen (bis 190 MB je Datei): entstehen beim ersten Öffnen (`FirstOpen`, `Pipeline.Bootstrap`)
- [x] Z4 `.gitattributes`, `.editorconfig`, Ignorierliste; Aufnahmen der Probeläufe bleiben lokal
- [x] Z5 Persönliches entfernt: Benutzerpfade in 50 FBX-Dateien, Zitate und Privates in den Dokumenten
- [x] Z6 README und MITARBEIT; Titelverzeichnis des Radios ins Repository (`Tools/radio_verzeichnis.json`)
- [x] Z7 Frischen Klon gegengeprüft (macOS): 1,3 GB, Import + Welt + Build in knapp 6 Minuten, danach keine geänderte Datei; Probeläufe start, leben (17/17), drohne, kampf aus dem Klon gespielt
- [x] Z7b Nach GitHub übertragen: https://github.com/Vefa14/the-year-2555 (privat angelegt, Zweig `main` hochgeladen)
- [x] Z7c Sichtbarkeit: öffentlich (ein Link genügt zum Teilen)
- [ ] Z7d Mitarbeitende mit Schreibrecht einladen (Settings → Collaborators), sobald feststeht, wer mitmacht
- [ ] Z8 Unter Windows erproben: Öffnen, Bauen, Bild unter Direct3D, PowerShell-Skripte (braucht einen Windows-Rechner oder das Windows-Modul für einen Probe-Build vom Mac aus)
- [ ] Z9 Lizenz für eigenen Code und eigene Inhalte festlegen
