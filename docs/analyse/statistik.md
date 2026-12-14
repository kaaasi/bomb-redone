# Analyse `statistik` – Statistik eines Spielers und eines Teams, Dialog „# TO ADD:“

Spur `statistik`, Runde 6 (Stand 14.12.2026, Claude Opus 5.5). Eigene Beschreibung mit Fundstellen, kein Produktcode. Adressen wie in
[re-grundlagen.md](re-grundlagen.md) (`On:Ofs` = Overlay n, `Seg:Ofs` = Segment des Ladebilds, `DS:xxxx` = Datensegment `14D5`;
`BOMB.OVR`-Offset = `0x08A8C` + Offset in O3). Wertung und Teamwertung selbst: [../anforderungen/wertung-einkauf.md](../anforderungen/wertung-einkauf.md) §5, §7.

**Beleg für jede Aussage:** die Probe `tools/reverse-engineering/statistik.py` führt die Wertung `O3:5AEF` bzw. die Teamwertung
`O3:6696` im Emulator von `feld.py` mit einer Tastenliste aus (Sätze wie `folge.py`, dazu +68h, +6Ch, +6Eh, +70h, Namen, Steuerung,
Teamnamen) und hält an jeder Tastenwartung Bildschirm und DAC fest (Kürzel ST1–ST12 unten, Fälle in `CASES`, Nummern in eckigen
Klammern):

```bash
python3 -I tools/reverse-engineering/statistik.py befunde   # 5 Codebereiche (SHA-256), Ergebnis zum Head: 5 von 5 ok
python3 -I tools/reverse-engineering/statistik.py cases     # 19 Fälle -> analyse/statistik/cases.json und screens/ (etwa 80 s)
python3 -I tools/reverse-engineering/statistik.py strings   # Str(a/b[*100]:w:d) der Laufzeit, 7865 Werte (etwa 60 s)
python3 -I tools/reverse-engineering/statistik.py csharp    # Testdaten (nur Werte und Prüfsummen) für die C#-Tests
```

Tasten: `Crt.KeyPressed` bei leerem Puffer ist eine Wartung; die Probe legt dann die nächste Taste des Falls in den Puffer. Die
Statistiken leeren den BIOS-Puffer selbst (`0040:001A` := `0040:001C`); die Probe leert ihren dort mit. Keine Maus (INT 33h Reset
antwortet 0): die Mauswege stehen unten nach der Disassembly, ohne Probe.

## Ablauf und Fundstellen

| Was | Prozedur | Datei |
|---|---|---|
| Statistik eines Spielers (Satz n) | `O3:2508`, Texte ab `O3:2474` | `BOMB.OVR 0x0AF94` |
| Statistik eines Teams (Teamnummer) | `O3:2C8B`, Texte ab `O3:2C06` | `BOMB.OVR 0x0B717` |
| Dialog „# TO ADD:“ | `O3:5717`, Zeichen mit Cursor `O3:5443`, ohne Cursor `O3:5587`, Mengen `O3:5694`–`56F7` | `BOMB.OVR 0x0E1A3` |
| Aufruf aus der Wertung (Tasten, Maus) | `O3:61F2–6357`, `O3:6379–65AD` | `BOMB.OVR 0x0EC7E` |
| Aufruf aus der Teamwertung | `O3:7288–7467` | `BOMB.OVR 0x0FD14` |
| `Str(Real:w:d)` | `12CE:1BDE` → `12CE:181B` (Ziffern `12CE:1913`, Zehnerpotenz `12CE:1A88`, ×10 `12CE:1B14`) | `BOMB.EXE` |

## Befunde

- **ST1 – Aufruf.** In der Wertung öffnet Ziffer 1..9, 0 = 10 (`Val` des Zeichens, `O3:620A`) die Statistik von **Satz** n, wenn
  n ≤ Spielerzahl (`DS:47DA`); die Wertung hat die Sätze vorher sortiert, Satz n ist Zeile n. Größere Ziffern tun nichts, die Wertung
  wartet weiter [2]. Nach der Statistik wartet die Wertung weiter (kein Weiter) [0, 1]. Maus: Zeile (45 < x < 275, top + 12 + 10i ≤
  y < top + 22 + 10i) wartet auf das Loslassen beider Knöpfe, öffnet die Statistik und wartet danach erneut auf das Loslassen. In der
  Teamwertung öffnet die Ziffer die Statistik des sortierten Platzes (`[bp−126h + 2n]`, eine Teamnummer), auch eines leeren
  Platzes, wenn n ≤ Spielerzahl [14 Platz 5, 16 Ziffer 0 bei 4 Spielern].
- **ST2 – Fenster der Spielerstatistik** (`O3:2508`): Maus aus, `GetImage(78, 28, 242, 172)` in neuen Speicher (`GetMem(184Fh)`),
  `O10[5]`(Satz, 100) setzt DAC 19 + n auf die volle Spielerfarbe (in der Wertung schon gesetzt, das DAC ändert sich in keinem Fall).
  Nur bei Team Play (`DS:E8BC`): SmallFont 1, `SetUserCharSize(1,1,1,1)`, Ausrichtung mittig/oben, Farbe 19 + n, Kasten
  `U431:02A7(2, 180, 84, 195; 18, 15, 17)` und darin der Teamname (Team `+66h`) bei (42, 181) [3]. Dann Kasten (80, 30)–(240, 170)
  (18, 15, 17), dieselbe Schrift, Name (`+01h`) in Farbe 19 + n mittig bei (160, 33), Linie `UCC8:09E4` (80, 47)–(240, 47) in Farbe 0.
- **ST3 – Zeilen der Spielerstatistik.** Beschriftung Farbe 0, links/oben bei x = 84, y = 46 + 10k: „Type:“, „Score:“, „Cash:“,
  „Wins:“, „Hits:“, „Kills:“, „Shots:“, „Accuracy:“, „Kills per Round:“, „Kill Rate:“, „Fatalties:“ (so geschrieben), „  per
  Round:“. Werte rechtsbündig/oben bei x = 236, Farbe 14 für die ersten zehn, Farbe 4 für die letzten zwei:

  | Zeile | Wert |
  |---|---|
  | Type | Steuerung `DS:E5A6 + 2n`: 1 „Human (K)“, 2 „Human (M)“, 3 „Computer“; anders bleibt der Puffer (kommt nicht vor) |
  | Score / Cash | `IntToStr(+13h)` / `IntToStr(+13h − +17h)` (LongInt) |
  | Wins, Hits, Kills, Shots | `IntToStr` der Worte +6Ah, +6Ch, +6Eh, +70h |
  | Accuracy | Shots = 0: „Undefined“, sonst `IntToStr(Trunc(Hits / Shots · 100))` + „%“ (Real48) |
  | Kills per Round | `Str(Kills / DS:47E2 : 5 : 2)` (Spielnummer, nicht gespielte Spiele) |
  | Kill Rate | Shots = 0: „Undefined“, sonst `Str(Kills / Shots · 100 : 3 : 0)` + „%“ |
  | Fatalties / per Round | `IntToStr(+68h)` / `Str(+68h / DS:47E2 : 5 : 1)` |

  Die Probe zeigt „Undefined“ [0 Satz 2 und 3], negative Punkte und Cash [0, 1], `123456789` [1] und Zeilen breiter als der Kasten.
  +68h ist die Rundensumme (100 − Energie am Rundenende, `runde.md`), +70h die Zahl der Züge (`feld.md`).
- **ST4 – Teamstatistik** (`O3:2C8B`, Argument Teamnummer): erst je Mitglied (Sätze 1..Spielerzahl mit `+66h` = Team, k = 0, 1, …)
  `O10[5]`(Satz, 100) und ein Kasten `(x − 29, y)–(x + 29, y + 15)` (18, 15, 17) mit x = 64k + 32, y = 3, ab k = 5 x − 320 und
  y = 181; darin der Name in Farbe 19 + Satz bei (x, y + 1), mittig/oben, vorher hinten gekürzt, bis `TextWidth` < 60 [15:
  „WWWWWWWWWW“, „Kenneth Mo“]. Dann Kasten (80, 30)–(240, 170), Teamname (`DS:4838 + 35h·t`) Farbe 10 bei (160, 33), Linie wie ST2.
  Beschriftung wie ST3, aber „Players:“, „Score:“, „Computer:“ statt „Type:“, „Score:“, „Cash:“. Werte aus den Summen des Teamsatzes
  (`O3:6696` füllt sie, `wertung-einkauf.md` §7): Players = `+0Fh`; Score = `IntToStr(Trunc(+11h))`; Computer = `+0Eh` ≠ 0 „YES“,
  sonst „NO“ (auch „YES“ für leere Teams, `O2:360F`); Wins = `Str(+1Dh:3:1)` (mittlere Siege); Hits, Kills, Shots = `Str(…:3:0)` der
  Summen +23h, +29h, +2Fh; Accuracy, Kills per Round, Kill Rate wie ST3 mit den Summen (Shots = 0 als Real-Vergleich); Fatalties =
  `Str(+17h:5:1)` (Rundensumme **je Mitglied**), per Round = `Str(+17h / DS:47E2 : 5 : 1)` [14–16]. Leerer Platz: alles 0,
  „Undefined“, Computer „YES“ [14].
- **ST5 – Ende der Statistik.** Warten auf Taste (`KeyPressed`, die Taste bleibt ungelesen) oder Mausknopf, dann auf das Loslassen
  beider Knöpfe, **BIOS-Tastenpuffer leeren** (jede Taste, auch Enter, wirkt nicht weiter in der Wertung [0]), Maus aus. Spieler:
  `UCC8:00CC(0, 178, 86, 197)` aus dem Hintergrund der Wertung `DS:E5BC` – **immer**, auch ohne Team Play – und `PutImage(78, 28)`.
  Bei 10 Spielern liegt der Knopf „Add“ (58..112 × 168..182) im Bereich: **die Statistik löscht seinen unteren Rand** [1: Wertung
  vorher `45a9…`, nachher `d3ed…`]. Team: je Mitglied `UCC8:00CC(x − 32, y − 2, x + 32, y + 17)` aus `DS:E5BC`, dann `PutImage`.
- **ST6 – Dialog „# TO ADD:“** (`O3:5717`, aus der Wertung über `A`/`a` oder den Knopf „Add“, Maus vorher aus): Text `s` (String[255])
  leer, `GetImage(128, 83, 192, 117)`, Kasten (130, 85)–(190, 115) (18, 15, 17), SmallFont aus der Wertung, Farbe 5, links/oben
  „# TO ADD:“ bei (133, 85); Eingabefeld (135, 100)–(185, 110) (18, 17, 15 – Licht und Schatten getauscht), Ausrichtung links/mittig,
  Farbe 0. `s` wird mit Leerzeichen auf drei Zeichen gefüllt, die Länge 1, Position p = 1.
- **ST7 – Zeichen und Cursor.** Zeichen i steht bei (138 + 6(i − 1), 104). Zeichen mit Cursor (`O3:5443`): Rechtecke
  (x − 1, 100)–(x + 4, 110), (x, 101)–(x + 3, 109), (x + 1, 102)–(x + 2, 108) in Farbe 18 (`UCC8:0031`), Zeichen in Farbe 0,
  dann `UCC8:00CC(x − 1, 109, x + 4, 110)` aus `DS:E5BC`: **der Cursor ist ein Stück Hintergrund der Wertung**. Ohne Cursor
  (`O3:5587`): dasselbe ohne das Kopieren [4–12].
- **ST8 – Tasten des Dialogs** (Wiederholung bis Enter oder Esc):
  - Rücktaste (#8), p > 1: `s[p − 1]` und `s[p]` := Leerzeichen, p − 1;
  - Ziffer: `s[p]` := Ziffer, p + 1, Länge mindestens p + 1;
  - Enter oder Esc: Ende – **Esc bricht nicht ab**, beide übernehmen [5];
  - Pos1: alle Zeichen von hinten mit und ohne Cursor neu gezeichnet, dabei p rückwärts bis 1; `s` := zwei Leerzeichen, **ohne**
    neues Zeichnen [8, 11];
  - Entf: `s[p]` := Leerzeichen; Ende: p := Länge; Links (`DS:3719` = 4Bh): p > 1 → p − 1; Rechts (`DS:3718` = 4Dh): Länge > p → p + 1;
  - alle anderen Tasten nichts [10].
  Nach jeder wirksamen Taste: p höchstens 3, Länge höchstens 3, Zeichen an der alten Stelle ohne, an der neuen mit Cursor. Die vierte
  Ziffer überschreibt die dritte („1234“ → 124 [5]).
- **ST9 – Übernahme.** Am Ende werden hinten Leerzeichen und #0 abgeschnitten, dann `Val(s, n, DS:4742)` und `DS:E8A6` += n
  (Spiele der Schlacht). Führende Leerzeichen liest `Val` (Pos1, dann „0“ → 0 [11]); ein Leerzeichen innen ist ein Fehler, n = 0
  („1 3“ [7]); nichts eingegeben → 0 [5 Esc]. Größte Eingabe 999 [10]. `PutImage(128, 83)`, Speicher frei.
- **ST10 – Wertung nach „Add“** (`O3:6273–6355`): SmallFont 1, Farbe 6, mittig/mittig, `UCC8:0088`-Fläche (76, top − 17)–(244,
  top − 5) in Farbe 18, Titel neu bei (160, top − 13) mit der neuen Spielzahl [4, 6]; **der Knopf behält seine Aufschrift** („Exit“
  bleibt nach dem letzten Spiel stehen, auch wenn jetzt weitere Spiele folgen [6]). Danach `DS:4812` := Wert beim Eintritt in die
  Wertung (ST11). Die Wertung wartet weiter.
- **ST11 – Alle Computer nach dem letzten Spiel.** Die Wertung merkt sich `DS:4812` (`[bp−10Fh]`, `O3:5AF9`) und löscht es beim
  letzten Spiel (`O3:5B06`); zurück setzt sie es **nur nach „Add“**. Ohne „Add“ bleibt `DS:4812` = 0 und die anschließende
  Teamwertung hat Knöpfe und wartet auf eine Taste [17]; mit „Add“ ist `DS:4812` wieder 1 und die Teamwertung läuft nach 5 s weiter
  [18]. (`wertung-einkauf.md` §7 nennt `O3:6574` als Wiederherstellung beim Verlassen; das ist die Stelle nach dem Maus-„Add“.)
- **ST12 – `Str(Real:w:d)`** (`12CE:1BDE`, Probe `strings`): zwölf Ziffern der Zahl (Abschätzung der Zehnerpotenz aus dem Exponenten
  `(e − 80h) · 4Dh + 5` (oberes Byte), Skalierung mit Tabelle 10^(4k) und ×10, abgeschnittene Ziffern aus der Mantisse), dann
  **dezimal gerundet** an Stelle d + Exponent + 1 (Ziffer ≥ „5“ rundet auf). Exakte Hälften runden also so, wie die zwölf Ziffern
  liegen: 21/20 → „1.0“, 41/40 → „1.02“ (die Real48-Werte liegen knapp darunter), 1/8 → „0.13“; negative Werte, die auf 0 runden,
  behalten das Minus („-0“, „-0.0“). Breite w füllt links mit Leerzeichen. Prüfung über alle 7865 Werte der Probe (C#-Test mit
  Prüfsumme).

## Mausbedienung (ohne Probe)

Wertung (`O3:6379–65AD`, Mausposition `UDBD:022A/0256` nach `DS:4746/4748`): Zeile wie ST1; Knopf „Continue“/„Exit“ (135..185),
„Add“ (60..110) und „Save“ (210..260) zwischen bottom + 5 und bottom + 15, wirksam beim Drücken. „Add“ per Maus wie `A` (ST10).
Teamwertung: Zeile 1..n wie in der Wertung, Knöpfe ohne „Add“. Statistik und Dialog: jeder Mausknopf beendet die Statistik (ST5);
der Dialog liest nur Tasten.

## Umsetzung im Remake

- `Core/Battle/StatisticText` (ST12, Prüfsumme über alle 7865 Werte der Probe), `Core/Battle/StatisticValues` (ST3, ST4, Teamsummen
  wie `O3:6713–6A79`).
- `UI/Screens/StatisticScreen` (ST2–ST5) und `UI/Screens/StatisticAddDialog` (ST6–ST9) zeichnen in den Bildspeicher der Wertung
  bzw. Teamwertung und stellen ihn beim Schließen wie das Original wieder her; `ScoreScreen.ShowGames` (ST10);
  `ScoreBattleFlow` öffnet beides und setzt ST11 um (`BattleSequence.AddGames`).
- Tests: `StatisticProbeTests` (alle 19 Fälle, 64000 Pixel je Wartung bitgleich), `StatisticS7Tests` (`s7_20` pixelgleich bis auf
  den Mauszeiger), `StatisticTextProbeTests`, `ScoreBattleFlowTests` (Ablauf, ST11).
- Offen: Mauswege nur nach der Disassembly (keine Maus in der Probe); `[APPROX]` Zehnerpotenzen über 10^16 in `Str` (nicht nötig
  für die Werte der Statistik).
