# Kampagne „Starfall“ – Design

Ziel: etwa **2 Stunden** beim ersten Durchspielen, mit Toden und Wiederholungen. Die reine Spielzeit liegt bei etwa 1,5 Stunden. Danach folgt der Endlos-Modus.

## Aufbau

- **5 Akte zu je 15–20 Minuten**, ein Akt pro Sitzung.
- Jeder Akt hat:
  - einen eigenen Schauplatz (Hintergrund, Licht, Wellenereignisse)
  - etwa 18–20 **Stadtwellen**, die HAVEN verteidigen wie bisher
  - eine **Außenmission** mit 5–6 Wellen außerhalb der Stadt
  - einen **Zwischenboss** in der Mitte und einen **Aktboss** am Ende
  - Funksprüche, die die Story erzählen
- Die Wellen werden über die Akte größer und dichter. Neue Gegnertypen kommen Akt für Akt dazu.

## Speichern und Fortschritt

- **Gespeichert wird zu Beginn jedes Akts**, pro Profil. Stand: Akt, behaltene Karten, Kolonie, Punktestand der Kampagne.
- **Beim Tod** startet der Akt neu. Credits und Meta-Fortschritt bleiben erhalten.
- **Karten:** Innerhalb eines Akts läuft alles wie bisher. Am Aktende wählt man **1–2 Karten, die man behält**. Der Rest verfällt, damit man ab Stunde 1 nicht übermächtig wird.
- **Kolonie:** Sie bleibt über die ganze Kampagne erhalten, denn die Stadt wächst mit der Geschichte. Die Stufen gibt es wie bisher nach Bossen.
- **Prototypen:** Man wählt sie bei jedem Aktstart neu, sie gelten nur für den Run.
- **Versorgungsdepot und Hangar-Perks:** Sie bleiben permanent wie bisher.
- **Bestenliste:** Ein Kampagnenlauf wird mit „KAMPAGNE“ und dem erreichten Akt markiert.

## Außenmissionen

Hier zählen nur du und dein Schiff:

- keine Kuppel und keine Stadt-Leiste, man verliert nur durch den Verlust der Leben
- volle Flughöhe statt nur des Streifens über der Kuppel
- deutlich knackiger:
  - etwa +40 % Feuerrate der Gegner
  - schnellere Geschosse
  - kürzere Pausen zwischen den Wellen
  - mehr Sturzflüge
- kein Depot und keine Kolonie während der Mission
- jede Mission hat ein eigenes Ziel (eskortieren, zerstören, durchfliegen, überleben)
- **Belohnung:** eine Karte höherer Seltenheit und Credits, dazu der Story-Fortschritt
- 5–6 Wellen, etwa 3–4 Minuten

## Die Akte

| Akt | Schauplatz | Neu | Außenmission | Bosse |
|---|---|---|---|---|
| **1 – Erstkontakt** | HAVEN, Vesta-Orbit (bestehender Hintergrund) | Späher, Angriffsjäger, Kamikaze | **Wrack der Werft:** Flug durch die Trümmer des zerstörten Docks aus dem Intro, eine letzte Arche wird hinausbegleitet | Zwischenboss: Harbinger · Akt: Matriarch |
| **2 – Der Gürtel** | Dichter Asteroidengürtel, Felsen ziehen durchs Bild | Meteorstürme, Zerstörer, Minen | **Funkfeuer:** Ein Kryth-Relais im Gürtel muss fallen, Brocken als Deckung | Zwischenboss: Hive · Akt: Executor |
| **3 – Gegenschlag** | Ceres-Außenposten, kalte blaue Eiswelt | Wächter, Generatoren, Eliten | **Hinter den Linien:** Angriff auf eine Kryth-Basis, Schildgeneratoren zerstören | Zwischenboss: Matriarch MK II · Akt: Siegebreaker |
| **4 – Belagerung** | HAVEN unter Dauerfeuer, rote Nebel, Brände in der Stadt | Belagerungswellen, Dauerdruck auf die Kuppel | **Erdorbit:** Flug zur verbrannten Erde (bestehender Globus), um einen Datenkern über die Schwachstelle des Mutterschiffs zu bergen | Zwischenboss: Executor MK II · Akt: Hive MK II + Eskorte |
| **5 – Starfall** | Der Schatten des Mutterschiffs füllt den Himmel | Die härtesten Wellen, Mischformationen aller Typen | **Einflug:** Durch die Hangars ins Mutterschiff, direkt danach folgt das Finale | **Finale: das Mutterschiff** |

Für jeden Akt kommt außerdem mindestens ein neuer Gegnertyp dazu. Vorschläge:
- **Akt 2:** Minenleger
- **Akt 3:** Scharfschütze mit aufgeladenem, angekündigtem Schuss
- **Akt 4:** Träger, der Drohnen ausschüttet
- **Akt 5:** Schildbrecher, der die Kuppel gezielt angreift

## Finale: das Mutterschiff

Es ist das Mutterschiff aus dem Intro, ein neuer, eigener Boss. Der Harbinger bleibt ein normaler Boss.

1. **Schildgeneratoren:** Vier Generatoren an den Flanken, das Schiff ist so lange unverwundbar.
2. **Hangars:** Die Hangartore öffnen sich und schicken ständig Jäger. Die Tore müssen zerstört werden.
3. **Kern:** Der Kern liegt frei, das Feuer ist dicht. In dieser Phase kommt der Datenkern aus Akt 4 zum Einsatz, er öffnet ein Zeitfenster für Schaden.
4. **Zusammenbruch:** Danach läuft die End-Cinematic mit dem bestehenden Timeline-System: Das Mutterschiff zerbricht und HAVEN jubelt. Dann laufen die **Credits**, danach wird der **Endlos-Modus** freigeschaltet.

## Funksprüche

- Kurzer Funkspruch mit Porträt am Bildrand, ohne Pause. Einer dauert 3–5 Sekunden.
- Sprecher (Vorschlag):
  - **HAVEN-Kontrolle**, die Kommandantin
  - **„Dash“**, ein Flügelmann, kommt in den Außenmissionen mit
  - **Dr. Okafor**, die Wissenschaft, für die Datenkern-Spur
  - die **Kryth-Stimme**, selten und bedrohlich
- Auslöser: Aktbeginn, Start einer Außenmission, vor einem Boss, Stadt kritisch, Depot.
- Beim ersten Durchspielen kommt die volle Story, bei Wiederholungen nur noch einzelne Sprüche.
- Die Texte kommen in `Loc.cs`, Deutsch und Englisch.

## Endlos-Modus

- Wird nach dem Sieg freigeschaltet und ist ein reiner Roguelite-Run ohne Speichern.
- Gegner und Bosse kommen in zufälliger Reihenfolge, auch das Mutterschiff, und die Schwierigkeit steigt ohne Ende.
- Alle 10 Wellen kommt eine Regel aus dem Tagesregel-Pool dazu.
- Ab und zu gibt es eine Außenmissions-Welle.
- In der Bestenliste steht die Markierung „ENDLOS“.
- Der tägliche Lauf bleibt wie bisher endlos.

## Stand der Umsetzung

**Schritt 1 (Aktsystem) ist fertig:**
- Kampagnenübersicht, Akte 1 und 2 mit bestehendem Inhalt, Aktabschluss mit „Karten behalten“, Speichern bei jedem Aktstart, Neustart des Akts beim Tod und die Markierung „AKT n“ in der Bestenliste.
- Das bisherige Spiel ohne Ende heißt im Menü jetzt ENDLOS-MODUS. Bis Schritt 7 ist es ohne Freischaltung spielbar.
- Akte haben vorerst 18 Wellen ohne Außenmission, die kommt in Schritt 3. Eigene Hintergründe pro Akt kommen in Schritt 5.
- Gespeichert wird nur am Aktstart. Ein Akt, den man über SPEICHERN & HAUPTMENÜ verlässt, ist bereits gesichert.
- Offen: Am Ende der Kampagne (Finale) wird der Punktestand in die Bestenliste eingetragen. Bisher passiert das nur beim Game Over.

**Schritt 2 (Funksprüche) ist fertig:**
- Funksystem mit 4 Sprechern und eigenen Porträts.
- Die Story von Akt 1 und 2 umfasst 16 Szenen: Aktbeginn, Wellen-Momente, Zwischenboss, Aktboss und Aktende. Dazu kommen Kampfsprüche.
- Der rote Faden: Die Kryth finden HAVEN. Okafor entdeckt ein Relaissignal, das zum Asteroidengürtel führt. Am Ende von Akt 2 muss jemand allein zum Relais, das ist die Brücke zur ersten Außenmission in Schritt 3.

**Schritt 3 (Außenmissionen) ist fertig:**
- Außenmissions-Modus: Die Kuppel bleibt zurück, die Flughöhe ist offen, die Gegner sind härter.
- Akt 1 „Wrack der Werft“ ist eine Eskorte, Akt 2 „Das Funkfeuer“ ein Relais mit Schildfenstern.
- Funkszenen zu Start und Ende jeder Mission, dazu ein Spruch, wenn die Arche Schaden nimmt.
- Die Belohnung sind Punkte, Credits und eine seltene Karte.
- Autotest ohne Hilfe für die Missionsziele (Bot mit Karten-Build):
  - Die Arche kam mit 69 von 150 Schaden durch, das meiste von Sturzfliegern.
  - Das Relais fiel nach drei Schildfenstern zu je etwa einem Drittel.
  - Danach lief der Akt jeweils normal weiter.
- Offen: Scheitert eine Mission, wird der ganze Akt neu gestartet, genau wie beim Fall der Stadt. Falls sich das zu hart anfühlt, könnte die Mission ein eigener Speicherpunkt werden.

**Schritt 4 (Balance Akt 1–2):**
- Gemessen mit dem Bot ohne Hilfe, mit bis zu 3 Wiederholungen pro Akt und 2,5-fachem Zeitraffer. Die Zeiten sind Spielzeit ohne Menüs.

| Lauf | Einstellung | Akt 1 | Akt 2 |
|---|---|---|---|
| vorher | kein Nachschub, Rampe 8, Meteore 45 % | 2. Versuch, Stadt beim Harbinger von 92 % auf 35 % | 4 Versuche verloren, Stadt in einer Welle von 100 % auf 0 |
| n1/n2 | Nachschub, Rampe 6, Meteore 25 % | 1. Versuch, 513–590 s | 1. Versuch, Stadt fast immer 100 % – zu leicht, leichter als Akt 1 |
| Veteran | wie n1/n2 | 1. Versuch | 1. Versuch |
| p1 (jetzt) | Nachschub, Rampe 8, Meteore 30 % | 1. Versuch, Stadt ≥ 83 %, 608 s | 1. Versuch, härterer Start (Hülle oft 1/3), 603 s |
| p2 (jetzt) | wie p1 | 1. Versuch, 441 s | 2. Versuch: Die Hive Queen (Zwischenboss) zerstörte im 1. Versuch die ganze Stadt, der 2. Versuch lief sicher |

- Ursache der alten Härte: In der Kampagne kam nur alle 9 Wellen ein Boss mit Depot, im klassischen Spiel alle 5. Die Kolonie wuchs also halb so schnell wie die Bedrohung. Dazu kamen häufige Meteorstürme in Akt 2. Einschläge durch eine gebrochene Kuppel kosten die Stadt etwa 5 bis 6 Punkte, ein Schuss nur 1 bis 2.
- Der Bot weicht sehr präzise aus. Für Menschen sind auf Pilot eher 1–3 Versuche pro Akt zu erwarten. Die Feinabstimmung kommt deshalb aus deinem eigenen Spielen.
- Länge: etwa 10 Minuten Spielzeit pro Akt beim Bot. Menschen räumen Wellen langsamer ab, dazu kommen Menüs, Kartenwahl und Depot, also eher 13–16 Minuten. Für 5 Akte plus Wiederholungen passt das zum Ziel von etwa 2 Stunden.
- Hinweis: Extraleben gibt es über den Punktestand (alle 60.000 Punkte, mit wachsendem Abstand). In späten Wellen sammelt man dadurch viele Leben. Verloren wird aber fast immer über die Stadt.

**Schritt 5 (Akte 3–5):**
- Drei neue Akte mit eigenen Schauplätzen:
  - Akt 3: Ceres-Eiswelt
  - Akt 4: rote Belagerung, brennende Erde am Horizont
  - Akt 5: das Mutterschiff über der Schlacht
- Vier neue Gegnertypen: Minenleger, Scharfschütze, Drohnenträger, Kuppelbrecher.
- MK-II-Bosse: Matriarch, Executor, Hive Queen, Siegebreaker.
- Drei neue Missionsarten: Sabotage, Bergung, Durchbruch.
- Story über 30 Funkszenen:
  - Gegenschlag auf Ceres, dort finden sich in den Archiven Hinweise auf die Erde.
  - Im Erdorbit werden die Datenkerne mit der Reaktorsignatur geborgen.
  - Die Entschlüsselung zeigt: Der Reaktor liegt frei, wenn die Hangars offen sind.
  - Der Durchbruch in die Hangars führt direkt zum Finale.
- Akt 5 endet vorerst mit einem Harbinger MK II als Platzhalter. Das Mutterschiff-Finale, die End-Cinematic und die Credits kommen mit Schritt 6.
- Extraleben über Punkte hängen jetzt von der Schwierigkeit ab: Kadett höchstens 3 pro Akt, Pilot höchstens 1, Veteran und Albtraum keine.

**Balance nach Kolonie-Ausbau und neuen Schwierigkeitswerten** (Bot ohne Hilfe, 3-facher Zeitraffer, bis zu 2 Wiederholungen pro Akt):

| | Akt 1 | Akt 2 | Akt 3 | Akt 4 | Akt 5 |
|---|---|---|---|---|---|
| Pilot | 1. Versuch | 1. Versuch | 1. Versuch | 1. Versuch | erreicht (Zeitlimit des Tests) |
| Veteran | 2. Versuch | 3. Versuch | 1. Versuch | lief noch (Zeitlimit) | – |

- Auf Pilot dauert ein Akt etwa 11–15 Minuten Spielzeit. Ein Lauf hatte eine Welle, die 830 s lang an einem einzelnen Gegner hing. Vermutlich war es der ausweichende Scharfschütze. Er weicht jetzt nicht mehr aus, und dazu kommt die Nachzügler-Regel.
- Auf Veteran kosten die Außenmissionen am meisten Versuche, weil es dort keine Extraleben gibt.
- Die Kolonie stand in Akt 5 bei Stufe 17 und war nicht ausgemaxt. Gekauft waren etwa 30 von 78 Punkten.
- Albtraum ist nicht gemessen. Die Werte liegen klar über Veteran.

**Schritt 6 (Finale, Ende, Credits) ist fertig:**
- Das Mutterschiff ist ein eigener Bosstyp: Schildgeneratoren, Hangartore, dann der Reaktor mit Schadensfenstern dank der Datenkerne aus Akt 4.
- Danach folgen Funkspruch, End-Sequenz in vier Szenen mit eigenem Score, Credits und der Sieg-Bildschirm mit Bestenlisten-Eintrag „SIEG“. Der Endlos-Modus wird freigeschaltet.
- Abweichung vom Plan: Die End-Sequenz läuft als eigene Code-Sequenz, nicht über die Timeline der Story. Sie ist kürzer und nutzt die vorhandene Story-Grafik.
- Getestet im Autotest mit Testschaden: alle drei Stufen, Funkszenen, End-Szenen, Credits, Sieg-Bildschirm und Speichern. Einen ehrlichen Kampf ohne Hilfe gegen das Mutterschiff hat der Bot noch nicht geflogen.

**Schritt 7 (Endlos-Modus) ist fertig:**
- Der Modus ist im Hauptmenü gesperrt („GESPERRT“), bis die Kampagne gewonnen ist.
- Die Regeln stehen in `Core/Endless.cs`:
  - Zufallswellen mit den Spezialisten.
  - Zufallsbosse mit steigender Stufe, das Mutterschiff ab dem 6. Boss.
  - Alle 10 Wellen eine neue Regel und ein neuer Schauplatz.
  - Außenmissionen nach den Wellen 7, 17, 27 …
- In der Bestenliste steht „ENDLOS“.
- Abweichungen vom Plan:
  - Im Regel-Pool sind nur Regeln, die mitten im Lauf greifen. Regeln für den Start (z. B. Glaskuppel, Vorsprung) und die Sonderregeln (Boss-Ansturm, Prototypen) fehlen.
  - Eine gescheiterte Eskorte beendet den Lauf nicht. Sie kostet ein Reserveschiff.

## Umsetzung in Schritten

1. **Aktsystem:** Kampagnenstand im Profil, „Fortsetzen“ im Hauptmenü, Aktende-Bildschirm mit „Karten behalten“, Neustart des Akts beim Tod. Zunächst die Akte 1 und 2 mit dem bestehenden Inhalt.
2. **Funksprüche:** Funk-System und die Texte der ersten zwei Akte.
3. **Außenmissionen:** Modus ohne Kuppel, Missionsziele, die ersten zwei Missionen.
4. **Testen und Balance** der Akte 1–2, dann eine Rückmeldung von dir.
5. **Akte 3–5:** neue Schauplätze, neue Gegnertypen, MK-II-Bosse.
6. **Finale:** Mutterschiff-Boss, End-Cinematic, Credits.
7. **Endlos-Modus** und die Markierungen in der Bestenliste.
