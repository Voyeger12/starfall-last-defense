# STARFALL – LAST DEFENSE

2D-Arcade-Space-Shooter (Unity 6000.6.2f1, URP 2D) mit Roguelite-Elementen.
Du verteidigst die letzte Menschenkolonie auf einem schwebenden Asteroiden gegen eine Invasionsflotte.

## Lokal starten

Das Repository in Unity Hub als Projekt hinzufügen und mit Unity **6000.6.2f1** öffnen. Nach dem Import die Szene [`Assets/_Starfall/Scenes/Starfall.unity`](Assets/_Starfall/Scenes/Starfall.unity) öffnen und im Editor **Play** drücken. Für eine eigenständige Windows-Anwendung siehe [Build](#build).

## Der Twist: das AEGIS-Gitter

Über der Kolonie wölbt sich eine Schildkuppel aus 10 Segmenten.

- Jeder Schuss, dem du ausweichst, trifft das Gitter. Ein Segment verliert Energie und bricht irgendwann.
- Durch ein gebrochenes Segment fällt das Feuer auf die **Stadt** (zweite Lebensleiste). Bei 0 % ist das Spiel verloren.
- Segmente laden sich wieder auf, wenn sie kurz nicht getroffen werden. Mit dem eigenen Schiff ein Loch abzudecken lohnt sich also.
- Jeder absorbierte Treffer lädt den **AEGIS-SURGE**. Ist er voll, feuern alle intakten Segmente vernichtende Lanzen nach oben und löschen gegnerisches Feuer.
  → Ausweichen oder die Stadt schützen? Ein intaktes Gitter ist zugleich deine stärkste Waffe.
- Kamikaze-Drohnen, Asteroiden und die Boss-Strahlen schlagen ebenfalls ins Gitter ein.

## Features

- **Spieler:** Schiff mit präziser Steuerung, Bank- und Rollanimation, Dash mit Unverwundbarkeit und Nachbildern. „Perfektes Ausweichen“ (Geschoss knapp per Dash verfehlt) gibt Bonuspunkte und eine kurze Zeitlupe.
- **Waffen und Power-ups:** Pulskanone, Streuschuss (3 Stufen), Laserstrahl, Plasma-Overdrive, Energieschild, Hüllenreparatur, Novabombe, Gitterzelle.
- **Gegner:** Spähdrohne (leicht, weicht aus), Angriffsjäger (Strafing, Flanken- und Zangenangriffe), Panzerzerstörer (gepanzert; Fächerschuss und Mörsergranaten), Kamikaze-Drohne (gerade, Zickzack oder Finte), **Warden** (Unterstützer: legt Schilde auf Verbündete), Elite-Abfangjäger (Musterwechsel, zweiter Schildschub). Ab Welle 6 erscheinen **Veteranen** mit eigener Optik, Schild und schnelleren Angriffen. Jeder Typ hat mehrere Silhouetten (`Tools/generate_variants.py`).
- **Wellen:** 10 gestaltete Wellen, danach endlose Wellen aus Squad-Vorlagen (Schwarmflut, Schildwall, Flankenangriff, Belagerungslinie, Blitz, Chaos), nie zweimal dieselbe Vorlage hintereinander. Gegner werden jede Welle zäher (zentral in `Data/CombatTuning.asset`). Alle 5 Wellen kommt ein Boss.
- **Bosse (rotieren, je 3 Phasen, eigene Grafik pro Boss, Phase und MK-Stufe):** **HARBINGER** (Panzer bricht, Kern nimmt doppelten Schaden; Phase 3 Kernüberlastung), **MATRIARCH** (unverwundbar, solange Schildgeneratoren leben; Minenfelder, Geschossvorhänge mit Lücken, Eskorten), **EXECUTOR** (angekündigte Lanzen, danach offene Abluft = doppelter Schaden; Phase 3: fegende Lanze, nur mit Dash zu überstehen). Angriffsreihenfolge aus gemischten Beuteln, keine feste Rotation.
- **Kolonie-Entwicklung:** Die Stadt wächst mit. Nach jedem Boss steigt die Kolonie eine Stufe auf: +15 maximale Integrität (sofort aufgefüllt) und 2 Perkpunkte. Die Punkte gibst du im Tab **KOLONIE** des Nachschubdepots aus. Der Perkbaum hat drei Spezialisierungen mit Basis → Ausbau → Schlüsselperk (der Schlüsselperk braucht 3 Punkte im Zweig):

  | Zweig | Basis | Ausbau | Schlüsselperk |
  |---|---|---|---|
  | Bollwerk | Kuppelpanzerung (+1 Schild/Segment) | Schnellladung (+40 % Ladetempo) | Phalanx (−30 % Stadtschaden) |
  | Arsenal | Flakbatterien (Stadt schießt selbst) | Surge-Verstärker (+50 % Schaden, breiter) | Vergeltung (12 Suchraketen pro Surge) |
  | Logistik | Reparaturdrohnen (Stadt heilt sich) | Nachschubabwurf (Power-ups pro Welle) | Handelsposten (+30 % Credits) |

- **Roguelite-Karten:** Nach jeder Welle 1 von 3 Karten in vier Kategorien (Waffe, Kampf, Risiko, Verteidigung), die die Spielweise verändern: Querschläger, Lichtbogen-Emitter, Wuchtgeschosse, Momentum, Vollstrecker, Nachbrenner, Glaskanone, Kopfgeldvertrag, Letztes Gefecht, Surge-Kopplung u. a. Angebote mischen Kategorien, Synergien werden auf der Karte angezeigt.
- **Hangar (Meta-Progression):** Credits pro Run, 5 permanente Upgrades und 4 Schwierigkeitsgrade (Albtraum wird durch einen Boss-Sieg auf Veteran freigeschaltet).
- **Flotte:** 7 Schiffe in 3 Klassen. Jedes hat eine eigene Silhouette, eigene Bordwaffe und eigene Trefferfläche (größere Schiffe sind leichter zu treffen).

  | Klasse | Schiff | Bordwaffe | Besonderheit |
  |---|---|---|---|
  | Jäger | AEGIS-7 | Zwillings-Puls | ausgewogen (Start) |
  | Jäger | VALKYRIE | Nadel-Schnellfeuer | sehr schnell, 2 Hülle |
  | Jäger | WRAITH | Railgun (durchschlägt 2 Ziele) | Dash alle 0,6 s |
  | Frachter | BASTION | Zwillings-Puls, schwer | Startschild, Frachtraum |
  | Frachter | KODIAK | Dreifach-Kanone | 5 Hülle, großer Sammelradius, lange Power-ups |
  | Schlachtschiff | TITAN | Schwere Granaten (Flächenschaden) | 5 Hülle, langsam |
  | Schlachtschiff | LEVIATHAN | Breitseite + eingebaute Suchraketen | 6 Hülle, sehr langsam |
  - Nach „Spiel starten“ erscheint der Hangar als **Startvorbereitung**.
  - Nach jedem Boss öffnet sich das **Nachschubdepot**. Die bis dahin verdienten Credits sind dann gutgeschrieben, Käufe wirken sofort.
- **Punkte:** Kombo-Kette mit Multiplikator bis x8, Wellen- und Perfekt-Boni, Extraleben, Top-10-Bestenliste mit Rufzeichen-Eingabe.
- **Präsentation:** Eigene prozedural erzeugte Grafiken, Parallax-Sternenfeld mit Nebel, Planeten und Kometen, Partikel-Explosionen, Bloom, Chromatische Aberration, Hit-Stop, Bildschirmwackeln. Dazu synthetisierte Soundeffekte und 3 Musikstücke (Menü, Kampf, Boss).

## Intro beim Start

Ablauf: Unity-Splash ("Made with Unity", Unity-Einstellung im Builder) → Studio-Karte **STARFALL TEAM** (Emblem mit Lichtstreif, "präsentiert", © 2026) → **Warnung zur Lichtempfindlichkeit / Epilepsie** → Titelkarte STARFALL über der Szene → Hauptmenü.
- Jede Taste, jeder Klick oder jede Gamepad-Taste überspringt die aktuelle Karte. Die Warnung bleibt beim allerersten Start mindestens 3 s stehen, danach 1 s (läuft nach 9 s automatisch weiter).
- Grafiken: `python Tools/generate_intro_art.py` (Emblem, Warnsymbol, Lichtstreif nach `Art/Menu`). Code: `UI/IntroSequence.cs`, Start in `GameManager.BootRoutine`.
- Der Autotest überspringt das Intro. Mit `-autotest-intro` filmt er jede Karte.

## Neues Spiel: Story, Training, erster Einsatz

- **Story (`UI/StoryIntro.cs`):** Nach dem Anlegen eines Profils läuft eine animierte Story in 6 Szenen mit Kinobalken und getipptem Text: die Kryth überfallen die Erde → die Erde brennt, die Flüchtlings-Archen fliehen → Versteck im Asteroiden Vesta → **HAVEN**, die letzte Stadt der Menschheit unter der AEGIS-Kuppel (Sektor 7) → die Kryth finden HAVEN → du fliegst in der **Staffel Starfall**, dem letzten Abfangverband.
  - Eigene Story-Grafiken: `python Tools/generate_story_art.py` (Erde, brennende Erde, Vesta) und `python Tools/generate_story_ships.py` (Kryth-Jäger, Mutterschiff, Archen, Triebwerksspur, Nebel, Vignette).
  - Leertaste, Enter oder Klick vervollständigt den Text bzw. springt weiter. Esc oder der Button „Überspringen“ beendet die Story.
- **Trainingsfrage:** danach „Training starten“ oder „Überspringen – Einsatz starten“.
- **Trainingssimulation (`Gameplay/TrainingMission.cs`):** 7 geführte Schritte (Flug, Waffen, Dash, Kuppel schützen, Surge, Power-up, Upgrade-Karte), mit Zielanzeige und SIMULATION-Rahmen. Treffer kosten keine Hülle, die Stadt nimmt keinen Schaden. Im Pausemenü gibt es „Training überspringen“. Danach startet der echte erste Einsatz.
- **Fleet-Ops-Tour:** Nach abgeschlossener Simulation öffnet sich Fleet Ops mit einem Coach-Panel. Es erklärt nacheinander Hangar, Versorgungsdepot, Prototypen und Kolonie (der Tab ist dabei nur markiert, weil er erst im Depot existiert). Der letzte Schritt startet den ersten Einsatz. Esc beendet die Tour.
- Das Training lässt sich über das Pilotenprofil (Spielstände) jederzeit erneut fliegen.
- Technik der Story, Shotliste und Tests: [docs/CINEMATIC.md](docs/CINEMATIC.md).
- Autotest: `-autotest-story` spielt Profil → Story → Training → ersten Einsatz durch.

## Kampagne (Akte)

- **SPIEL STARTEN** öffnet die Kampagnenübersicht: nächster Akt, Schauplatz, Punktestand, Kolonie-Stufe und behaltene Karten. Dort gibt es „Starten/Weiter“ und „Neue Kampagne“ (zweimal drücken zum Bestätigen). Der **ENDLOS-MODUS** ist gesperrt, bis die Kampagne gewonnen ist.
- **Akte** (`Core/Campaign.cs`): je 18 Wellen, ein Zwischenboss in der Mitte (Welle 9) und ein Aktboss am Ende.
  - Akt 1 „Erstkontakt“: Einführungswellen, Harbinger, Matriarch.
  - Akt 2 „Der Gürtel“: Meteorstürme und Minenleger, Hive Queen, Executor.
  - Akt 3 „Gegenschlag“ (Ceres-Vorposten, Eiswelt): Scharfschützen, Matriarch MK II, Siegebreaker.
  - Akt 4 „Belagerung“ (HAVEN unter Belagerung, rote Nebel, brennende Erde am Horizont): Drohnenträger, Executor MK II, Hive Queen MK II.
  - Akt 5 „Starfall“ (das Mutterschiff hängt über der Schlacht): Kuppelbrecher, Siegebreaker MK II und das **Finale gegen das Mutterschiff**.
- **Finale** (`Enemies/Boss.Mothership.cs`, Grafik `Tools/generate_mothership_boss.py`): ein eigener Bosstyp in drei Stufen. Die Bossleiste zeigt den ganzen Kampf, ein Drittel pro Stufe.
  1. **Schild:** Vier Schildgeneratoren an den Flanken speisen eine Barriere über dem ganzen Rumpf.
  2. **Hangars:** Der Rumpf ist gepanzert. Drei Hangartore schleusen alle 4 s Jäger aus und müssen zerstört werden.
  3. **Reaktor:** Die Kuppel ist aufgerissen. Dank der Datenkerne aus Akt 4 öffnet sich der Reaktor im Takt: 5,5 s offen bei doppeltem Schaden, 6,5 s geschlossen bei nur einem Viertel.
  - Eigene Funksprüche zu jeder Stufe.
- **Ende** (`UI/EndingSequence.cs`, Musik `Tools/generate_ending_audio.py`): vier Szenen aus der Story-Grafik:
  - Das Mutterschiff zerbricht.
  - Die Kryth-Flotte flieht an der brennenden Erde vorbei.
  - HAVEN mit Feuerwerk.
  - Die Erde wird langsam wieder blau, eine Arche nimmt Kurs.
  - Danach rollen die Credits. Eine Taste überspringt eine Szene, gedrückt halten spult die Credits vor, Esc beendet sie.
- **Sieg:** Die Kampagne wird als gewonnen gespeichert (`CampaignSave.won`), und der Endlos-Modus wird freigeschaltet (`MetaData.endlessUnlocked`). Der Sieg-Bildschirm zeigt die Werte, mit Rufzeichen für die Bestenliste. Dort steht der Lauf als „SIEG“ in Grün. Der erste Knopf führt in den Endlos-Modus.
- **Endlos-Modus** (`Core/Endless.cs`): ein Roguelite-Lauf ohne Speichern, freigeschaltet durch den Sieg.
  - Alle Wellen sind zufällig erzeugt. Die Spezialisten der Akte (Minenleger, Scharfschützen, Träger, Kuppelbrecher) kommen früh dazu, alle fünf Wellen ein weiterer Typ.
  - Jede 5. Welle ist ein Boss zufälligen Typs, nie zweimal derselbe hintereinander. Alle vier Bosse steigt die Stufe (MK II, MK III …). Ab dem 6. Boss kann das Mutterschiff zurückkehren.
  - Alle 10 Wellen kommt eine Regel aus dem Tagesregel-Pool dauerhaft dazu, und der Schauplatz wechselt. Zum Pool gehören nur Regeln, die mitten im Lauf greifen.
  - Nach den Wellen 7, 17, 27 … folgt eine kurze Außenmission, eine der fünf aus der Kampagne. Geht die Arche verloren, endet nur die Mission: Es gibt keine Belohnung, und ein Reserveschiff geht verloren.
  - In der Bestenliste steht der Lauf als „ENDLOS“ in Pink. Im Pause-Menü stehen die aktiven Regeln.
- **Bestenliste:** eine eigene Top 10 für jeden Modus: Kampagne, Endlos und Täglich. Umschalten mit „LISTE“ ◀ ▶. Ältere Läufe und die Start-Rivalen stehen in der Endlos-Liste.
- **Sieg-Bildschirm:** zählt Wellen, Gegner, Bosse, Kette und Trefferquote über die ganze Kampagne.
  - Der tägliche Lauf bleibt wie bisher.
  - Jeder Akt hat einen eigenen Hintergrund (`BackgroundController.SetTheme`): Farben von Nebel und Sternen und ein Wahrzeichen (Ceres, brennende Erde, Mutterschiff).
  - Siehe [docs/CAMPAIGN.md](docs/CAMPAIGN.md).
- **Schwierigkeit:** Die Wellennummer läuft über die Akte weiter, die Gegner skalieren aber nach einer „Bedrohungswelle“. Die Akte starten bei Bedrohung 1, 9, 16, 22 und 27, also in kleiner werdenden Schritten, weil man nur wenige Karten mitnimmt.
- **Neue Gegner** (`Tools/generate_act_enemies.py`). Sie kommen ab ihrem Akt in die generierten Wellen, der neueste Typ eines Akts am häufigsten:
  - **Minenleger** (ab Akt 2): wirft paarweise Minen ab.
  - **Scharfschütze** (ab Akt 3): kündigt seinen schnellen Schuss mit einer roten Linie an.
  - **Drohnenträger** (ab Akt 4): setzt Drohnen ab.
  - **Kuppelbrecher** (Akt 5): stürzt auf das schwächste Kuppelsegment, die orange Linie zeigt das Ziel, und trifft mit 2,2-facher Wucht.
- **Extraleben über Punkte**, pro Akt (bzw. pro Run): Kadett bis zu 3, Pilot höchstens 1 und das erst spät, Veteran und Albtraum keine. Dort zählen nur die Reserveschiffe, mit denen man startet. Reserveschiffe aus Hangar und Depot, „Zweite Chance“ und der Phönix-Prototyp bleiben unberührt.
- **Nachschub-Stopps:** Nach Welle 5 und 14 jedes Akts öffnet das Depot mit Kolonie-Aufstieg, ohne Boss. Mit den zwei Bossen wächst die Kolonie dadurch etwa alle 4–5 Wellen, so oft wie im klassischen Spiel.
- **Aktende:** Die Kolonie steigt auf, Credits werden ausgezahlt. Man wählt bis zu 2 Karten, die man für die Kampagne behält (aus allen Karten, die in diesem Akt dazukamen). Dann wird gespeichert, und es geht weiter in den Hangar zum nächsten Akt oder ins Hauptmenü.
- **Speichern** (`MetaData.campaign`, pro Profil): zu Beginn jedes Akts mit Punktestand, behaltenen Karten und Kolonie (Stufe, Perks, offene Punkte).
  - Beim Tod heißt der Knopf „AKT WIEDERHOLEN“, der Akt startet vom gespeicherten Stand neu.
  - Prototypen wählt man bei jedem Aktstart neu.
- **Bestenliste:** Kampagnenläufe tragen in der Spalte MODUS „AKT n“ in Cyan.
- **Außenmissionen** (`Gameplay/AwayMission.cs`, Ablauf in `WaveDirector.AwayMission`): Jeder Akt hat eine Mission mit 4–5 Wellen und eigenen Gegner-Zusammenstellungen: viele Jäger und Sturzflieger, wenige schwere Schiffe.
  - Akt 1 nach Welle 12: „Wrack der Werft“. Die letzte Arche muss durch das Trümmerfeld begleitet werden.
  - Akt 2 nach Welle 14: „Das Funkfeuer“. Das Kryth-Relais muss zerstört werden.
  - Akt 3 nach Welle 12: „Hinter feindlichen Linien“ (Sabotage). Drei Schildpylonen müssen fallen, sie sind immer verwundbar und feuern selbst. Wenn die Eskorte weg ist, kämpfen die Pylonen allein weiter.
  - Akt 4 nach Welle 12: „Erdorbit“ (Bergung) vor der brennenden Erde. Pro Welle tragen 3 leuchtende Kuriere je einen Datenkern. Abgeschossen lassen sie ihn fallen, ein Magnet zieht ihn aus der Nähe an. Es kommen so lange Wellen, bis 5 Kerne geborgen sind.
  - Akt 5 nach Welle 15: „In die Hangars“ (Durchbruch). 80 s Wellen ohne Pause gegen Sturzflieger und Kuppelbrecher.
  - Die Stadt mit der Kuppel sinkt aus dem Bild, die Flughöhe öffnet sich bis zur Bildmitte. Es gibt keinen Surge, keine Flak, keine Versorgungsabwürfe und keine Karten zwischen den Wellen.
  - Die Missionen sind härter: 40 % mehr Gegnerfeuer, 20 % schnellere Schüsse, deutlich mehr Sturzflüge und Seitenangriffe, ab Welle 3 eine Elite und kurze Pausen.
  - **Eskorte:** Die Arche (150 Punkte, grüne Leiste oben) hat einen Deflektor (6 Ladungen, lädt nach 1 s ohne Treffer schnell nach).
    - Streuschüsse leeren vor allem den Deflektor. Ist er leer, kosten sie 1 Punkt.
    - Gefährlich sind Sturzflieger (10) und Trümmer (8). Jeder zweite Sturzflieger zielt auf die Arche.
    - Nach jeder Welle wird sie um 12 Punkte repariert. Fällt sie, ist der Akt verloren.
  - **Relais** (4 Wellen): Es ist geschildet, solange seine Eskorte lebt. Nach jeder abgeschlossenen Welle fällt der Schild für 11 s, nach der letzten Welle bleibt er unten. Das Relais feuert gezielte 5er-Fächer, offen schneller.
  - **Belohnung:** Punkte, Credits und ein Kartenangebot ohne gewöhnliche Karten. Danach geht es zurück zur Kuppel.
  - Grafik: `python Tools/generate_mission_art.py` (Relais und Schild). Die Arche stammt aus der Story-Grafik.
- **Funksprüche** (`Core/Radio.cs`, Panel `UI/UIManager.Radio.cs`):
  - Die Story läuft über Funk am linken Bildrand, das Spiel pausiert dabei nicht: Porträt, Name, getippter Text, ein Funk-Sound beim Öffnen.
  - Sprecher: Kommandantin Varga (HAVEN), Flügelmann Dash, Dr. Okafor (Wissenschaft), die Kryth-Stimme.
  - Auslöser: Aktbeginn, bestimmte Wellen, Zwischenboss (Ankunft und Abschuss), Aktboss, Aktende. Dazu gibt es Kampfsprüche bei kritischer Stadt und bei der letzten Hüllenstufe.
  - Eine Szene läuft nur beim ersten Mal ganz (`MetaData.radioSeen`, pro Profil). Bei Wiederholungen kommt höchstens ein einzelner Satz, Kampfsprüche kommen einmal pro Versuch.
  - Grafik: `python Tools/generate_radio_portraits.py`, Ton: `python Tools/generate_radio_audio.py`.
- **Autotest:**
  - `-autotest-campaign`: Kampagnenübersicht → Hangar → Akt → Aktabschluss → nächster Akt.
  - `-autotest-campaign-act N`: startet bei Akt N.
  - `-autotest-act-wave N`: startet bei Welle N des Akts.
  - `-autotest-city-god`: die Stadt nimmt keinen Schaden.
  - `-autotest-boss-dps N`: zusätzlicher Bossschaden pro Sekunde, um schnell zu testen, was nach einem Boss passiert.
  - `-autotest-retries N`: Ein verlorener Akt wird bis zu N-mal neu gestartet.
  - `-autotest-timescale F`: Zeitraffer für lange Balance-Läufe.
  - `-autotest-difficulty 0–3`: Schwierigkeit setzen.
  - Das Wellenprotokoll enthält Spielzeit, Stadt, Hülle, Karten, Kolonie und den Stadtschaden der letzten Welle nach Quelle (Schüsse, Einschläge, Strahlen).

## Kolonie-Perks und Schwierigkeitsgrade

- **Perk-Baum** (`Data/CityPerks.cs`, Ansicht `UI/Menus/ColonyView.cs`): 18 Perks in drei Zweigen.
  - Aufbau je Zweig: 2 Basis-Perks, 2 Fortgeschrittene (jeweils unter ihrem Basis-Perk), ein Schlüsselperk (ab 3 Rängen im Zweig) und ein Gipfelperk (braucht den Schlüsselperk).
  - **Bollwerk:** Kuppelpanzerung, Gehärtete Hülle (+25 Stadt), Schnellladung, Schnelle Neubildung, Phalanx, Aegis-Bastion (die Stadt hält einmal bei 40 %).
  - **Arsenal:** Flakbatterien, Punktverteidigung (Laser verbrennen Schüsse vor der Kuppel), Surge-Verstärker, Überladung, Vergeltung, Orbitallanze (alle 16 s ein Treffer aus dem Orbit).
  - **Logistik:** Reparaturdrohnen, Bergungstrupps (+20 % Power-ups), Nachschubabwurf, Feldlazarett (Hüllenreparatur nach Wellen), Handelsposten, Flügelunterstützung (2 Begleitdrohnen).
  - **Kosten:** Stufenpreis (1/2/3/4 Punkte) plus 1 pro bereits gekauftem Rang. Der ganze Baum kostet 78 Punkte, eine Kampagne bringt etwa 40. Man spezialisiert sich also, statt alles zu maxen.
  - Icons: `python Tools/generate_colony_art.py --new-icons`.
- **Schwierigkeitsgrade** (`Progression.Difficulties`):

| | Gegner-HP | Feuer | Tempo | Kuppelsegment | Stadtschaden | Extra |
|---|---|---|---|---|---|---|
| Kadett | ×1,1 | ×0,85 | ×1,0 | 6 | ×0,6 | weniger Veteranen |
| Pilot | ×1,3 | ×1,15 | ×1,2 | 5 | ×0,9 | |
| Veteran | ×1,75 | ×1,55 | ×1,5 | 4 | ×1,2 | Veteranen ×1,6 |
| Albtraum | ×2,3 | ×2,0 | ×1,85 | 4 | ×1,45 | Veteranen ×2,5, +1 Elite pro Welle |

  - Tempo beschleunigt Sturzflüge, Seitenangriffe, Wächter-Schilde und (zur Hälfte) die Bossmuster.
  - Ein Kuppelsegment hält jetzt 4 bis 6 Punkte. Ein Schuss kostet 0,5, ein schwerer Schuss 1, ein Einschlag 1,25. Auf Pilot hält ein Segment also 10 Schüsse, 5 schwere oder 4 Einschläge.
  - Die Stadt startet mit 130 statt 100 Integrität und bekommt +20 statt +15 pro Kolonie-Stufe.
  - Außenmissionen legen auf das Feuer der Schwierigkeit noch +25 % Feuer und +10 % Geschosstempo drauf.
  - **Nachzügler:** Bleiben von einer Welle nur noch 1–2 Gegner übrig, gehen sie nach 12 s zum Sturzflug über. Nach 30 s ziehen sie sich zurück, ohne Punkte. Keine Welle kann damit hängen bleiben.

## Spielstände (Pilotenprofile)

- **8 Profilplätze.** Jedes Profil hat eigene Credits, Schiffe, Versorgungs-Perks, Erfolge, Bestenliste, Tutorial-Fortschritt, Daily-Serie und Prototypen-Regal. Einstellungen (Grafik, Audio, Tasten, Sprache) gelten für alle Profile.
- **Erster Start:** Ohne aktives Profil zeigt das Hauptmenü **NEUER SPIELSTAND** statt Spiel starten, oben rechts steht „Kein Spielstand“. Start, Daily und Hangar führen zuerst zur Profilauswahl. Ein freier Platz fragt nach dem Pilotennamen (bis 12 Zeichen, Eingabe über das OS-Tastaturlayout). Ohne Profil wird nichts gespeichert.
- **Wechseln:** Hauptmenü → **SPIELSTÄNDE**. Ein belegter Platz bietet „Mit diesem Piloten spielen“, „Umbenennen“ und „Profil löschen“ (zweimal drücken). Das zuletzt gewählte Profil wird beim nächsten Start automatisch geladen.
- Der Profilname wird als Rufzeichen für die Bestenliste vorgeschlagen.
- **Migration:** Ein Spielstand aus älteren Versionen landet in Platz 1 („PILOT“). Beim ersten Start muss man trotzdem ein Profil wählen.
- Code: `Core/SaveSystem.cs` (Profile), `UI/UIManager.Profiles.cs` (Oberfläche).

## Fleet Ops: Hangar, Versorgung und Prototypen

Hangar, Nachschubdepot und Versuchslabor sind als gemeinsamer Bereich „Fleet Ops“ gestaltet. Sie teilen sich eine Kopfleiste mit den Tabs **HANGAR | VERSORGUNG | PROTOTYPEN | KOLONIE** (umschalten mit Q/E oder Tab) und dem Credit-Chip.

- **Hangar („Dock 07 · Aegis-Startbucht“):** Illustrierte Orbital-Startbucht. Das gewählte Schiff schwebt mit Holo-Ring, Scanlinie und Lichtkegel über der Startplattform.
  - **Flotte (links):** die drei Schiffe als Kacheln.
  - **Technische Daten (rechts):** animierte Segment-Balken. Grün und rot zeigen die Unterschiede zum aktiven Schiff.
  - **Unten:** die Einsatzstufe als 4-teiliger Regler und die kontextabhängige Aktion „Starten“ oder „Freischalten“.
- **Versorgung („Logistik-Terminal · Depot 07“):** Ein Lager mit Regalen und Frachtkisten. Die 5 permanenten Upgrades sind Versorgungsmodule mit eigenem Icon, Stufen-LEDs, Kostenetikett und Zustand (bezahlbar, zu teuer, max).
  - **Anforderungs-Terminal:** zeigt die Wirkung „aktuell → nach Kauf“, Kosten, Guthaben und Kontostand danach.
  - **Feedback:** Ein Kauf zeigt den Stempel „ANGEFORDERT“, leuchtende LEDs und Funken. Fehlende Credits lassen Karte und Credit-Chip wackeln und rot aufblinken.
- **Prototypen („Versuchslabor · Module für einen Run“):** Die Versorgung ist das dauerhafte Fundament. Prototypen sind die Rogue-lite-Würze und gelten **nur für den nächsten Run**.
  - **Regal:** 4 Angebote aus 20 Prototypen, gewichtet nach Seltenheit (gewöhnlich 300, selten 550, episch 850 Credits).
  - **Kaufen:** legt den Prototyp in die Ausrüstung für den nächsten Run (3 Plätze). Zurückgeben vor dem Start erstattet den vollen Preis.
  - **Reservieren** (Klick oder R / Gamepad Y): Ein Angebot bleibt beim nächsten Warenwechsel im Regal.
  - **Neu würfeln:** kostet 60 Credits, +40 pro weiterem Wurf in derselben Rotation. Das reservierte Angebot bleibt stehen.
  - Beim Start eines Runs werden die Prototypen verbraucht, und das Regal rotiert. Tägliche Herausforderungen ignorieren Prototypen (die Ausrüstung bleibt für den nächsten normalen Run liegen). Im Depot mitten im Run ist der Tab gesperrt.
  - Logik: `Core/Prototypes.cs`, Oberfläche: `UI/Menus/PrototypeView.cs`, Effekte: `Gameplay/RunEffects.cs`.
- **Mitten im Run (Depot nach jedem Boss):** Der Hangar-Tab ist gesperrt. Ein Lagebericht zeigt Stadt, Gitter und Schiffe, Käufe wirken sofort, unten steht „Weiter zum Einsatz“.
- **Bedienung:** Maus und Tastatur/Gamepad vollständig. Die Menüs selbst zeigen keine Tastenhinweise. Die komplette Belegung (frei belegbare Spieltasten sowie feste Menü- und Gamepad-Tasten) steht unter **Einstellungen → Steuerung**.
- **Reduzierte Bewegung:** Unter Barrierefreiheit einstellbar. „Auto“ übernimmt die Windows-Einstellung „Animationen anzeigen“.
- **Kolonie (nur im Depot):** Kommandozentrale mit Koloniestufe, Stadtintegrität, Perkpunkten und dem Perkbaum. Hat sie Punkte offen, öffnet das Depot direkt auf diesem Tab, und ein Badge zeigt die Anzahl.
- **Grafiken:** Alle Menügrafiken (Hintergründe, Rahmen, Icons) erzeugt `python Tools/generate_menu_art.py` nach `Assets/_Starfall/Art/Menu/`. Der Code liegt in `Assets/_Starfall/Scripts/UI/Menus/`: `MenuKit` (Designsystem), `OpsScreen` (Rahmen), `HangarView` und `SupplyView`.

## Steuerung (frei belegbar)

| Aktion | Tastatur | Gamepad |
|---|---|---|
| Bewegen | A / D oder Pfeiltasten | Linker Stick / Steuerkreuz |
| Hoch / runter (Flugkorridor über der Kuppel) | W / S oder Pfeiltasten | Linker Stick / Steuerkreuz |
| Feuern (halten) | Leertaste | A / rechter Trigger |
| Dash | Shift | B / Schultertasten |
| AEGIS-Surge | E | Y / linker Trigger |
| Pause | Esc (oder P) | Start |
| Menü | W/S/Pfeile, Enter/Leertaste, Esc zurück | Steuerkreuz, A, B |

## Einstellungen

- **Audio:** Gesamt, Musik, Effekte
- **Grafik:** Anzeigemodus (rahmenlos/Vollbild/Fenster), Auflösung, VSync, FPS-Limit, Qualität
- **Steuerung:** alle Tasten neu belegbar, Standard wiederherstellen
- **Barrierefreiheit:** Spieltempo (100–70 %), Kontrast-Geschosse, Dauerfeuer, Bildschirmwackeln, Bildblitze
- **Sprache:** Deutsch / Englisch (wird beim ersten Start aus der Systemsprache erkannt)

## Build

- Für den Windows-x64-Build wird Windows Build Support im Unity Editor benötigt. Die erzeugte Anwendung liegt unter `Builds/Windows/StarfallLastDefense.exe`. Der Ordner `Builds/` wird von Git ignoriert.
- Reproduzierbar neu bauen (Assets, Prefabs, Szene, Player-Settings und Build):
  ```
  Unity.exe -batchmode -projectPath . -executeMethod Starfall.EditorTools.StarfallBuilder.SetupAndBuild -quit
  ```
  Den Befehl im Projektordner mit dem Pfad zur installierten `Unity.exe` ausführen. Im Editor stehen **Starfall → 1. Setup Project (assets, prefabs, scene)** und **Starfall → 2. Build Windows (x64)** zur Verfügung.
- Grafiken und Sounds neu erzeugen: `python Tools/generate_art.py`, `generate_fleet_art.py`, `generate_dome_art.py`, `generate_menu_art.py`, `generate_colony_art.py` und `generate_audio.py` (benötigt numpy, scipy, Pillow).

## Projektstruktur

```
Assets/_Starfall/
  Art/        prozedural erzeugte Sprites, Partikel, Hintergründe, UI
  Audio/      synthetisierte SFX und Musik
  Data/       ScriptableObjects: GameDatabase, WaveSet, Gegnerdefinitionen, Post-Processing
  Prefabs/    PlayerShip, Enemy, Boss, Projectile, PowerUp
  Scenes/     Starfall.unity (Startszene)
  Scripts/    Core, Data, Gameplay, Enemies, FX, Audio, UI, Testing, Editor
Tools/        Python-Generatoren für Grafik und Audio
```

## Automatischer Spieltest

`StarfallLastDefense.exe -autotest [-autotest-god] [-autotest-wave N] [-autotest-duration S] [-autotest-passive S] [-autotest-shots DIR]`

Ein KI-Pilot spielt das Spiel: Menüs, Hangar, Pause, Wellen, Upgrade-Karten, Depot, Surge, Boss, Game Over, Neustart. Er erstellt dabei Screenshots und protokolliert die Performance.
Achtung: Der Test schreibt echte Spielstände in die Registry. Ohne vorhandenes Profil legt er Platz 8 („AUTOTEST“) an.

## Content-Update

- **Tutorial-Hinweise:** kontextabhängig, jeder Hinweis erscheint einmal (Steuerung, Kuppel, Dash, Surge, Power-ups, Karten, Boss, Kuppelbruch, Warden, Veteranen, Kolonie). Abschaltbar unter Barrierefreiheit. Beim Wiedereinschalten erscheinen alle Hinweise erneut.
- **Schadenszahlen:** optional (Barrierefreiheit, standardmäßig aus). Treffer auf dasselbe Ziel werden kurz zusammengefasst, Krit in Bernstein, Schildtreffer in Flieder.
- **Erfolge (21):** Toast im Spiel und eigene Übersicht im Hauptmenü. 10 Karten werden über Erfolge freigeschaltet. Bisheriger Fortschritt wird rückwirkend angerechnet. Die Kennungen sind stabil und für Steam-Achievements vorbereitet (`Core/Achievements.cs`).
- **Tägliche Herausforderung:** Pro Tag sind Schiff und 1 bis 3 Regeln festgelegt, ebenso die Kartenangebote und Wellenvorlagen. Alles wird aus dem Datum berechnet, also bekommen alle am selben Tag denselben Run (`Core/DailyChallenge.cs`).
  - **18 Regeln:**
    - **Herausforderungen:** Veteranenwelle, Glaskuppel, Kopfgeldjagd, Overdrive, Schwarm, Gepanzert, Glückssterne, Glaskanone, Hochgeschwindigkeit, Festes Deck, Elitejagd, Meteorsturm, Zerbrechliche Stadt
    - **Hilfen:** Vorsprung, Zweite Luft, Eisenrumpf
    - **Spezialregeln (höchstens eine pro Tag):** **Boss-Rush** (jede zweite Welle ein Boss) und **Prototypen-Probe** (zwei Prototypen des Tages sind eingebaut)
  - **Balance:** Jede Regel hat Schwierigkeitspunkte, Hilfen zählen negativ. Ein Tag liegt immer zwischen +1 und +4, ist also nie leichter als ein normaler Run.
    - Unverträgliche Regeln schließen sich aus, zum Beispiel Glaskuppel und Zerbrechliche Stadt oder Boss-Rush und Elitejagd.
    - Harte Dreier-Tage enthalten immer eine Hilfe.
    - Verteilung über ein Jahr: rund 30 % der Tage mit einer Regel, 45 % mit zwei, 25 % mit drei.
  - Hangar-Perks sind aus. Es gibt einen Tagesbestwert und eine Tagesserie.
  - In der Bestenliste steht bei Daily-Runs **TÄGLICH** und das Datum statt des Schwierigkeitsgrads.
  - Autotest: `-autotest-daily -autotest-daily-offset N` spielt den Tag in N Tagen, `-autotest-daily-dump` listet ein Jahr Regelsätze.
- **Sichtbare Kolonie:** Jeder gebaute Perk erscheint als Gebäude in der Stadt, zum Beispiel Flaktürme, Ladepylone, Bastionsmauern, Surge-Spulen, Raketensilos, ein Drohnenhangar mit fliegenden Drohnen, Nachschubwerfer, Handelsturm und Kuppel-Emitter (`Gameplay/ColonyStructures.cs`).
- **Schiffskarten:** jedes Schiff hat eine exklusive Karte (Zwillingskopplung, Nadelsturm, Phasenschiene, Bollwerkfeld, Streugranaten, Splittergranaten, Breitseitensalve).
- **20 neue Karten (zweite Welle):** Mechaniken statt reiner Zahlen. Viele sind als Synergiepaare angelegt, damit späte Builds richtig eskalieren können:
  - **Waffe:** Gravitationssenke, Splitter, Kettendetonation, Schweres Projektil, Wärmesucher, Kryo-Geschosse
  - **Kampf:** Orbitalklingen, Zeitdehnung, Vergeltung, Combo-Nova, Phantomsprung (Köder lenkt gezieltes Feuer ab), Kinetischer Dash
  - **Risiko:** Berserker-Kern, Todessehnsucht (Streifschüsse ohne Dash), Blutpakt, Überlastreaktor
  - **Verteidigung:** Kuppelbatterien, Wachgeschütz, Phasenschild, Traktorverbindung
  - Beispiele für Synergien: Splitter + Querschläger + Wärmesucher, Phantomsprung + Kinetischer Dash + Orbitalklingen, Zeitdehnung + Todessehnsucht, Berserker-Kern + Überlastreaktor + Blutpakt.
- **20 Prototypen:** Zweite Chance, Bergungsvertrag (4 Karten zur Wahl), Black Box, Glücksbringer, Eskortflügel, Jäger-KI, Kopfgeldtafel, Überladener Surge, Phönix-Protokoll, Chrono-Kern, Magnetrumpf, Kriegsgewinnler, Mysteriöse Kiste, Waffenkit, Plünderer, Kuppel-Minenfeld, Orbitalschlag, Combo-Bank, Erbstück, Naniten-Rumpf.
- **Zwei neue Bosse:** **SIEGEBREAKER** (Belagerungsbomben abschießen, Bohrstrahl mit dem eigenen Schiff blocken, dann überhitzt er) und **HIVE QUEEN** (Brutsäcke spawnen Drohnen; jeder zerstörte Sack kostet sie 12 %). Damit rotieren 5 Bosse, jeder mit eigener Grafik in MK I und MK II.

## Kampfsystem & Balancing

Details, Analyse und offene Balancing-Punkte: [docs/COMBAT_OVERHAUL.md](docs/COMBAT_OVERHAUL.md).

- **Rollen der Fortschrittssysteme:** Hangar = Schiff (Schiffe, Rumpfpanzerung, Startarsenal, Neuwurf-Modul, Reserveschiff, Credit-Booster). Kolonie = Stadt und Kuppel (nach jedem Boss). Karten = taktische Entscheidungen im Run.
- **Schadensmodell:** Schild (regeneriert) → Panzerung (flacher Abzug pro Treffer) → Hülle. Werte in `Data/CombatTuning.asset`.
- **Kuppel:** Jedes Segment hat eine eigene Fläche. Intakt teal, beschädigt amber, kritisch rot und instabil, durchbrochen weg (nur glühende Bruchkanten), Wiederaufbau wächst von den Rändern zur Mitte. Im HUD zeigt eine Segmentleiste den Zustand.
- **Telemetrie:** Der Autotest schreibt pro Welle `[BALANCE]`-Zeilen (Zeit bis zur Zerstörung, Treffer, One-Shot-Quote) und eine theoretische Treffer-Tabelle. Mit `-autotest-build GlassCannon,Momentum,...` lassen sich Kartenkombinationen prüfen, mit `-autotest-proto Minefield,OrbitalStrike,...` Prototypen.

## Art Direction

Alle Farben, Schriften und Flächenregeln stehen zentral in `Assets/_Starfall/Scripts/UI/Theme.cs`.

- **Palette:** Bg #0B1220, Bg2 #111D2B, Surface #1B3044, Text #E7EEF5, TextDim #93AABD, Accent #47C9DA (Interaktion/Spieler), Accent2 #E5A74F (Werte/Credits). Rot steht für Gefahr, Grün für Erfolg, Magenta nur für Gegner.
- **Leuchten:** Nur Dinge mit Bedeutung leuchten: Projektile, Triebwerke, Explosionen, der fokussierte Button und die Hauptaktion. Container haben keine Neonrahmen.
- **Fokus:** Den fokussierten Button erkennt man an einer helleren Fläche und einem Akzentbalken, nicht an einem pulsierenden Glühen. Die Hauptaktion ist immer gefüllt.
- **Typografie:** Eine einzige Schriftfamilie. Bold für Headlines, SemiBold für Labels, Regular für Fließtext. Kein Faux-Bold. Laufweite nur für kleine Überschriften und über schmale Leerzeichen.
- **Formen:** Buttons, Tabs, Karten und Panels nutzen dieselbe Fase (oben rechts, unten links abgeschnitten). Es gibt keine schrägen Parallelogramme.
- **Symbole:** Eine Icon-Familie für Upgrade-Karten, Versorgung und Kolonie (`Tools/generate_icons.py`). Die Icons sind zweitönig in Weiß gezeichnet, die UI färbt sie ein. Seltenheit: Gewöhnlich ist Stahlgrau, Selten ist Teal, Episch ist Bernstein.
- **Stadt:** `Tools/generate_city_art.py` erzeugt die Skyline mit zwei Tiefenebenen, dem AEGIS-Turm, Zwillingstürmen mit Brücke, Landeplattform und Industrie an den Asteroidenflanken.
- **Fleet Ops:** Hangar und Versorgung liegen in derselben dunklen Bucht mit Panoramafenster auf die Kolonie (`Tools/generate_bay_art.py`). Die Tabs sind Text mit Akzent-Unterstrich, die Credits stehen wie im Hauptmenü.
- **Hintergrund:** Sterne sind geclustert, dazwischen bleiben echte Leerräume. Alle Planeten haben dasselbe Licht von oben links. Post-FX sind dezent: kein dauerhaftes Farbsaum-Flimmern, wenig Bloom und Körnung.

## Lizenzen

Alle Grafiken, Sounds und die Musik sind **eigens für dieses Projekt prozedural erzeugt** (siehe `Tools/`). Es gibt keine Fremd-Assets.
Schrift: **Saira Semi Condensed** (Regular, SemiBold, Bold) von Omnibus-Type, SIL Open Font License 1.1. Liegt unter `Assets/_Starfall/Fonts/` und wird mitgeliefert. Die Lizenz liegt daneben in `Saira-OFL.txt`.
Verwendete Unity-Pakete: URP, Input System, uGUI (Unity Companion License).

## Für einen Steam-Release noch offen

- Steamworks-Integration (Steamworks.NET oder Facepunch.Steamworks, App-ID, Achievements, Cloud-Saves) ist nicht enthalten. Dafür braucht es ein Steam-Partner-Konto.
- Store-Assets (Capsule-Art, Trailer) und ein menschlicher Balancing-Test.
