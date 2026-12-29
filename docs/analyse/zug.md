# Analyse `zug` – Probe von Zug, Eingaben, Panzerinfo, Zielwahl und MIRV-Dialog (Spur `zug`)

Spur `zug`, Runde 3 (Stand 15.11.2026, Claude Opus 5.5). Probe nach R3-D2 = A: Der Originalcode läuft unverändert im emulierten PC
von [feld.md](feld.md) (`feld_machine.py`, `feld_cpu.py`, nur importiert); das Remake (`Core/Turn`, UI) wird in den Teilen 2–4 gegen
die Ergebnisse geprüft. Inhalt des Zugs: [runde.md](runde.md) §6; Korrekturen dort in §6.3 (Beleg: diese Probe und der Code).

## 1. Werkzeug

`tools/reverse-engineering/zug.py` setzt einen Fall von `feld.py` bei `O4:479A` (Startspieler gewählt) fort und lässt `O4:44A7`
weiterlaufen: Zugbeginn Z1, Kopfzeile, `O7[3]` = `O7:040C` mit der Eingabe `O7:0EF7`, Panzerinfo `O9:0040`, Zielwahl `O9:092E` und –
bei Waffe 7 – der Dialog am Anfang von `O4:13D4`. Keine Bytes der Originale im Skript; Ausgabe nur nach `analyse/feld/`.

| Aufruf | Ergebnis |
|---|---|
| `python3 -I tools/reverse-engineering/zug.py befunde` | SHA-256 von `O7:040C–15C7`, `O9:0040–0DDB`, `O4:13D4–1AE0` (MIRV-Dialog), `O4:4704–49CA` (Zugbeginn, Zugfolge), `U0C48` (Tastatur), `U0E11` (Maus), `U0DBD:022A–026A` (Maus x/y); 7/7 ok |
| `… run --seed <hex> [Fall wie feld.py] [--shooter N] [--control 1\|2] [--set FELD=W …] [--steps "…"] [--mirv] [--sound] [--polls]` | ein Zug nach `analyse/feld/zug-…/` (`result.json`, Bildschirm und DAC am Ende, mit `--polls` an jeder Abfrage) |
| `… hashes [--only I …]` | feste Liste (40 Züge, §3) → `analyse/feld/zug-hashes.tsv` |
| `… folge [--only I …]` | feste Liste (5 Fälle) der Zugfolge ohne Züge → `analyse/feld/zugfolge.tsv` |

Laufzeit: ein Zug 1–2 s, `hashes` rund 60 s, `folge` rund 15 s. `--set` schreibt Felder des Satzes (Schütze oder `N:FELD=W`) bei
`O4:479A`, also **vor** Z1; Felder: x, y, power +1Bh, angle +1Dh, dir +1Fh, energy +21h, alive +23h, weapon +24h, guidance +26h,
target +28h, herb +2Ah, vick +2Ch, stock0..17 +2Eh + 2w, shield/inertia/repulser +52h/+56h/+5Ah, shots +5Eh, turns +70h, score,
cash, wins. `--shooter` überschreibt den Startspieler (`[bp−2]` von `O4:44A7` und `DS:47EE`); Steuerart `DS:E5A6 + 2i`; bei
Steuerart 2 wird die Maus als vorhanden gesetzt (`DS:E94E` = 1, sonst 0 wie beim Start ohne Maustreiber).

## 2. Eingabemodell der Probe

Das Original liest drei Quellen; die Probe speist sie ein, ohne Originalcode zu ersetzen:

- **Gehaltene Tasten** `DS:452A + Scancode` (E0-Tasten + 100h), sonst vom eigenen INT-9-Handler `U0C48:0008` gepflegt. Die Probe
  schreibt die Tabelle direkt (kein INT 9).
- **BIOS-Tastaturpuffer** `0040:001A–003D` für `Crt.KeyPressed`/`ReadKey` in O9 (dort schaltet `U0C48:0269` den eigenen Handler auf
  Weitergabe an das BIOS um, `U0C48:0227` leert den Puffer und schaltet zurück). Die Probe beantwortet INT 16h aus diesem Puffer.
- **Maus** über INT 33h Funktion 3 (`U0E11`): x wird vom Spiel halbiert (`U0DBD:022A`), die Probe liefert also 2x.

Ein **Schritt** setzt den ganzen Zustand: gehaltene Tasten (alle anderen los), optional Maus „m:x,y,Tasten“ (ohne: Tasten los, Lage
bleibt), optional BIOS-Tasten „b:Name“. Schritte werden nur an **Abfragestellen** verbraucht: jeder Eintritt in `O7:0EF7`, jeder
Durchlauf der Schummelschleife `O7:0FA6`, die Warteschleifen von `O9:0040` (`0866` Taste, `0875` Maus), die Schleifen der Zielwahl
(`O9:0B33` Taste, `0CE4` Maus) und des MIRV-Dialogs (`O4:15BE`/`18E8` Tasten, `16B1`/`19FC` Maus). An den **Warte-auf-Loslassen**-
Schleifen (z. B. `O7:1203` ←, `1097` I, `13EB` Mausleiste, `0E97` Feuer mit der Maus) lässt die Probe genau die Tasten los, auf die
die Schleife wartet; ein Schritt wird dabei nicht verbraucht. `Crt.Delay` (`11F8:029C`) wird übersprungen und mit Argument gezählt
(der Takt des Zugs). Aufgezeichnet: Rückgabe jedes `O7:0EF7` (Befehl), Delays, Loslassen, die Abfragestellen, SHA-256 des Bildschirms
an jeder Abfragestelle (Spalte `trace` = SHA-256 über die aneinandergehängten 32-Byte-Digests), Bildschirm und DAC nach Z1
(`O4:4825`) und am Ende (`O4:4965` nach `O7:040C`, bei `--mirv` `O4:1AB9` nach dem Dialog, dort auch Muster `[bp−102h]` und
Detonation `[bp−108h]`), alle Sätze, `RandSeed`.

Das Modell ist bewusst schlicht: eine gehaltene Taste gilt bis zum nächsten Schritt (also für genau eine Abfrage), Loslassen
geschieht nur an Warteschleifen. Typematic-Wiederholungen der BIOS-Tastatur und Hardware-Unterbrechungen gibt es nicht. Teil 2
bildet dieses Modell als abstrakte Eingabe nach (`[APPROX]` gegenüber echter Hardware nur dort, wo Zeit zwischen zwei Abfragen eine
Rolle spielt).

## 3. Fälle und Ergebnis

Fall A wie `feld_schuss.py` (2 Spieler, Wind −44), Fall B 4 Spieler, Wand 2, Hintergrund 2 (Panzer bei (29, 167), (117, 142),
(205, 164), (293, 151)). Alle 40 Züge laufen bis zum Ende (`ok`), zwei Läufe sind byte-gleich. Die Liste (`TURNS` im Skript)
deckt ab: Pfeile mit und ohne Alt (beide Alt-Tasten, graue und Ziffernblock-Pfeile), ↑/↓, BildAuf/BildAb (auch mit Alt), Grenzen 0
und 10 · Energie, Kürzung in Z1, Winkel über 90° und unter 0°, I, Tab und Umschalt + Tab (beide Umschalttasten) mit Umlauf 17 ↔ 0
und leeren Waffen, Waffenwechsel ohne Bestand in Z1, Laser mit Bestand ≤ 100 und Kraftgrenze am Laserbestand, H/V mit und ohne
Bestand, Schummeltaste (W, G, D, C; Ende mit Leertaste und mit Einfg + Entf; graue Einfg + Entf wirkungslos), Panzerinfo 1, 2, 3,
4 (mit Waffen, Herb, Vick, Schild, tot) und Taste 0, Zielwahl mit Tastatur (Schütze und Tote übersprungen, fremde Taste, Herb + Vick)
und Maus (Fehlklick, eigener Panzer), jedes Mausfeld der Kopfzeile und Leiste samt Rändern, Panzerinfo per Klick, MIRV-Dialog mit
Tasten (Grenzen, Esc zurück) und Maus, Ton an.

**Zugfolge** (`folge`): ab `O4:479A` wird jeder Aufruf von `O7:040C` übersprungen (zurück nach `O4:4770`); aufgezeichnet nach Z1 je
Zug Spieler, Durchgang `DS:47EA`, Waffe, +5Eh und +70h. Fälle: 2 und 4 Spieler, Tote (vor und am Ende eines Durchgangs, 5 Spieler),
Waffenwechsel ohne Bestand in Z1 einschließlich 17 → 0. Ergebnis: Tote werden übersprungen, der Durchgang zählt beim Umlauf
nach Spieler N hoch, +5Eh und +70h zählen je Zug des Spielers.

## 4. Befunde aus Code und Probe (Ergänzungen und Korrekturen zu runde.md §6)

1. **Alt umgekehrt** (Korrektur §6.3): ←/→/↑/↓/BildAuf/BildAb **ohne Alt wiederholen** (kein Warten; je Abfrage ein Befehl),
   **mit Alt** (`DS:452A+38h` oder `+138h`) wartet die Taste aufs Loslassen (ein Schritt). Fälle 0 und 1: dreimal ← ohne Alt drei
   Befehle ohne Loslassen, mit Alt je ein Loslassen.
2. **Immer warten** I, Tab, Umschalt + Tab, H, V; **nie warten** Feuer (Leertaste, Enter, Ziffernblock-Enter) und die Ziffern
   1..0 (Panzerinfo). Umschalt + Tab ist 7, wenn beim Tab eine der Umschalttasten (2Ah, 36h) gehalten ist; danach wird Tab nicht
   noch einmal als 8 gewertet, weil die Taste schon los ist.
3. **Schummeltaste nur mit Einfg und Entf des Ziffernblocks** (Scancodes 52h/53h, nicht E0 52h/53h; Fall 22). In der Schleife wirken
   C, W, G, D bei jedem Durchlauf, Ende mit Einfg + Entf oder Leertaste; danach werden Einfg, Entf und Leertaste gelöscht und der
   Befehl ist 0 (der Feuerknopf muss neu gedrückt werden, Fall 20).
4. **Taste 0** ruft `O9:0040(0, …)` (`O7:112C`), `O9:0054–005A` macht daraus 10; bei n > N kehrt `O9:0040` **sofort** zurück (`0190`) – ohne `U0C48:0227`, die
   Tastatur bleibt also im BIOS-Weitergabemodus (Tasten landen zusätzlich im BIOS-Puffer, bei vollem Puffer piept das BIOS;
   im Remake `[APPROX]` nicht nachgebildet, weil ohne Wirkung auf Bild und Spielzustand).
5. **Laser mit Bestand ≤ 100** und **Waffe ohne Bestand**: `O7:0EF7` gibt 8 zurück, **ohne** `Delay(TS)` (Fall 15: ein Delay bei
   zwei Befehlen). Der Waffenwechsel 7/8 (`O7:05FF`) überspringt Waffen ohne Bestand und den Laser erst bei Bestand **< 100** – ein
   Laser mit genau 100 wird also gewählt und von der nächsten Abfrage sofort weitergeschaltet.
6. **Zielwahl mit der Tastatur:** Trifft → / ← den Schützen oder einen Toten, wird **ohne neue Taste** in dieselbe Richtung
   weitergezählt (`O9:0BD4` springt nach `0B5C` mit dem alten Zeichen). Ende mit einem Zeichen aus der Menge `O9:08F7` (Enter
   und Leertaste belegt durch die Fälle 27/28); andere Tasten werden gelesen und verworfen (Fall 28). Mit der Maus wird auch der **eigene** Panzer angenommen (Fall 37).
7. **MIRV-Dialog:** Muster 0..4 und Detonation 0..2 mit ↑/↓ (das Spiel löscht die Taste selbst nach dem Lesen, also ein Schritt je
   Druck), Ende mit Enter, Ziffernblock-Enter oder Leertaste; **Esc** auf Seite 2 stellt den Bildschirm her und beginnt wieder bei
   Seite 1 (Fall 32). Mit der Maus zählt **nur y** (Seite 1: y < 89 → 0, 92..98 → 1, 102..108 → 2, 112..118 → 3, > 121 → 4; Seite 2:
   < 89 → 0, 92..98 → 1, > 101 → 2), jede Taste beendet die Seite. Die gewählte Zeile ist Farbe 130 + i = (63, 22, 22), die anderen
   (0, 0, 44). Vor jeder Seite wartet der Dialog, bis beide Maustasten los sind.
8. **Ton an** (Fall 39): Winkeländerung spielt `Sound` mit `Delay(10)`, Richtungswechsel vier Töne mit `Delay(5)`; ohne Ton keine
   weiteren Delays als `Delay(TS)` je Abfrage.
9. **Klick auf den Spielernamen** (Gesamtreview Runde 3, R3-G2; `run --seed 12345678 --shooter 1 --control 2 --steps
   'm:130,0,1;m:0,0,1;m:0,0,3' --polls`, nicht in `TURNS`): Der Mauszweig prüft die Farbe **auf dem Bildschirm**, also auch den in
   der Kopfzeile gezeichneten Namen (Farbe 19 + n) → Abfrage `info mouse`. Im Remake liefert `ITurnView.ShownPixel` die von der
   Ansicht gezeichneten Pixel außerhalb des Feldes und bei offenem Fenster, sonst gilt der Puffer von Core (Fall 40 in
   `PlayfieldTurnViewOriginalTests`).

## 5. Ergebnis Teil 2 (`Core/Turn`)

`TurnSession` bildet Z1 (`Begin`), `O7:040C` mit `O7:0EF7` (`Play`), `O9:0040`, `O9:092E` und den MIRV-Dialog (`MirvSetup`) als
Koroutine nach: Jede Abfragestelle der Probe ist ein `TurnWait.Poll`, `Delay`/`Sound`/`NoSound` werden an den Gastgeber gereicht,
an den Warteschleifen meldet Core `TurnWait.ReleaseKeys` (Tasten) bzw. `ReleaseButtons` (`O7:0E97` und die Mausfelder von
`O7:0EF7`, MIRV-Seiten) und lässt die Tasten in `TurnInput` nach dem Fortsetzen selbst los; die Probe setzt sofort fort. BGI-Text und Fenster zeichnet die UI über `ITurnView` (Teil 3);
Rohr, Panzer, Rahmen und DAC zeichnet Core selbst. `TurnOrder.Next` ist R5, `WeaponBar` Z2.

Abnahme: alle 40 Züge **bitgleich** zur Probe (`TurnProbeTests`: Status, verbrauchte Schritte, Abfragestellen, jeder Befehl, jede
Verzögerung, jedes Loslassen, Satz des Schützen, MIRV-Wahl, alle geschriebenen DAC-Einträge, Rahmen und Feld – beim MIRV-Dialog ohne
das Feld, weil der Dialog darüber liegt), alle 5 Zugfolgen gleich (`TurnOrderProbeTests`). Kein Zug verbraucht `Random`.
Gegenprobe: zwei absichtlich eingebaute Fehler (BildAuf + 98, Alt-Bedingung) lassen 5 Fälle scheitern.

`[APPROX]` in Teil 2: `U431:0594` überspringt die Adresse 64000 (außerhalb beider Puffer); die Zielwahl mit der Tastatur ohne
weiteren lebenden Spieler hängt im Original, das Remake wirft eine Ausnahme; der Computer (Steuerart 3) kommt mit Runde 4.

## 6. Ergebnis Teil 3 (UI)

`PlayfieldTurnView` (`ITurnView` auf einem `PlayfieldScreen`) zeichnet Kopfzeile Z1 und die vier Felder, `TankInfoWindow`,
`TargetSelectBar` und `MirvSetupDialog`; Fenster sichern den Bildschirm und stellen ihn beim Schließen wieder her wie der Puffer
`DS:E5BC`. Abnahme: in allen 40 Zügen ist der **ganze Bildschirm an jeder Abfragestelle** gleich der Probe (Spalte `poll_screens`,
`PlayfieldTurnViewOriginalTests`, mit Originaldaten), dazu der Bildschirm am Ende (außer MIRV: die Probe hält vor dem Wiederherstellen).

Aus Code und Probe dazu: In der Panzerinfo trägt die gewählte Waffe auch ihre Zahl (beides Farbe 4); Schild = Wert div 10 „%“ bis
1000, Inertia Wert „%“ bis 100, darüber „100%“, Repulser der Wert (je das untere Wort). Ein Fenster mit mehr als 11 Zeilen reicht
über den Bildschirm hinaus (Fall 24: y −52 bis 252); BGI schneidet Rahmen pixelweise ab und lässt Textzeilen der DefaultFont, deren
Zelle nicht ganz in y 0..199 liegt, ganz weg. Beim Öffnen setzt O9 die Farbe 19 + n auf volle Helligkeit (`O10:01AC(100, …)`), beim
Schließen wieder nach der Energie.

## 7. Ergebnis Teil 4 (Desktop)

`PlayfieldTurnScreen` (UI, ohne MonoGame testbar) ersetzt die Vorschau `RoundPreviewScreen`: Z1 und Zug aus Core mit Tastatur und
Maus, MIRV-Dialog bei Waffe 7, dann der Schuss über `PlayfieldShotScreen`/`Core/Shot` und der nächste Spieler nach R5. Je Bild läuft
die Koroutine bis zur nächsten Abfrage ohne vorherige Verzögerung; die Verzögerungen TS des Zugs werden von der Bildzeit abgezogen
(gehaltener Pfeil bei TS = 8: 76 Schritte/s, mit Ton 43; bis #444 fehlte die Rechenzeit, 125 und 56, §9). Ein Bild trägt höchstens 100 ms bei, das über mehrere Bilder
angesparte Guthaben bleibt erhalten (seit #453 ganz, §9); so läuft auch TS > 100 (Probe mit TS 101: zwei
Delays 101, Status `ok`; Gesamtreview Runde 3, R3-G1). An `ReleaseKeys`/`ReleaseButtons` bleibt die Koroutine stehen, bis
der Spieler die Tasten bzw. Knöpfe physisch losgelassen hat, und läuft dann mit der Eingabe dieses Augenblicks weiter: der Befehl
wirkt wie im Original erst nach dem Loslassen (`O7:054E` → `0551`), währenddessen gedrückte Tasten liest die Routine danach aus der
laufenden Tabelle, der Mausschuss startet erst bei losgelassenen Knöpfen (Review 2026-11-16 P2-1). Von Core ohne Warten gelöschte
Tasten (MIRV-Dialog, Schummelschleife) bleiben gesperrt, bis der Spieler sie loslässt. `DesktopGame` liefert die Tabelle `DS:452A`
aus dem Tastaturzustand (F2: nächste Runde) und übergibt TS aus `BOMB.CFG` (`GameConfig.TurretSpeed`) und das Teamspiel der
Spieloptionen samt Teamnamen; Ton ausdrücklich aus (`[APPROX]`, P2-2). Restlücke R2 „Desktop-Zug ohne Kopfzeile“ damit erledigt.

**Ziffernblock und NumLock** (#160, `p3-runde-3`): MonoGame 3.8.6 DesktopGL übersetzt SDL-Tastencodes (`SDL_Keycode`), keine
Scancodes: `KeyboardUtil._map` (per Reflexion aus `MonoGame.Framework.dll` gelesen) bildet `SDLK_KP_0` (`0x40000062`) auf
`Keys.NumPad0`, `SDLK_KP_PERIOD` (`0x40000063`) auf `Keys.Decimal` und `SDLK_INSERT` (`0x40000049`) bzw. `SDLK_DELETE` (`0x7F`) auf
`Keys.Insert`/`Keys.Delete` ab; `DesktopGame.ToScancode` macht daraus 52h/53h bzw. E0 52h/53h. Ob SDL 2.32 (`MonoGame.Library.SDL`)
für den Ziffernblock bei NumLock aus `SDLK_KP_*` oder `SDLK_INSERT`/`SDLK_DELETE` meldet, entscheidet SDL; das ist im Code dieses
Repos nicht belegbar. `[APPROX]`: Die Schummeltaste kann bei NumLock aus am Desktop wirkungslos sein (dann wie die grauen Tasten);
mit NumLock an gilt die Zuordnung oben. Eine Unterscheidung nach Scancode bietet `KeyboardState` nicht.

`[APPROX]` bis zur Spur `runde` bzw. Runde 4: kein Tod und kein Rundenende (Energie 0 zählt als ausgeschieden, unter zwei Panzern
folgt die nächste Runde), Waffen ohne Core-Schuss (Laser, Roller, Sonic, MIRV-Teilung, Repulser im Feld) überspringen den Schuss,
der Bestand sinkt je Schuss hier um 1 (später `O4:01B7` in Core/Shot – beim Integrieren mit `waffen` nicht doppelt zählen),
Computer schießen sofort, Bestände wie ein neuer Satz, kein Ton, keine Typematic-Wiederholung.

Offen: keine Frage an den Nutzer; Bildvergleich in `bilder-s4` (R3-D2).

## 8. Bildvergleich Sitzung 4 (Spur `bilder-s4-zug`, Stand 29.11.2026)

### 8.1 Wände (Teil 1, `s4_32`–`s4_48`)

Je Wand ein neuer Programmlauf (`BOMB PT`, zwei Menschen, Optionen `standard.CFG` = Voreinstellungen von `BOMBCFG.EXE`, nur Wand und
Hintergrund 0 „None“ geändert – Hintergrund 0 folgt aus dem Treffer: ein zufälliger Hintergrund verbrauchte `Random` und gäbe ein
anderes Gelände). Startwert mit `bombtool seed --players 2 --cfg <…> --time-from 14:00:00.00 --time-to 14:59:59.99 --wind W
--terrain …` (Wind mit Vorzeichen aus dem Pfeil der Kopfzeile, vier Geländepunkte der Ränder), je < 3 s. Liefern mehrere k
denselben `RandSeed` nach dem Mischen, entscheidet die Kopfzeile: Name in Farbe 19 + Satz.

| Wand | `Randomize` (k) | Wind | Start | Satz 1 / 2 | Schüsse (Satz: Winkel, Richtung, Kraft; Waffe 1) |
|---|---|---|---|---|---|
| STICKY | 14:10:10.40 (1) | 104 | 1 | „Player 2“ / „Player 1“ | 1: 32 ← 675; 2: 40 → 1000; 1: 32 ← 675 |
| ELASTIC | 14:11:43.72 (1) | −18 | 2 | „Player 1“ / „Player 2“ | 2: 54 → 1000; 1: 26 ← 1000; 2: 54 → 1000 |
| ACCELERATE | 14:13:03.08 (1) | −60 | 2 | „Player 1“ / „Player 2“ | 2: 47 → 1000; 1: 59 → 1000 |
| WARP | 14:16:01.59 (1) | −68 | 1 | „Player 2“ / „Player 1“ | 1: 55 → 1000; 2: 49 → 200; 1: 65 ← 590 |
| NO | 14:17:37.93 (0) | 26 | 2 | „Player 1“ / „Player 2“ | 2: 39 → 216; 1: 44 → 662; 2: 51 ← 1000; 1: 52 ← 990 |

Die Schüsse wurden gegen Spur, Krater und Panzer im Bild gesucht (Winkel 0..90 × beide Richtungen × Kraft, dann fein). Waffe ist
**1 „Incinerator“** (rotes Feld 1 der Leiste, Radius 10, Krater; Bestand 30 eines neuen Satzes, `s4_51`), nicht Lead Ball (der macht
keinen Krater, `O6:010F`). Verglichen wird der **ganze Bildschirm** (Kopfzeile, Waffenleiste, Feld) und die DAC aller Farben. Test:
`PlayfieldShotWallSessionTests` (`[GameDataTheory]`, Helfer `PlayfieldShotS4Session.cs`: Schlacht, `RoundGame.Prepare`, `RoundPlay`,
jeder Zug über `TurnSession` mit `PlayfieldTurnView` und den Tasten I, ←/→, BildAuf/BildAb, ↑/↓, Tab, Leertaste).

- **Zugbeginn nach den Schüssen** (Kopfzeile Z1 und die vier Felder mit den Werten des Spielers am Zug; Kraft ≤ 10 · Energie, daher
  990 in `s4_33`/`s4_37`, 590 in `s4_41`): `s4_32`–`s4_35`, `s4_37`, `s4_39`, `s4_41`, `s4_43`–`s4_45` pixelgleich.
- **Rohr gedreht, nicht geschossen** (`s4_32` und `s4_34` mit dem Ziel des nächsten Schusses gleich dem letzten; `s4_40`, `s4_47`):
  Zug bis zum Ziel des nächsten Schusses – pixelgleich; die Zwischenschritte lassen nichts stehen (`O7:07D9`). Die Kopfzeile zeigt
  also das Ziel des **nächsten** Schusses, nicht den letzten (Angaben in `bilder/runde-1/README.md` danach lesen).
- **Explosion** (`s4_36`): ein Bild der Explosion von Schuss 2 gleich dem Bild, Indizes und DAC; Kopfzeile des Schützen.
- **Im Flug außerhalb** (`s4_46`, `s4_48`, NO): an einem Schleifenkopf des Flugs ist der ganze Bildschirm gleich.
- **Im Flug über dem Bild** (`s4_38`, `s4_42`, WARP): nur die Rahmenmarken unterscheiden sich, oben (y 29) x 75, unten (y 191) x 84 in
  `s4_38`. Kein Schleifenkopf zeigt beides; die oberen Zeilen gleichen einem Schritt, die unteren einem späteren. DOSBox baut das
  Bild zeilenweise auf, während das Programm weiterläuft – keine Abweichung des Remakes. Test vergleicht zeilenweise.
- **Bestimmtheit:** je ein Grad oder eine Krafteinheit mehr oder weniger ändert das Bild, außer bei Schüssen, die oben aus dem Bild
  fliegen und außerhalb enden (NO Schuss 2: 663 statt 662, Schuss 4: 989 statt 990 – 990 steht in der Kopfzeile).

**Beobachtungen des Nutzers** (`runde.md` §5.4):

- STICKY „prallt ab statt zu kleben“: belegt. Die Wand wirft mit Faktor 0,707106 zurück (`DS:47D2`, `runde.md` §3.1), sie klebt nicht;
  die Spuren von `s4_32`/`s4_33` (Abprall links oben) sind pixelgleich.
- ACCELERATE „zerplatzt erst beim Aufprall“: belegt (Faktor 1,41421 je Abprall, Krater am Einschlag `s4_36`/`s4_37`).
- NO „bricht außerhalb mit Explosionston ab“: belegt durch die Rechnung. Rechts mit Wind > 0 setzt die Randregel y := 300 (Ende bei
  x 311,7 bzw. 312,1, y 300), links greift sie bei Wind 26 > 0 nicht: die Schüsse 3 und 4 fliegen bis x −3419 bzw. −3607 und enden bei
  y ≥ 190 – beide Male mit Einschlag `O6:00E0` außerhalb des Felds (Explosionston), ohne Krater im Bild. Die linke Regel bei Wind < 0
  zeigt Sitzung 4 nicht (Wind 26).

Kein Befund in `Core/Shot` oder `Core/Turn`, also kein Fix.

### 8.2 Kopfzeile und Panzerinfo (Teil 2, `s4_49`–`s4_55`)

Neuer Programmlauf, Wand 0 (keine Beschriftung), Hintergrund 0: `bombtool seed … --wind 22 --terrain 20:176,60:176,250:101,300:100`
→ `Randomize` 14:20:02.77, k 1 (k 9 gibt denselben `RandSeed`, aber vertauschte Namen; Kopfzeile „Player 1“ in Farbe 20), Start
Satz 1. Ablauf (Test `PlayfieldTurnS4SessionTests`, ganzer Bildschirm und DAC nach jedem Schritt pixelgleich):

1. Satz 1 dreht von 75 → mit ← über die Senkrechte auf 62 ← (`s4_49`): nach 90° zählt der Winkel wieder herunter, die Richtung
   wechselt (Befehl 1, `runde.md` §6.2) – Beobachtung des Nutzers belegt; mit → zurück über 90° auf 55 → (`s4_50`).
2. Taste 1: Panzerinfo (`s4_51`; Men 100, Maximum Power 1000, Lead Ball 100, Incinerator 30 rot = gewählt, Hand Grenade 100), Taste
   schließt, Bild wie `s4_50`.
3. Ziel 72/200 (`s4_52`), Schuss; Satz 2 schießt nach rechts aus dem Bild (Rohr nach rechts, Winkel 30..38 geben dasselbe Bild – ohne
   Spur und Krater, Randregel y := 300); Satz 1 zielt 48/217 (`s4_53`), Schuss; Satz 2 ebenso; Satz 1 zielt 25/233 (`s4_54`), Schuss;
   Satz 2 ebenso.
4. Panzerinfo von Satz 1 (`s4_55`): Incinerator 27 (drei Schüsse), Men 100, Maximum Power 1000.

**Rückstoß** (`runde.md` §7 Nr. 5): Satz 1 verliert in drei Schüssen keine Energie, Maximum Power bleibt 1000. Der Rückstoß ist
zufällig: `Random:Real` < 0,2 → ein Punkt (`O4:01B7` Q2, §5.1); in dieser Folge trifft es nur Satz 2 (Energie 99, dann 98), Satz 1
nicht – gleich dem Bild. Kein Befund in `Core/Turn`, `TankInfoWindow` oder `PlayfieldTurnView`, also kein Fix.

## 9. Zieltempo: Rechenzeit je Befehl (Fixlauf `zieltempo`, #444, R7-D13 = B)

Zwischen `Delay(TS)` und den Tönen rechnet und zeichnet das Original. Das Remake ließ nur die `Delay` vergehen und war deshalb zu schnell.

**Zeitprobe.** `zug.py` und `computer.py`, Befehle zwischen zwei Eintritten in `O7:0EF7` (eine ganze `REP`-Folge zählt als ein Befehl, 2 Takte je Portzugriff),
geteilt durch 3000 je ms. Alle `Delay` sind abgezogen. Mit und ohne Ton gleich (Unterschied 0,02 ms). DOSBox zieht je Wiederholung einer `REP`-Folge einen Takt ab; so gezählt
sind es 0,05 ms mehr je Grad, 0,08 je Krafteinheit und 0,02 je Richtungswechsel, je Schritt mit Ton höchstens 0,4 %. Die Werte bleiben (#453).

| Befehl | Rechenzeit, ms | davon |
|---|---:|---|
| ← →, je Grad | 5,23 (4,42 bei einstelligem Winkel) | Rohr 3,4 vor dem Ton, Zahl danach |
| ↑ ↓, je Einheit | 2,58 (zweistellig 1,82, einstellig 1,06) | Zahl nach dem Ton, 0,77 je Ziffer |
| BildAuf, BildAb | 2,9 (900 → 0: 1,27) | wie ↑ ↓, runde Zahlen haben mehr Pixel |
| I, Richtungswechsel | 4,1–4,3 (0°: 2,3; 90°: 3,0) | Rohr 3,3–3,4 vor den Tönen (0°: 1,4; 90°: 2,1), Pfeil 0,8 danach; `TurnTiming` rechnet immer 3,4 (#453) |
| Tab, Umschalt + Tab | 0,48–0,60 | 16 Farbschritte |
| H, V | 0,10 | |
| Laserkraft begrenzt | zusätzlich 2,3 | Zahl ein zweites Mal |
| Maustaste statt Taste | zusätzlich 0,2 | Abfrage der Maus und der Felder |
| Computer statt Taste | zusätzlich 0,03–0,30 | Befehl der Intelligenz; **kein** `Delay(TS)` (`O7:15AA`) |
| ohne Taste, fremde Taste | 0,04 | nur `Delay(TS)` |
| Maus ohne Taste | 0,07 | Rückkehr ohne `Delay(TS)` |

**Gegen die Aufnahmen des Originals** (Beginn eines Tons bis zum Beginn des nächsten; `s10_13` aus der Winkelzahl in der Kopfzeile):

| | Aufnahme | Probe | Remake vorher | nachher |
|---|---:|---:|---:|---:|
| Tastatur mit Ton, Winkel | 23,4–23,8 (`s7_01`) | 23,2 | 18,0 (`s17_01`, `s17_02`) | 23,2 |
| Tastatur mit Ton, Kraft | 20,8–21,2 (`s7_01`, BildAuf) | 21,0 (↑ ↓ 20,6) | 18,0 (`s17_03`, `s17_04`) | 20,6 |
| Tastatur ohne Ton, Winkel / Kraft | – | 13,2 / 10,6 | 8 (`s17_05`) | 13,2 / 10,6 |
| Computer mit Ton, Winkel | **15,36** (940 Schritte, 41 Folgen aus `s7_113`–`s10_15`) | 15,3–15,4 | 10,0 (`s14_08`) | 15,35 |
| Computer mit Ton, Kraft | **12,62** (362 Schritte, 43 Folgen) | 12,5–13,1 | 10,0 (`s14_08`) | 12,7 |
| Computer ohne Ton, Winkel | **5,45** (`s10_13`: 72 → 17 in 299,7 ms) | 5,3–5,4 | 16,7 (ein Befehl je Bild) | 5,35 |

Damit ist auch das Tempo der Computer belegt, mit und ohne Ton. Ohne Ton war das Remake dort dreimal zu langsam, sonst überall zu schnell.

**Umsetzung.** Core meldet die Arbeit eines Befehls als `TurnWait.Work` (`TurnWork`, bei Zahlen mit den Ziffern) an ihrer Stelle zwischen den Tönen, keine Zeit. Die Zeiten
stehen in `TurnTiming` (UI) als `[APPROX]` A168. `PlayfieldTurnDriver` zieht sie wie `Delay` vom Zeitguthaben ab, Bruchteile bleiben erhalten. An die Tonausgabe geht eine Pause
(`ISoundOutput.Pause`), kein Tonbefehl. Die 0,04 ms je Abfrage ohne Taste sind weggelassen (0,5 %, weder zu sehen noch zu hören).

- **Kein Vorrat an Zeit in Schleifen ohne `Delay`** (Maus ohne Taste, Warten aufs Loslassen): Bis #444 sparte die Maus dort bis zu 100 ms an; ein Klick von einem Bild Länge auf „Angle“ drehte
  dann ohne Ton um 13 Grad statt um 1 bis 2.
- **Kurze Tastendrücke** (`[APPROX]` A167): Ein Schritt mit Ton dauert länger als ein Bild von 1/60 s. Eine Taste, die dazwischen gedrückt und losgelassen wird, bekommt die nächste Abfrage und wirkt einmal.
  Das gilt auch, wenn sie im selben Bild gedrückt wird, in dem die Taste losgelassen wird, auf die der Zug wartet (Tab, I, H, V, Pfeile mit Alt): Der Rest der Routine sieht sie noch nicht, erst die nächste
  Abfrage. Vorher zählte sie doppelt und verdrängte den ersten Befehl (#453). Das gilt seit #493 auch für eine Taste, die schon während des Wartens gedrückt wurde.
  Dieselbe Taste (oder Maustaste) ein zweites Mal gedrückt, bevor die Verzögerung vor dem ersten Druck vorbei ist: Sie war dazwischen oben, also wartet der Zug nicht auf den zweiten Druck, und was
  dazwischen gedrückt wurde, geht nicht verloren (#466).
- **Überlappende kurze Drücke** (`[APPROX]` A167, #493, R9-D10 = A): Jeder Druck zählt genau einmal, in der Reihenfolge des Drückens. Bis #493 bekam die Abfrage die ganze Tabelle vom Augenblick des Drückens;
  eine schon losgelassene Taste zählte so doppelt, und die neue ging verloren. Jetzt bekommt sie die neue Taste und dazu nur, was noch gehalten wird. Umschalt, Alt sowie Einfg und Entf des Ziffernblocks
  gelten so, wie sie beim Drücken waren. I, H, V, Tab, die Pfeile, BildAuf und BildAb bekommen je eine eigene Abfrage, auch wenn sie im selben Bild gedrückt werden (Reihenfolge der Routine), der Schuss
  kommt danach, weil er den Zug beendet. Bis #496 teilten sich Pfeile und Schuss eine Abfrage, und nur der letzte Befehl zählte. Was während des Wartens
  aufs Loslassen einer Taste gedrückt wird, kommt danach an die Reihe, auch wenn es schon wieder oben ist; das Original übersieht es dann.
  - **Gehaltene Tasten** wirken wie bisher und wie im Original: Die Routine behält nur den letzten Befehl, ein gehaltener Pfeil verdeckt also ein dazu getipptes Tab.
    Zwei im selben Bild gedrückte Pfeile (auch schräg auf dem Steuerkreuz) wirken erst je einmal, dann gilt wieder nur der letzte. Den Schuss aus demselben Bild verdeckt ein Pfeil oder BildAuf/BildAb nicht.
  - **Gamepad:** Die Knöpfe für nächste und vorige Waffe halten beide Tab; der zweite zählt auch, wenn der erste noch gedrückt ist oder im selben Bild hochgeht.
  - **Maus:** Beide Tasten zusammen feuern wie im Original. Kommt die zweite während einer Verzögerung dazu, zählt erst die erste einmal, dann der Schuss; wartet der Zug schon aufs Loslassen, bewirkt sie nichts.
  - **Grenze:** Liegt „Previous Weapon“ auf einer eigenen Taste der Tastatur, hält sie Umschalt und Tab. Überlappt sie sich mit der Taste für die nächste Waffe, zeigt die Tabelle keinen zweiten Druck von Tab.
- **MIRV-Dialog** (`[APPROX]` A194, #496, R9-D11 = A): Beim Öffnen verfallen alle Drücke, die noch keine Abfrage bekommen haben, mit Tastatur, Gamepad und Maus. Der Schuss zählt, Muster und Zündung wählt
  der Spieler selbst. Was davon noch gehalten wird, zählt erst nach dem Loslassen (bei der Maus wartet das Original dort ebenso, `O4:13D4`). Drücke, die nach dem Öffnen beginnen, zählen normal.
- **Zielwahl der Lenkung** (`[APPROX]` A195, #498, R9-D13 = A): Ebenso verfällt beim Öffnen jeder Druck, der vorher kam, mit Tastatur, Gamepad und Maus. Bis dahin bestätigte ein zweiter Druck der
  Leertaste während der Verzögerung nach dem Schuss das vorgeschlagene Ziel (TS 101 mit Ton), ein Pfeil wechselte es. Das gilt auch für eine geänderte Taste, die selbst Leertaste, → oder ← ist: Die Zielwahl
  liest die getippte Taste, nicht den Befehl. Eine schon gehaltene Maustaste wählt erst nach dem Loslassen; das Original wartet hier nur aufs Loslassen nach dem Schuss (`O7:0E97`) und nimmt sie sonst an.
  Folgt im selben Zug der MIRV-Dialog, gilt beides nacheinander. Als „vorher“ zählt auch das Bild, in dem die Leiste erscheint.
- **Lange Verzögerungen:** Was eine Verzögerung vom letzten Bild übrig lässt, zählt für die nächste. Bis #453 war das Guthaben auf 100 ms begrenzt; ab etwa TS 85 ging je Schritt Zeit verloren (TS 101 ohne Ton
  bei 60 Hz 117,7 statt 106,2 ms). Ein hängendes Bild zählt weiter höchstens 100 ms.

**Unverändert:** Befehle, Bildschirme, Zufall und Tonbefehle (Proben §3, `computer.md` §5 und `ton.md` §4). `PlaybackBench` (32 Schüsse) in jedem Einzelwert gleich, Explosionston Mittel 43,0 ms, Abschusston −53,8 ms.

**Offen:** Vor dem ersten Befehl plant ein Computer außer Mr. Stupid und Lobber 0,11–0,64 s lang (Probe); das Remake zeigt stattdessen die Sichtlinien ein Bild lang (A121). Hier nicht geändert.

**Tests:** `PlayfieldTurnTempoTests` (Tempo höchstens 2 % neben der Probe bei 60 und 144 Hz, TS 0 bis 255; einzelne Befehle, Tastenwechsel, Guthaben; überlappende Drücke in `PlayfieldTurnOverlapTests.cs`, Drücke im selben Bild und vor MIRV-Dialog oder Zielwahl in `PlayfieldTurnSameFrameTests.cs`), `TurnWorkTests`, `TurnSoundTests` (Abstand und Samples der Töne am Gerät).

## 10. Zugbeginn ohne brauchbare Waffe (Spur `keine-waffe`, #472, R8-D3 = C, R9-D1 = A)

**Original:** Z1 sucht bei leerem Bestand der gewählten Waffe die nächste mit Bestand, ohne Abbruch (`O4:479A–4958`, `BOMB.OVR 0x1549F–0x1565D`). Ist alles leer, endet die Suche nie. Ist nur der Laser
mit höchstens 100 übrig, läuft Z1 durch, aber der Zug endet nicht: `O7:0EF7` verlangt mehr als 100 und meldet immer wieder Befehl 8, der Waffenwechsel (`O7:05FF`) nimmt den Laser erst ab 100. Unter 100
sucht er endlos, bei genau 100 wählt er stets wieder den Laser. Das folgt aus dem Code; in DOSBox ist es nicht nachgestellt.

**Remake** (`[APPROX]` A169, `TurnSession.Begin`): Hat keine Waffe Bestand über 0, wobei der Laser erst ab 101 zählt, bekommt der Panzer genau eine Baby Missile (Waffe 1, in der Gerätetabelle „Incinerator“) als
gewählte Waffe; der Laserrest bleibt. Das gilt für Menschen und Computer und in jedem Zug neu. In allen anderen Fällen ist der Ablauf unverändert.

**Tests:** `TurnWithoutWeaponTests` (Bestand leer; Laser 1, 99, 100, 101 und 1000; jede andere einzelne Waffe mit und ohne Laserrest; Computer aller sieben Arten).
