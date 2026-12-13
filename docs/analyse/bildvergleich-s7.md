# Bildvergleich Sitzung 7, Blöcke B–E (Spur `abgleich-s7`, Teil 1)

Vergleich der Aufnahmen `s7_16`–`s7_119` (Referenz-Repo `bilder/runde-1/`, README „Sitzung 7, Blöcke B–E“, bomb-referenz#24,
#317) mit dem Remake. Bilder, Videos und Spielstände liegen nur im Referenz-Repo (`AGENTS.md` 2.1); die Tests lesen sie mit
`[GameDataFact]` aus `~/referenz`. Offene Punkte: #318.

## 1. Vorgehen

- **Spielstand statt Schätzung:** Jeder Block hat seinen Vorlauf am Wertungsbildschirm gespeichert (R5-D4 = A) und vor den
  Aufnahmen geladen. Die Tests laden `original/spielstaende/s7-*-vorlauf.TWS` mit `SaveImage.Load` (Bestände, Punkte, Zähler,
  gewählte Waffe, Lenkung, Intelligenz) und übernehmen die Optionen aus den globalen Werten der Datei
  (`tests/BombRedone.UI.Tests/Screens/PlayfieldS7Saves.cs`). Frühere Runden müssen nicht nachgespielt werden.
- **Reihenfolge auf dem Feld:** aus den Farben DAC 20..27 des ersten Rundenbilds (Teiler je Konto, `Playfield.ColorDivisors`);
  die Sätze werden wie O3:0000 mit `BattleRecords.Swap` dorthin gebracht (die Intelligenz bekommt ihre neue Satznummer).
- **`RandSeed` vor `O8:0984`:** Suche über alle 2^32 Werte nach vier bis sieben Sternen in Folge (`x = Random(299) + 11`,
  `y = Random(159) + 31`, Farbe `Random(20) + 30`), dann rückwärts bis zu dem Startwert, dessen `Random(500) + 250` Sterne den
  ganzen Himmel des Bildes genau ergeben (alle Himmelspixel gleich). Danach prüft `RoundGame.Prepare` Wind und Startspieler.
- **Vergleich:** Standbilder wie `bilder-s5` (alle 64 000 Indizes, DAC der benutzten Farben, Sterne-Rotor nur als Drehung);
  Wertung und Einkauf ohne den Mauszeiger (11 × 16 ab seinem ersten Pixel). Videos mit `S5Video`/`S5VideoMatch` (Rahmen und Feld,
  nur Indizes, in Reihenfolge); in Block D bleibt der Zeiger nach dem Klick im Feld stehen, sein Kasten wird in Bild und Remake
  ausgeblendet. Videobilder ohne Partner entstehen wie in Sitzung 5 zwischen zwei Bildpunkten von Core (Flug über dem Feld,
  Todesbilder) oder vor dem Schuss (Zielen, Klicks, Panzerinfo, Zielleiste – dafür nimmt der Test keine Bildschirme auf).
- **Gemeinsame Datei:** `PlayfieldS5Session.cs` (Spur `bilder-s5`) bekam optional geladene Sätze (`S5Round.Loaded`, deren
  Steuerung und Namen), Lenkung mit Pfeiltasten an der Zielleiste, die Maus (`Click`, `CloseTankInfoByClick`, `TurnMouse`),
  Computerzüge (`TurnComputer`) und `Continue`/`ToNextTurn` für die Rundenschleife nach einem Zug. Ohne `Loaded` unverändert.

## 2. Block B – Schild bekannt (`s7_21`–`s7_47`)

`s7-2-schild-vorlauf`: Player 1 mit Schild 1000, Repulser 1, 20 Kiloton Nuke 2; Feld Player 2 links, Player 1 rechts.

| Runde | `RandSeed` | Wind | Ergebnis |
|---|---|---|---|
| 1 (Spiel 23) | `162C4428` | 200 → | `s7_23`–`s7_31` pixelgleich; Incinerator neben sich: Men 96, Schild 762 (76 %) |
| 2 (Spiel 24) | `99B78F56` | 512 → | `s7_35`–`s7_45` pixelgleich; erste Nuke: Men 50, Schild 258 (25 %), `s7_39` pixelgleich |

- **#317 „Schild beim Tod 25 % statt 600–800“: kein Befund.** Das Remake rechnet die erste Nuke bei Schild 762 genauso
  (Men 50, Schild 258); die zweite tötet. Der `s5_60`-Fall (601..808 beim Tod) war damit in dieser Aufnahme nicht erreichbar.
- Wertung `s7_22`, `s7_33`, `s7_47` und Einkauf `s7_34` pixelgleich (außer Zeiger), Speichern-Dialog `s7_21` ebenso.
- Videos: `s7_24`–`s7_26` (Lead Ball, Warten), `s7_29`, `s7_32` (Tod, Wertung als letztes Bild), `s7_38`, `s7_41`–`s7_43`,
  `s7_46` (Todesbild und Feld danach gleich, letztes Bild = `s7_47`). Die Lücken zwischen den Videoteilen sind ohne Einfluss.

## 3. Block C – Lenkung mit der Tastatur (`s7_53`–`s7_80`)

`s7-4-lenkung-vorlauf`: Player 1 Herb 5, Player 4 Vick 5. Runde 1 `72D4E40C`, Feld 4, 1, 3, 2, Wind 25 ←; Runde 2 `B9C04EEF`,
Feld 1, 3, 2, 4, Wind 20 ←.

- Alle Standbilder nach dem Laden pixelgleich (`s7_55`–`s7_76`, Wertung `s7_67`, Einkauf `s7_56`, `s7_68`).
- Zielleiste: Die Leiste beginnt beim alten Ziel (+28h), der nächste lebende Spieler außer dem Schützen; ein → führt zu
  Player 3 (Schüsse 2 und 3 in Runde 1). In Runde 2 bleibt Herb an (H rot im Bild) und das Ziel Satz 3 (= Player 2) aus Runde 1.
- Videos `s7_59`–`s7_80` passen in Reihenfolge; die Lenkflüge verlassen das Feld oben (kein sichtbarer Einschlag – auch im
  Remake). `s7_77`–`s7_79` (Zielleiste offen) zeigen nur das Feld vor dem Schuss. `s7_80` endet mit der Wertung 15 of 20 des
  Remakes (kein Standbild davon).

## 4. Block D – Maus (`s7_84`–`s7_106`)

`s7-5-maus-vorlauf`: Player 1 Maus (Herb 5), Player 2 Tastatur; `A9BBFF56`, Player 1 links, Wind 60 ←.

- Klick auf Feld 2 der Waffenleiste (vorige Waffe) und auf H (Herb an) ergibt `s7_88`. Die Klicks gehen an das linke obere
  Pixel des Zeigers im Bild davor (Hotspot).
- Klick auf den Kopfzeilen-Namen (158, 3; Farbe 20 = Satz 1) öffnet die Panzerinfo (`s7_90` pixelgleich, R3-G2), ein Klick
  schließt sie; beide Tasten schießen, die Leiste `s7_91`, Klick auf Player 2 (280, 94; Farbe 21) setzt Ziel 2; `s7_93` und
  `s7_104` sind Bilder des Flugs (gleich bis auf den Schuss selbst zwischen zwei Bildpunkten).
- **#317 „Ziel des Leistenklicks nicht ablesbar“:** Der Klick auf „Player 1“ in der Leiste trifft Farbe 20 → Ziel Satz 1, der
  Schütze selbst (O9:0CE4 nimmt jeden lebenden Spieler, auch den eigenen). Das Video `s7_105` passt damit bis zum letzten Bild,
  mit Ziel 2 nicht (Test `The_bar_click_of_shot_3_targets_the_shooter`).
- **#317 „zweiter Namensklick ohne Panzerinfo“ (unsicher):** Auch beim zweiten Klick liegt unter dem Hotspot Farbe 20; das Remake
  öffnet die Panzerinfo. `s7_101` ist gleich dem Bildschirm nach dem Schließen: Hält der Klick über die nächste Abfrage von
  O9:0875 an, schließt O9:0040 das Fenster sofort. Ohne Video nicht beweisbar; kein Befund.

## 5. Block E – Blitz (`s7_110`–`s7_119`)

`s7-6-blitz-vorlauf`: Player 1 und 2 Tastatur, sechs Mr. Stupid. Vor der Runde kaufen die Computer (`ComputerShopping`, ohne
`Random`); `53F1D9E8`, Feld 4, 6, 5, 7, 1, 2, 3, 8, Wind 17 ←, Satz 3 (Player 5) beginnt.

- `s7_112` (erster Menschenzug nach zwei Computerschüssen) ist **pixelgleich**: Die Computer zielen mit `Random` wie im Original.
- **Waffe der Menschen (#318, 13.12.2026):** Beide Menschen schießen den **Lead Ball** (Waffe 0), nicht den Incinerator aus
  `s7_112`. Die Waffenleiste zeigt die gewählte Waffe rot (`WeaponBar`, O4:0000: DAC 100 + w rot, sonst weiß mit Bestand):
  In `s7_112` ist DAC 101 (Incinerator) rot; in `s7_113` wechselt Player 1 im Zug über die **Hand Grenade** zum Lead Ball:
  in den Bildern 834–882 ist DAC 101 weiß und DAC 111 (Hand Grenade, Waffe 11) rot, ab Bild 883 DAC 100 rot und DAC 111 wieder
  weiß (Überblendung von O4:0000; DAC 102–110 bleiben schwarz). Player 2 ebenso: Bilder 1142–1194 DAC 111 rot,
  ab 1195 DAC 100 rot (#325). Beim Abschuss (Flug ab Bild 955 bzw. 1261) ist DAC 100 rot. Die Kopfzeile bleibt 90°, 200. Die frühere
  Annahme „Incinerator 90°/200“ war falsch; die Abweichung ab Bild 1019 (Krater um (162, 82) statt eines Pixels, stehender
  Überhang) kam nur daher. **Kein Befund gegen Core.**
- Mit dem Lead Ball 90°/200 in jedem Menschenzug passt die **ganze Runde**: `s7_113` (ab Bild 365 bis zum letzten Bild 1341),
  `s7_114` (bis 1121), `s7_115` (bis 1105), `s7_116` (bis 2000) und `s7_119` (bis Bild 1581, danach die Wertung) enden je auf
  einem Remake-Bildschirm, in Reihenfolge. Bilder ohne Partner liegen zwischen zwei Bildschirmen: Flüge (höchstens 439 Pixel),
  Todesexplosionen (bis 4587 Pixel in `s7_116` Bild 940, zwischen zwei Bildschirmen derselben Explosion), der Einschlag nach dem
  Blitz (bis 530 Pixel) und der **Blitz** selbst (ZMBV-Bilder 965–975 von `s7_119`, bis 317 Pixel, zwischen den Bildschirmen
  davor und danach). Die Bolzen beider Blitze (#325): der erste hat im Remake 3 Bolzen, der zweite 1 (je ein Bildschirm mit
  DAC 200/201); im Video bauen die Bilder 965–967, 969–972 und 973–976 die drei Bolzen des ersten auf, 1566–1569 den des
  zweiten, kein anderes Bild von `s7_119` hat ein Pixel in DAC 200/201. Jedes Bolzenpixel dieser Bilder liegt in derselben
  Farbe auf dem Pfad des zugehörigen Remake-Bolzens (`Bolts_of_both_lightnings_lie_on_the_remake_paths_in_s7_119`). Danach stimmt das Feld wieder überein; Blitz und Zufall laufen also wie im Original. Zwei Blitze, Mr. Stupid
  Player 3 gewinnt.
- Die Wertung 2 of 20 ist **pixelgleich**: `s7_117`, `s7_118` (Zeiger bei (160, 100)) und das letzte Bild von `s7_119`.
- Gegenprobe: mit dem Incinerator statt des Lead Balls oder mit `Lightning` x₀ = `Random(300) + 11` wird der Rundentest rot.
  Der Bolzentest wird rot mit x₀ = `Random(300) + 11`, mit `Random(8) + 2` Bolzen und mit Randfarbe 200 statt 201 rechts.

## 6. Übersicht und Restlücken

| Block | Bilder verglichen | Videos verglichen | nicht verglichen |
|---|---|---|---|
| B | 17 von 22 | 10 von 10 | `s7_16` (Game Options), `s7_17`–`s7_20` (Vorlauf) |
| C | 16 von 21 | 12 von 12 | `s7_48` (Game Options), `s7_49`–`s7_52` (Vorlauf-Einkäufe) |
| D | 19 von 22 | 4 von 4 | `s7_81` (Game Options), `s7_82`, `s7_83` (Vorlauf-Einkauf) |
| E | 5 von 8 | 5 von 5 | `s7_107` (Game Options), `s7_108` (Spielerauswahl), `s7_109` (Vorlauf) |

Vorlaufbilder vor dem Speichern zeigen einen Stand, den der Spielstand nicht enthält (ein Spiel früher); für Game Options und
Spielerauswahl gibt es noch keinen Bildtest mit Originalbildern. Alles in #318 (Nr. 2); Block E ist seit 13.12.2026 vollständig
verglichen (#318 Nr. 1).

## 7. Tests

`tests/BombRedone.UI.Tests/Screens/`: `PlayfieldShieldS7SessionTests` (B), `PlayfieldGuidanceS7SessionTests` (C),
`PlayfieldMouseS7SessionTests` (D), `PlayfieldLightningS7SessionTests` (E), `MenuScreensS7Tests` (Wertung der Spielstände,
Speichern-Dialoge), Hilfen `PlayfieldS7Saves`, `S7Pictures`.
