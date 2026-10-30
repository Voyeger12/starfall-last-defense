# Story-Cinematic „Starfall“

Die Story-Cinematic läuft nach dem Anlegen eines Profils. Danach kommen die Trainingsfrage, die Simulation, die Fleet-Ops-Tour und der erste Einsatz.

## Technik

- **Timeline:** `Assets/_Starfall/Cinematics/StoryTimeline.playable`
  - Shot-Spur (`CinematicShotTrack`, Clips `CinematicShotAsset`): Shot, Untertitel, Ort, Kamera von/zu (x, y, Zoom), Kurve, Blenden
  - Musikspur und SFX-Spur
  - Dauern und Sound-Positionen lassen sich im Timeline-Fenster bearbeiten.
  - Der Builder erzeugt die Timeline nur neu, wenn `StarfallCinematicBuilder.Version` erhöht wird.
- **Darstellung:** `UI/StoryIntro.cs`
  - Liest jeden Frame die Director-Zeit und rendert den aktiven Shot.
  - Virtuelle Kamera über Tiefenebenen (Parallax und tiefenrichtiger Zoom).
  - Im HAVEN-Shot fährt die Kamera echt zu (Dolly) und bewegt dabei nur die Weltraum-Ebenen.
- **Schiffe:** `Cinematics/ShipMotion.cs`
  - `FlightPath`: Catmull-Rom-Spline in 3D, z ist die Tiefe und bestimmt Größe und Parallax.
  - `SpeedProfile`: Anfahren, Reisegeschwindigkeit und Bremsen getrennt.
  - `HullClass`: Wendegrenze und Federhärte pro Klasse.
    - Mutterschiff: kaum Gieren, langes Bremsen
    - Kryth-Jäger: agil
    - Archen: träge
    - Abfangjäger: präzise
  - `ShipActor`: Die Ausrichtung folgt einer gedämpften Feder und kann von der Flugrichtung abweichen. Der Schub kommt aus der echten Beschleunigung: Triebwerk, Bremsflares an der Nase, Lagedüsen. Dazu Navigationslichter, Bewegungsunschärfe nur bei schnellen Vorbeiflügen und Sortierung nach Tiefe.
- **Shader:**
  - `Starfall/UIPlanet`: rotierender Globus mit Wolken, Terminator, Stadtlichtern und Brand
  - `Starfall/UILit`: Normal-Map-Licht für Vesta, Brocken und Mutterschiff
- **Grafiken:** `Tools/generate_cinematic_art.py`, `Tools/generate_story_ships.py` (Jäger, Mutterschiff, Arche, Werft und Werft-Trümmer)
- **Audio:** `Tools/generate_cinematic_audio.py`. Eigener 60-s-Score und SFX, alles prozedural, ohne externe Assets.

## Shotliste (Sekunden)

| Zeit | Shot | Bild und Bewegung | Ton |
|---|---|---|---|
| 0–7 | Establish | Erde, Sonne. Ab ca. 0,5 s ist ein Frachter unter der Erde unterwegs, ab 0,35 s überholt eine Patrouille die Kamera und steigt in die Tiefe | Drone, Schimmer |
| 7–15 | Reveal | Das Mutterschiff gleitet herein und bremst lange; seine Lichter zünden mit dem ersten Brass-Hit. Ab 3,9 s fallen drei Jägerstaffeln aus dem Hangar und ziehen ein Netz um die Erde | Brass-Hits, Puls |
| 15–24 | Impact | Kamera schwenkt vom Mutterschiff zur Erde. Angriffsläufe mit Strahlen; Einschlag bei 18 s, die Erde brennt. Sechs Archen fliehen durch getrennte Korridore, zwei Jäger nehmen die Verfolgung auf | Riser, Einschlag, Toms |
| 24–33 | Exodus | Tracking-Shot durch den Gürtel. Jede Arche hat ihre eigene Bahn zu ihrer Bucht der Werft neben Vesta; Ankünfte etwa alle 0,7 s, die Bucht leuchtet beim Einflug auf. Eine Arche überholt die Kamera | einsames Thema |
| 33–42 | HAVEN | Anschluss an den Exodus. Die Kamera schwenkt auf Vesta – die Werft gleitet in gleicher Größe seitlich aus dem Bild –, dann fährt sie ins Becken; nahe Brocken wandern dabei aus dem Bild. Match-Überblendung in die Stadt, Titel auf dem Glockenschlag | Dur, Glocken |
| 42–50 | Threat | Stille, Herzschlag. Das Mutterschiff sinkt über HAVEN, schießt auf die Werft (2,6 s) und zerbricht sie (3,0 s). Drei Staffeln greifen die Kuppel an, je ein Einschlag, die Flügelmänner drehen ab | Herzschlag, Booms |
| 50–60 | Squadron | Der Anführer steigt auf und bremst exakt auf den Hit bei 52 s. Der Flügel kommt aus vier Richtungen in Formation. Bei 57 s startet die Formation gestaffelt durch | Riser, Hit, Schlussakkord |

Durchgehende Übergänge ohne Schnitt: Establish → Reveal → Impact sowie Exodus → HAVEN. Kamera, Schiffe und ihr Bewegungszustand werden dabei übernommen. Alle anderen Wechsel sind bewusste Schnitte durch Schwarz.

## Behobene Fehler

- **Schwarzes Bild im Build:** Spur und Clip lagen in einer gemeinsamen Datei, Unity braucht für serialisierte Typen je eine eigene Datei mit dem Klassennamen. Ist die Timeline kaputt, erscheint jetzt eine Fehlermeldung statt eines stillen Schwarzbilds.
- **Leerlauf am Anfang entfernt:** 0,4 s Vorlauf und 1,8 s Einblendung fallen weg, das erste Schiff ist ab ca. 0,4 s zu sehen.
- **Kamerasprung zwischen Reveal und Impact:** Start- und Endwerte waren unterschiedlich.
- **Positionssprünge der Jäger:**
  - Ursache 1: Die Orbit-Zeitbasis wechselte beim Shotwechsel.
  - Ursache 2: Jäger, die noch im Anflug waren, wurden auf ihre Station gesetzt. Jetzt fliegen sie den Anflug zu Ende.
- **Pose-Sprung von Exodus zu HAVEN:** Asteroid, Kamera, Brocken und Sonne werden jetzt übernommen.
- **Klumpen am Asteroiden:** Statt eines gemeinsamen Ziels hat jede Arche eine eigene Bucht und eine eigene Ankunftszeit.
- **Einzelnes Ausblenden beim Zoom:** Statt Objekte einzeln durchsichtig zu machen, fährt die Kamera jetzt echt zu, danach folgt eine gemeinsame Überblendung.
- **Kleine Sprünge der Staffel:** Die Schwebe-Drift blendet um Ankunft und Start herum ein und aus.

## Tests

- **Autotest:** `-autotest-story` spielt Profil → Story → Training → Fleet-Ops-Tour → ersten Einsatz.
  - Er nimmt alle 0,75 s ein Bild auf.
  - Er prüft jeden Frame auf Kamera- und Schiffssprünge (`[CINE]`-Log, Zähler `continuity errors`). Bei bewussten Schnitten durch Schwarz setzt sich die Prüfung zurück.
- **Letzte Läufe:** 0 Kontinuitätsfehler, 0 Exceptions. Der Übergang ins Gameplay hat funktioniert.
