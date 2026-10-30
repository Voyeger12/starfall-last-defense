# STARFALL – Überarbeitung von Kampfsystem, Gegnerprogression und Fortschritt

## 1. Bestandsanalyse (vorher)

| Bereich | Wo | Befund / Ursache |
|---|---|---|
| Schild-Darstellung | `Gameplay/ShieldGrid.cs` | Die Kuppelfläche war **ein einziges Sprite**, das bei Schaden nur insgesamt etwas blasser wurde. Die 10 Segmente waren dünne Linien. Ein durchbrochenes Segment sah fast aus wie ein intaktes. Die Segmente deckten nur das Spielfeld (±12,5) ab, die Kuppel reicht aber bis zum Bildschirmrand. |
| One-Shots | Builder-Gegnerwerte, `ShipArsenal.cs` | Scouts hatten **1 HP**, Kamikaze 2, Angriffsjäger 3. Die schwächste Spielerwaffe macht 0,75 bis 3,4 Schaden pro Schuss. |
| Progression | `WaveDirector.GetWave` | Die 10 gestalteten Wellen hatten **keine HP-Skalierung**, erst danach +7 %/Welle. Es gab weder Panzerung noch Schilde noch Varianten. |
| Abwechslung | `Enemy.cs`, `Boss.cs` | Feste Angriffe pro Typ, der Elite-Gegner rotierte stur Modulo 3. Es gab **einen** Boss mit fester Musterreihenfolge (`step % 3`), MK II war nur „mehr HP“ mit demselben Sprite. |
| Karten | `UpgradeSystem.cs` | 16 Karten, davon viele reine Werte (+15 % Schaden, +12 % Feuerrate). Mehrere doppelten andere Systeme: Nano-Schweißer ↔ Kolonie „Schnellladung“, Bergungsprotokoll ↔ Kolonie „Nachschubabwurf“, Traktorfeld ↔ Kodiak-Eigenschaft, Gitter-Kondensator ↔ Kolonie „Surge-Verstärker“. |
| Hangar ↔ Kolonie | `Progression.Perks`, `CityPerks` | Der Versorgungs-Perk „Verstärktes Gitter“ (+1 Schild/Segment, permanent) und der Kolonie-Perk „Kuppelpanzerung“ (+1 Schild/Segment, im Run) waren **derselbe Wert**. |

## 2. Konzept und Umsetzung

### Trennung von Zustand und Darstellung
- `ShieldGrid` bleibt die einzige Quelle des Schildzustands und liefert `GetSegmentState(i)` als reinen Lese-Snapshot.
- `DomeView` (neu) zeichnet daraus pro Segment ein gekrümmtes Mesh und verändert nie den Spielzustand.
- Das HUD zeigt eine Segmentleiste mit denselben Daten.

### Zentrales Balancing
- `Data/CombatTuning.cs` → Asset `Data/CombatTuning.asset`. Dort liegen alle Werte für Skalierung, Veteranen, Panzerung, Schilde, Ausweichen, Warden und Karten.
- `WaveScaling` enthält reine Funktionen (HP-Faktor, Panzerungszuwachs, Veteranen- und Ausweichchance, Schaden nach Panzerung), die Director, Gegner und Telemetrie gemeinsam nutzen.
- Hinweis: Der Builder setzt das Asset bei jedem Build auf die Defaults aus dem Code zurück. Werte also in `CombatTuning.cs` ändern, oder die markierte Zeile in `StarfallBuilder` entfernen, wenn im Inspector getunt werden soll.

### Punkt 1: Schild
| Zustand | Darstellung |
|---|---|
| Intakt (> 67 %) | teal Rand + Glasfläche |
| Beschädigt | amber, dünnere Glasfläche |
| Kritisch (< 34 %) | rot, Rand flackert und zittert |
| Durchbrochen | Abschnitt verschwindet, nur glühende Bruchkanten mit Funken, Zusammenbruch-Blitz und Splitter entlang des Segments |
| Neustart | Rand wächst von beiden Kanten zur Mitte (Fortschritt = echte Ladezeit), Abschlussblitz und Ton |
| Treffer | lokales Aufleuchten genau am Einschlagpunkt |

Die äußeren Segmente reichen jetzt bis zu den Kuppelfüßen. Die Spiellogik (Zuordnung `SegmentAt`) bleibt unverändert.

### Punkt 2: Gegnerprogression
- **HP neu:** Scout 3, Kamikaze 3, Angriffsjäger 7, Zerstörer 18 (+0,35 Panzerung), Warden 10 (+Schild), Elite 45 (+0,2 Panzerung, +8 Schild).
- **Skalierung:** +7 % HP pro Welle ab Welle 1, nach Welle 10 zusätzlich +3 %/Welle. Panzerung +0,08 alle 5 Wellen. Bosse +3,5 %/Welle.
- **Rollen** (`EnemyRole`): Leicht, Standard, Gepanzert, Unterstützung, Elite, Gefahr, Bossteil.
- **Schadensmodell:** Schild (regeneriert nach 2,6 s) → Panzerung (flacher Abzug, mindestens 35 % kommen durch; Strahlen prozentual) → Hülle.
- **Veteranen** ab Welle 6 (8 % → max. 35 %): ×1,5 HP, Schild = 35 % der HP, schnellere Angriffe, **eigene gepanzerte Grafik**.
- **Lesbarkeit:** Zähe Gegner zeigen nach einem Treffer kurz einen Lebens- und Schildbalken. Schilde sind als Blase sichtbar, ihr Bruch hat eigenen Effekt und Ton.

### Punkt 3: Verhalten, Bosse, Wellen
- **Scout:** weicht anfliegenden Schüssen aus (ab Welle 3, Chance steigt).
- **Angriffsjäger:** normale Strafing-Runs, ab Welle 5 tiefe Flankenläufe, ab Welle 8 Zangenangriffe von beiden Seiten.
- **Kamikaze:** gerader Sturzflug, Zickzack (ab Welle 4), Finte mit Zögern und Vorstoß (ab Welle 7).
- **Zerstörer:** Fächersalve oder Mörsergranate (ab Welle 6), die über dem Ziel als Ring platzt. Nie zweimal hintereinander dieselbe Mörsergranate.
- **Warden (neu):** verbindet sich mit bis zu 3 nahen Verbündeten (mit Warnlinien) und gibt ihnen Schilde. Er ist dadurch ein Prioritätsziel.
- **Elite:** gemischter Musterbeutel (inklusive neuer Lanzen-Salve), wechselt die Position zwischen den Mustern, bei 50 % zweiter Schildschub + 2 Drohnen.
- **Bosse** rotieren (Level 1 Harbinger, 2 Matriarch, 3 Executor, 4 Harbinger MK II …), jeweils 3 Phasen mit gemischtem Musterbeutel:
  - **Harbinger:** Stärke flächige Muster. Schwäche: der offene Kern ab Phase 2 (doppelter Schaden). Phase 3 „Kernüberlastung“ mit Spirale und Geschützen gleichzeitig.
  - **Matriarch:** Stärke ist eine Barriere, solange Generator-Pods leben. Schwäche sind die Pods, deren Zerstörung ein Schadensfenster von 10 s (Phase 2: 8 s) öffnet. Dazu Minenfelder (abschießbar), Geschossvorhänge mit angekündigten Lücken und Eskorten. In Phase 3 kommen keine Pods mehr, dafür Minenregen.
  - **Executor:** Stärke sind präzise, angekündigte Lanzen auf die Spielerposition (Phase 2 zusätzlich auf die vorausgesagte Position). Schwäche: nach jeder Lanze ist die Abluft offen und er nimmt doppelten Schaden. Er bewegt sich per Dash. Phase 3: eine fegende Lanze, die man nur per Dash (Unverwundbarkeit) durchquert.
- **Wellen:** Endlose Wellen nutzen 6 Squad-Vorlagen, nie dieselbe zweimal hintereinander. Die gestalteten Wellen führen Warden in Welle 8 ein.

### Grafische Vielfalt
- **Bosse:** eigene Silhouette pro Archetyp und eigene MK-II-Versionen (Harbinger mit Hörnern und Gold-Reaktor, Matriarch mit Brutflügeln und teal Licht, Executor mit Doppelklinge). Jede Version hat Phase 1 und Phase 2, insgesamt 12 Boss-Sprites. Ab MK III kommt eine Farbverschiebung dazu.
- **Gegner:** je 2 zusätzliche Silhouetten für Scout, Angriffsjäger, Zerstörer, Kamikaze und Warden sowie eine Elite-Variante. Jede Formationsreihe ist ein Squad mit eigenem Look, der von Welle zu Welle wechselt.
- **Veteranen:** eigene gepanzerte Optik pro Typ.
- **Bossteile und Gefahren:** Generator-Pod und Mine mit eigenen Sprites.

### Punkt 4: Karten, Hangar, Kolonie
| System | Aufgabe | Änderung |
|---|---|---|
| Hangar / Versorgung (permanent) | Schiffsentwicklung | Perk-Platz 0 heißt jetzt „Rumpfpanzerung“ (+1 Hülle für jedes Schiff) statt „Verstärktes Gitter“. Spielstände behalten ihre Stufe im selben Platz, Kosten und Wert sind gleichwertig. |
| Kolonie (im Run, nach Bossen) | Stadt, Kuppel, Wirtschaft | unverändert; einzige Quelle für Kuppelstärke, Ladetempo, Surge-Stärke, Nachschub, Handel |
| Karten (nach jeder Welle) | taktische Entscheidungen | neuer Pool in 4 Kategorien, Angebote mischen Kategorien, Synergien werden angezeigt |

- **Neu:** Querschläger, Lichtbogen-Emitter, Wuchtgeschosse, Momentum, Vollstrecker, Glaskanone, Kopfgeldvertrag, Letztes Gefecht.
- **Umgebaut:**
  - Phasengeschosse: −10 % Schaden pro Stufe als Preis.
  - Nachbrenner: perfektes Ausweichen setzt den Dash zurück und gibt Overdrive.
  - Surge-Kopplung (ersetzt Gitter-Kondensator): schnellere Surge-Ladung und Overdrive.
  - Panzerplatten: −6 % Tempo.
  - Übertaktung: Power-ups halten 25 % kürzer.
  - Schwere Munition: +12 %, maximal 3 Stufen, seltener angeboten.
- **Entfernt (redundant):** Schnelllader, Nano-Schweißer, Traktorfeld, Bergungsprotokoll. Die Funktionen bleiben über Kolonie, Kodiak bzw. die anderen Karten erreichbar.
- **Synergiepaare:** Momentum ↔ Kettenverstärker, Phasengeschosse ↔ Querschläger, Lichtbogen ↔ Wuchtgeschosse, Suchraketen ↔ Vollstrecker, Nachbrenner ↔ Dash-Nova, Glaskanone ↔ Letztes Gefecht, Surge-Kopplung ↔ Spiegelgitter.

## 3. Qualitätssicherung (Autotest, 1600×900)

| Lauf | Ergebnis |
|---|---|
| Normal, Welle 1–5 (ohne Unverwundbarkeit) | Scouts im Schnitt 3,0 Treffer bei 0 % One-Shots (Welle 1–3), Angriffsjäger 7 Treffer. Harbinger in ca. 55 s besiegt, Stadt bei 75–83 %. |
| Normal ab Welle 6 mit Build | Zerstörer ~20 Treffer, Warden 8–9 Treffer, Elite 53 Treffer (16 s). Welle 9 mit 4 Leben erreicht. |
| Matriarch (Welle 10, Build) | Alle 3 Phasen, 7 Generatoren zerstört, 53 s. |
| Executor (Welle 15) | Alle 3 Phasen inklusive fegender Lanze, 63 s. |
| Harbinger MK II (Welle 20, Build) | Alle 3 Phasen, 59 s. |
| Starker Build (Glaskanone + Momentum + 3× Schwere Munition + Querschläger + Lichtbogen + Wuchtgeschosse + Vollstrecker, 1,9× Schaden, Welle 12–15) | Spürbar stark, aber nicht trivial: Zerstörer 12,6 Treffer, Elite 20 Treffer, One-Shot-Quote ≤ 22 %, Executor-Bosskampf ~27 s. |
| Allgemein | 0 Exceptions in allen Läufen, Build mit 0 Fehlern und 0 Warnungen. |

**Theoretische Treffer-Tabelle** (wird bei jedem Autotest geloggt): Mit der Basiswaffe braucht ein Scout 3 Treffer in Welle 1, 5 in Welle 10 und 8 in Welle 20. Der Angriffsjäger braucht 7 / 11 / 19, der Zerstörer 28 / 71 / 140. Spielerkarten gleichen das teilweise aus, die Bedrohung wächst damit messbar, ohne Sprünge.

## 4. Offene Balancing-Punkte
1. **Spät-Zerstörer mit Needle-Waffe** (Valkyrie) sind wegen der flachen Panzerung sehr zäh (Welle 20: ~187 Treffer). Gegenmittel sind Wuchtgeschosse oder ein Schiffswechsel. Eventuell sollte Panzerung die Needle prozentual statt flach treffen.
2. **One-Shot-Statistik** zählt auch Abschüsse durch AEGIS-Surge, Nova und Lichtbogen mit. Die echten Waffen-One-Shots liegen niedriger als die geloggten Werte.
3. **Matriarch ohne Karten-Build** zieht sich (> 60 s), weil der Schaden nur in den Fenstern zählt. Mit normalem Build passt es.
4. **Endlos-Skalierung ab Welle 25+** ist nur theoretisch geprüft, nicht im Spieltest.
5. **Kopfgeldvertrag + Glaskanone** ist die riskanteste Kombination und sollte von echten Spielern getestet werden.
6. Der Autotest-Pilot zielt nicht, er schwenkt nur. Die gemessenen Zeiten bis zur Zerstörung sind deshalb **obere Grenzen**. Ein menschlicher Spieler ist schneller.
7. Spielstände: Perk-Platz 0 wechselt die Bedeutung (Gitter → Hülle). Wer früher „Verstärktes Gitter“ hatte, bekommt jetzt +Hülle, die Kuppel wächst nur noch über die Kolonie.

## 5. Geänderte und neue Dateien

| Status | Dateien |
|---|---|
| Neu | `Data/CombatTuning.cs`, `Gameplay/DomeView.cs`, `Enemies/Boss.Harbinger.cs`, `Boss.Matriarch.cs`, `Boss.Executor.cs`, `Testing/BalanceProbe.cs`, `Tools/generate_variants.py`, `Tools/generate_enemy_art.py`, Icons in `Tools/generate_icons.py` |
| Umgebaut | `Enemies/Enemy.cs`, `Enemies/Boss.cs`, `Enemies/WaveDirector.cs`, `Gameplay/ShieldGrid.cs`, `Gameplay/CombatSystem.cs`, `Gameplay/UpgradeSystem.cs`, `Gameplay/Projectile.cs`, `Gameplay/PlayerShip.cs`, `Data/EnemyDefinition.cs`, `Data/Progression.cs`, `Data/GameDatabase.cs`, `UI/HUD.cs`, `UI/UIManager.Screens.cs`, `UI/Menus/SupplyView.cs`, `Core/GameManager.cs`, `Core/Loc.cs`, `Core/ScoreSystem.cs`, `Testing/AutoTest.cs`, `Editor/StarfallBuilder.cs` |

## Zweite Kartenwelle und Prototypen

- **Design-Regel:** Jede neue Karte ändert eine Entscheidung im Run (Positionierung, Dash-Timing, Risiko gegen die Stadt, Kuppel halten) statt nur einen Wert. Risikokarten zahlen mit Stadtintegrität oder schnelleren Geschossen. Selbstverursachter Stadtschaden (`ShieldGrid.DrainCity`) tötet die Stadt nie direkt.
- **Begrenzer gegen Endlosketten:**
  - Kettendetonation: höchstens 12 Explosionen pro Frame
  - Gravitationssenke: 14 % Chance, 1,6 s Abklingzeit
  - Splitter-Fragmente und Querschläger splitten nicht erneut
  - Kinetischer Dash trifft jedes Ziel einmal pro Dash
- **Prototypen** (`Core/Prototypes.cs`): Module für genau einen Run, Kauf im Fleet-Ops-Tab. Daily-Runs ignorieren sie. Sie wirken über kleine Hooks: `Prototypes.Equipped(id)` sowie die Multiplikatoren `CreditMult`, `EnemyHpMult`, `MagnetMult`, `PowerDurationMult`, `SurgeChargeMult` und `CardChoices`.
- **Autotest:**
  - OP-Build (10 neue Karten ab Welle 1 + Minenfeld/Orbitalschlag/Bergungsvertrag/Waffenkit, God-Mode): 165 FPS, 0 Exceptions, Harbinger in allen 3 Phasen besiegt.
  - Risiko-Build ohne God-Mode (Blutpakt, Überlastreaktor, Todessehnsucht …) bis Welle 10: Stadt bei 60 %, 0 Exceptions nach dem Fix.
- **Offen beim Balancing:** Die Punktzahl eskaliert mit Combo-Nova + Kettendetonation stark (Extra-Leben über Punkte). Falls das zu viel wird, Combo-Nova-Radius oder den Kettenschaden senken.
