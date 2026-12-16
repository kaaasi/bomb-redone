# Bildvergleich Sitzung 9 – Abnahmespiel (Spur `abgleich-s9`)

Vergleich der Aufnahmen `s9_01`–`s9_105` und der Spielstände `s9-1-nach-spiel-1`, `s9-2-nach-spiel-2` (Referenz-Repo, README
„Sitzung 9“, bomb-referenz#26, Issue #368) mit dem Remake. Bilder, Videos und Spielstände liegen nur im Referenz-Repo
(`AGENTS.md` 2.1); die Tests lesen sie mit `[GameDataFact]`.

**Ergebnis:** Das ganze Abnahmespiel (drei Spiele, 24 Züge der Menschen, alle Züge der Computer) läuft im Remake **bitgleich** zum
Original: jedes Bild vor einem Klick oder Schuss, das erste Rundenbild der Spiele 1 und 3, die Wertungen, die Dialoge „SAVE GAME“, die
Schlusswertung, der Endtext; in allen 26 Videos ist jedes Bild **mit Partner** gleich, erstes und letztes Bild ganz (präzisiert nach
Review #370, P3-1: Bilder ohne Partner siehe §1 „Vergleich“). Die Sätze nach Spiel 1 und 2 gleichen
den Spielständen in jedem verglichenen Feld. Ein Befund: Das Original **beendet das Programm** nach der Schlusswertung, das Remake kehrte
ins Hauptmenü zurück (§7, behoben).

## 1. Vorgehen

- **Eine Partie, ein Zufallsgenerator** (`tests/BombRedone.UI.Tests/Screens/S9Battle.cs`): Wie die Spielfolge `O3[0]`
  (`BattleSequence`) je Spiel Mischen `O3:2417`, Runde `O4[0]` mit allen Computerzügen (Core, `TurnSession`), Rundenende
  (`RoundGame.Finish`), Sortierung der Wertung, Einkauf der Computer (`ComputerShopping`, ohne `Random`). Zwischen zwei Mischungen
  ruft das Original kein `Random` auf (`BattleSequence`, Probe `folge.py`); daher setzt der Test `RandSeed` **nur einmal**, vor dem Feld
  von Spiel 1. Spiel 2 und 3 laufen auf der fortgesetzten Folge. Von `PlayfieldRoundScreen` nimmt der Treiber, was die Bilder zeigen:
  Name des Sterbenden in der Kopfzeile, Sichtlinien von Rifleman und Twanger.
- **Startwert aus den Sternen** (wie `bildvergleich-s8.md` §4): Suche über alle 2^32 Werte nach fünf Sternen in Folge, dann rückwärts
  bis zu dem Wert, dessen `Random(500) + 250` Sterne den ganzen Himmel ergeben (genau ein Kandidat). `s9_04`: **`6BA01211`** (371
  Sterne), `s9_34`: **`5AE424BF`** (405 Sterne). Wand NO, Hintergrund Stars fest: vor den Sternen kein `Random`, der Wert ist
  `RandSeed` vor `O8:0984`. Test `Stars_give_RandSeed_before_the_playfield`.
- **Was nicht aus der Partie kommt:** Reihenfolge von Spiel 1 (Farben 20..24 von `s9_04`: Lobber, Rifleman, Player 2, Player 1,
  Twanger) und die Einkaufsentscheidungen `+0Eh` der Computer (`Random(4)` ihres Init vor Spiel 1; aus `s9-1`: Lobber 1, Rifleman 3,
  Twanger 4). Programmstart, Menüs und Spielerauswahl werden nicht nachgespielt.
- **Mauszeiger:** Der Hotspot des Treibers ist das schwarze Pixel **links oberhalb** der weißen Spitze, die das README als Hotspot nennt
  (Zeiger 12 × 17 ab dort). Beleg: Die Klicks auf den Richtungspfeil bei README (296, 5) blieben ohne Wirkung (`s9_52`, `s9_58`), bei
  (297, 4) wirkten sie (`s9_59`); das Remake prüft `x` 296..302 (`TurnSession`, Maus) – Treiberposition (295, 4) liegt außerhalb,
  (296, 3) innerhalb. Mit README − (1, 1) gleichen alle Bilder danach. Der Zeiger gehört nicht zum Bild des Spiels und bleibt beim
  Vergleich außen vor; er steht nach dem Schuss des Mausspielers im Feld, in Tastaturzügen ist er verborgen.
- **Vergleich:** alle 64 000 Indizes außer dem Zeiger, DAC der benutzten Farben (Stars 30..49 als Drehung). Videos (`S5Video`,
  `S5VideoMatch`): Feld jedes Bilds gegen die Bildschirme des Remakes an jedem Bildpunkt, Rundenpunkt und Warten eines Computerzugs;
  erstes Bild = Bild vor dem Schuss, letztes Bild = ganzer Bildschirm am Beginn des nächsten Menschenzugs bzw. die Wertung.
  Der Test verlangt je Video eine Mindestzahl an Bildern mit Partner (`MinMatches`); Bilder **ohne Partner** (Zwischenstände einer
  Zeichnung, z. B. `s9_30` 565 von 1187 Bildern vor der Wertung, `s9_16` 262 von 549) begrenzt er nicht. Probe des Reviews #370: deren
  Pixel liegen bis auf höchstens 6–76 je Video zwischen den Bildschirmen der umgebenden Partner, Ausreißer `s9_11` 225, `s9_18` 246,
  `s9_30` 149, `s9_16` 1040 (Bild 349) – Zwischenstände wie in Sitzung 7 (Explosionen bis 4587 Pixel), kein Abweichungsbeleg. „Bitgleich“
  gilt also für die Bilder mit Partner, nicht für jedes Videobild.

## 2. Eingaben der Menschen

- **Tastatur:** Die Aufnahme schickte ihre Tasten per `SendInput`; ein Druck hielt meist über **zwei** Abfragen der Eingaberoutine
  `O7:0EF7` und zählte doppelt (Taste wird je Abfrage aus der Tabelle `DS:452A` gelesen). Die Kopfzeile vor dem Schuss legt die
  wirksamen Schritte fest; die Tests drücken die Tasten des README in ihrer Reihenfolge mit diesen Schritten (`S9Turn`, `S9Keys`):

  | Spiel/Zug | README | wirksam |
  |---|---|---|
  | 1/2 | PGDN, RIGHT ×3, PGUP, DOWN ×10, DOWN ×38, RIGHT ×17 | 2, 6, 2, 20, 76, 33 |
  | 1/4 | I, UP ×30 | 1, 60 |
  | 2/1 | I, RIGHT ×22, DOWN ×30, I | 0 (README: erstes I ohne Wirkung), 42, 60, 1 |
  | 3/1, 3/3, 3/5, 3/7 … 3/15 | wie README | jede Taste ×2, I ×1 |
  | 3/17 | LEFT ×6, DOWN ×23 | 11, 46 |

  Die Reihenfolge zählt: In Spiel 3 Zug 3 schwenkt das Rohr über 32° (LEFT ×14) und löscht dabei vier Pixel Erde aus dem Puffer
  `DS:E5C0` (`TurnSession.EraseBarrel`); ein direkter Weg 46° → 60° ließe sie stehen (`s9_45`).
- **Maus:** Ein Druck auf eine Zahl der Kopfzeile ändert sie je Abfrage um 1, solange die Taste unten ist (kein Warten auf das
  Loslassen); gehalten wird bis zur Kopfzeile des nächsten Bilds (12–24 Abfragen). Richtungspfeil: ein Wechsel, Warten auf das
  Loslassen. Der erste Klick (`s9_05`) fing nur die Maus in DOSBox und erreichte das Spiel nicht. Ein Linksklick auf die Angle-Zahl bei
  Richtung links (Spiel 3 Zug 6, `s9_60`/`s9_61`) dreht die Richtung über 90° – im Remake ebenso.

## 3. Vorspann (`s9_01`–`s9_03`)

Hauptmenü (Players 5, Games 3, Rahmen `Random(2)` = 1, Marke auf „Start“), Game Options (Background Stars) und Spielerauswahl (Player 1
KEYBOARD, Player 2 MOUSE, Lobber, Rifleman, Twanger; Marke auf Player 5) **pixelgleich** bis auf den Zeiger bei (160, 100)
(`MenuScreensS9Tests`).

## 4. Spiel 1 (`s9_04`–`s9_26`)

`RandSeed` `6BA01211`, Wind 33 ←, Player 2 beginnt. Rundenbild, alle Bilder vor Klicks und Schüssen, die Videos `s9_09`, `s9_11`,
`s9_16`, `s9_18`, `s9_24` mit allen Computerzügen dazwischen (Lobber, Rifleman, Twanger) **gleich**; das letzte Bild von `s9_24` ist
die Wertung. Nach dem Rundenende gleichen die Sätze `s9-1-nach-spiel-1` (Reihenfolge, Punkte, Siege, Ausgaben, Waffe, Lenkung, Zähler,
Treffer, Bestände, Entscheidung); die Wertung `s9_25` aus den Sätzen und aus dem geladenen Spielstand, der Dialog `s9_26` nach `S`
(Vorschlag GAME1) pixelgleich bis auf den Zeiger.

## 5. Spiel 2 (`s9_27`–`s9_32`)

Einkauf: Lobber (Entscheidung 1, 7500) kauft Mark II Incinerator (10 für 4000); Mischen auf der laufenden Folge: Rifleman, Twanger, Lobber,
Player 1, Player 2, Wind 17 ←, Twanger beginnt. Rundenanfang und Twangers erster Schuss sind **nicht aufgenommen** (README); das Remake
spielt sie, und alles Aufgenommene danach gleicht:

- **`s9_27`** ist kein Bild zwischen zwei Bildpunkten des Remakes, sondern ein Zwischenstand im Ende des Todesbilds von Player 2
  (`O5:08D1–09E9`, Splitter): Ringe zurück, Panzer gezeichnet, aber Splitterspuren und Name in Farbe 24 noch da – sie verschwinden erst
  mit dem Zurückholen der Panzerfarbe (`U431:05C4`, `LaserShot.RestoreColor`). Das Bild gleicht dem Bildschirm danach bis auf genau die
  Pixel der Farbe 24, die der Bildschirm davor noch hatte.
- **`s9_28`**: alle 202 Videobilder haben einen Partner; letztes Bild = Zug von Player 1.
- `s9_29`, Video `s9_30` bis zur Wertung, `s9_31`, Sätze = `s9-2-nach-spiel-2`, Dialog `s9_32` gleich.

## 6. Spiel 3 (`s9_33`–`s9_102`, `s9_105`)

Einkauf: Twanger (Entscheidung 4, 13990) kauft Inertia Dampener (100 für 10000), Lobber nichts mehr. Die fortgesetzte Folge erreicht **genau `5AE424BF`**, den Wert
aus den Sternen von `s9_34` – unabhängige Bestätigung der ganzen Kette über Spiel 1 und 2. Reihenfolge Lobber, Player 2, Rifleman,
Player 1, Twanger, Wind 15 →, Player 1 beginnt.

- **`s9_33`** beginnt etwa 0,5 s vor `s9_34` (README): Die ersten 10 Bilder zeigen den Panzer von Twanger noch fallend (`O8:1118`,
  Platzieren; im Remake ohne Bildpunkt); sie weichen vom fertigen Feld nur in seiner Spalte ab. Die übrigen 227 Bilder gleichen.
- `s9_34` bis `s9_101`: 18 Züge, 49 Bilder vor Klicks und Schüssen, 18 Videos gleich; die Mausfehlklicks (§1) wirken im Remake
  ebenso wenig. Das letzte Bild von `s9_101` ist die Schlusswertung; `s9_102` gleich (Knopf „Exit“).
- **`s9_105`** (Textbild 640 × 400): Zellen mit der DOSBox-Schrift 8 × 16 zurückgelesen; die Zeilen von `ScoreResults` (3 Games
  Played, Twanger 13990/1, Player 2 13070/1, Lobber 9370/1, Player 1 4000/0, Rifleman 0/0) stehen mit ihren Farben (6, 15, 10) im Bild.

## 7. Befund: Programmende nach der Schlusswertung

Nach „Exit“ in der Schlusswertung endet das **Original**: Das Hauptprogramm ruft das Hauptmenü `O2[2]` genau einmal, dann die
Spielfolge `O3[0]`, gibt die Puffer frei, schließt die Grafik, gibt das Endergebnis `O3[1]` aus und hält an (`0000:04DB–052C`,
`BOMB.EXE 0x01B7B–0x01BCC`); einen Weg zurück ins Menü gibt es nicht. Die Aufnahme zeigt dazu die Blende (`s9_103`, `s9_104`) und dann
DOS mit dem Endtext (`s9_105`). Das **Remake** kehrte nach der Schlacht ins Hauptmenü zurück und gab das Endergebnis erst beim
Programmende aus (auch der Plan der Spur ging von einer „Rückkehr ins Menü“ aus).

- **Fix:** `GameFlow` beendet das Programm nach der letzten Schlacht mit dem Endergebnis (`ScoreBattleFlow`: `finished` gibt null);
  Regressionstest `GameFlowEndS9Tests.Exit_in_the_final_rating_ends_the_program_with_the_end_result` (vorher rot: das Programm lief
  im Menü weiter). `[ORIGINAL]` an der Stelle in `GameFlow.cs`.
- `[APPROX]` (neu, `GameFlow.cs`): Die Blende `O3:79B2` nach Exit ist wie nach jedem Spiel nicht animiert (A134); `s9_103`/`s9_104` sind
  ihre Zwischenbilder und daher nicht verglichen. Die README-Vorlage erwartete danach ein schwarzes Bild und das Titelbild; beide sind
  nicht erfasst, und im Hauptprogramm nach `O3[0]` steht kein Aufruf des Titels (`O1`) – ob das Original am Ende ein Titelbild zeigt,
  bleibt offen (`anforderungen/bildschirme.md` B1 „unsicher“).
- `analyse/feld.md` (Abschnitt Spur `runde`, Desktop „nach dem letzten Spiel zurück ins Menü“) und die Abnahme in
  `archiv/runde-6.md` sind im Fixlauf der Abschlussprüfung berichtigt; das Titelbild am Ende ist in `anforderungen/bildschirme.md` B1
  als offen geführt.

## 8. Nicht aufgenommen, nicht verglichen

| Punkt (#368) | Stand |
|---|---|
| Spiel 2: erstes Rundenbild, Twangers erster Schuss (Bild, Video) | **nicht aufgenommen**; durch die Kette belegt: `s9_27`, `s9_28` (alle Bilder) und Spiel 3 (`5AE424BF`) folgen nur mit diesem Verlauf |
| Videos nur für Schüsse der Menschen | Computerschüsse stecken in den Videos danach (Feld jedes Bilds verglichen) und in den Bildern vor dem nächsten Menschenzug |
| Kein Einkauf eines Menschen | **nicht aufgenommen** (kein Mensch hatte 3000); Kauf des Lobbers über die Sätze von `s9-2` belegt (Ausgaben 4000, 10 Mark II Incinerator); der Kauf des Twanger vor Spiel 3 nur über die Kette (`5AE424BF` und alle Bilder von Spiel 3) |
| Schlussblende nur 2 Bilder, schwarzes Bild und Titelbild | Blende nicht animiert (A134, §7); schwarzes Bild und Titelbild **nicht aufgenommen** |
| Waffenname nicht lesbar | nicht nötig: Feld 2 der Leiste = Incinerator, die Waffe neuer Sätze (`RoundGame.InitializeRecords`); Sätze gleich den Spielständen |
| Video Spiel 3 beginnt früher | §6: fallender Panzer beim Platzieren |
| Mausfehlklicks | §1: Hotspot des Treibers; im Remake ebenso ohne Wirkung |

**Für eine mögliche Teilsitzung** (nicht zwingend): Einkauf eines Menschen mit Kauf (Bilder vor/nach), Rundenanfang eines Spiels nach
dem Sichern, Ende nach Exit Bild für Bild (Blende, schwarzes Bild, ob ein Titelbild kommt, DOS).

## 9. Tests

| Test | Inhalt |
|---|---|
| `MenuScreensS9Tests` | `s9_01`–`s9_03` |
| `AcceptanceS9Tests.Stars_give_RandSeed_before_the_playfield` | Sterne von `s9_04` und `s9_34` |
| `AcceptanceS9Tests.Game_1_matches_s9_04_to_s9_24` | Spiel 1, 15 Bilder, 5 Videos, Wertung als letztes Videobild |
| `AcceptanceS9Tests.Rating_and_save_after_game_1_match_s9_25_and_s9_26` | Sätze = `s9-1`, `s9_25`, `s9_26` |
| `AcceptanceS9Tests.Game_2_matches_s9_27_to_s9_32` | `s9_27`–`s9_32`, Sätze = `s9-2` |
| `AcceptanceS9Tests.Game_3_and_the_end_match_s9_33_to_s9_105` | Spiel 3, Schlusswertung, Endtext |
| `GameFlowEndS9Tests` (Desktop) | Programmende nach Exit in der Schlusswertung (§7) |

Werkzeuge der Sternensuche: wie Sitzung 8 (Suche über 2^32 Werte in C, außerhalb des Repos); der Test prüft die gefundenen Werte gegen
alle Sterne des Bilds.
