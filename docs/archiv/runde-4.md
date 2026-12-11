# Runde 4 – Computer, Speichern und Laden (Entwurf 29.11.2026, abgeschlossen 11.12.2026)

Daten laut Überschrift der Base: R4-D1 bis R4-D3 entschieden 30.11.2026, R4-D4 bis R4-D7 30.11.2026, R4-B1 bis R4-B4 11.12.2026.
Die Statuszeile „11.12.2026 (Leitstelle): Runde 4 abgeschlossen …“ kam beim Archivieren hinzu.

| Ergebnis | Stand |
|---|---|
| Welle 1 | `computer-grund` #215 (Reviews #217, #220) – gemergt 30.11.2026 |
| Welle 2 | `computer-wurf` #225, `computer-sicht` #226 – gemergt 30.11.2026; alle sieben Computerarten bitgleich zur Probe |
| P3-Läufe | `p3-runde-4a` #243, `p3-runde-4b` #289 (Review #290) |
| Speichern/Laden | `tws-abgleich` #264 – gemergt 10.12.2026; Welle 3 `speichern` #273 (Autosave, Sichern, Laden, Boss-Taste), `bilder-s5` #272 – gemergt 11.12.2026 |
| Entscheidungen | R4-D1 bis R4-D7, R4-B1 bis R4-B4 (`entscheidungen.md`) |
| DOSBox-Aufnahme `runde-1` | Sitzungen 5 (A–E) und 6 (bomb-referenz #16–#18, #20–#22); Schrift 8×16 (#19) |

**In Runde 5 übernommen:** #291 (P3); Restlücke `s5_60` (Feld nach dem Todesbild, `analyse/bildvergleich-s5.md` §2); Zielwahl
per Maus und Zuordnung der Todesexplosionen (#260, nicht aufgenommen); Blitz `s5_98`ff. nicht nachstellbar; Ton (E5, 105 Aufrufe von
`Crt.Sound`, `analyse/re-grundlagen.md` §5).

## Plan und Status (Stand Rundenende)

Runde 3 abgeschlossen: [archiv/runde-3.md](runde-3.md) (Übernommenes oben in der Tabelle dort). Grundlagen: [analyse/runde.md](../analyse/runde.md)
§6.5/§6.6 (Computer), [formate/spielstand.md](../formate/spielstand.md) (Speichern, Laden, „Benötigte Originalstände“), R1-D3, #71.
Spuren und Startaufrufe schneidet die Leitstelle nach den Entscheidungen; Regeln wie Runde 3.

### Entscheidungen der Runde (Vorlage Leitstelle 29.11.2026; entschieden vom Nutzer 30.11.2026: wie empfohlen)

**R4-D1 – Umfang – entschieden: A (Nutzer 30.11.2026).** Problem: offen sind sieben Computerarten (`runde.md` §6.5, §6.6 offen: Schussprotokoll, Sichtlinien), Speichern
(Autosave, Dialog `O3:46DE`) und Laden samt Abgleich der Stände Nr. 2–8, Ton (E5) und der Bildvergleich der Sitzung-4-Punkte 6–12.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Computer (alle Arten) und Speichern/Laden; Ton in Runde 5 | Partie wie im Original ohne Ton; beide Teile je per Probe prüfbar | zwei große Bereiche, Speichern wartet auf Sitzung 5 |
| B: nur Computer | eine Baustelle, unabhängig von Aufnahmen | Spielstände bleiben eine weitere Runde offen |
| C: nur Speichern/Laden und `tws-abgleich` | klein, schließt R1-D3 | hängt ganz an Sitzung 5 |
| D: A + Ton | erste vollständige Fassung | drei Bereiche, Ton ohne Vorarbeit (E5: nur Gerüst) |

Empfehlung: **A**.

**R4-D2 – Reihenfolge, solange Sitzung 5 fehlt – entschieden: A (Nutzer 30.11.2026).** Problem: Die Stände Nr. 2–8 kommen vor der Speichern-Spur (Nutzer 29.11.2026);
Computer brauchen keine Aufnahme.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Welle 1 Computer (Probe bitgleich wie Runde 3) sofort nach Go; `tws-abgleich`, dann Speichern/Laden nach Ablage der Sitzung 5; Bildvergleich Punkte 6–12 als Folgespur | Runde läuft ohne Warten, Reihenfolge wie vom Nutzer gewünscht | Speichern-Teil hängt am Termin der Aufnahme |
| B: Speichern gegen die Probe (Emulator schreibt `*.TWS`) sofort, Abgleich der Stände nachträglich | nichts wartet | widerspricht „Stände vor der Speichern-Spur“ |
| C: alles erst nach Sitzung 5 | ein Durchgang mit Bildern | Runde wartet auf den Nutzer |

Empfehlung: **A**.

**R4-D3 – Zuschnitt der Computer – entschieden: A (Nutzer 30.11.2026).** Problem: sieben Arten teilen Zielwahl und Schussprotokoll (`DS:4A80`), unterscheiden sich in
Zielen und Einkauf.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: eine Spur `computer-grund` (Gemeinsames, Einkauf, eine Art) und danach parallel zwei Spuren für die übrigen Arten | Gemeinsames einmal, dann parallel | zwei Wellen |
| B: eine Spur für alle Arten | ein Review | sehr lang, Fortsetzungsgrenze 3 knapp |
| C: je Art eine Spur, sofort parallel | schnell | gemeinsamer Code mehrfach, Konflikte |

Empfehlung: **A**.

**R4-D4 – Art in `computer-grund` – entschieden: D (Nutzer 30.11.2026).** Problem: R4-D3 = A nennt „eine Art“; die Wahl
bestimmt, wie viel Gemeinsames Welle 1 schon gegen die Probe belegt (`runde.md` §6.5: Zielwahl, Schussprotokoll `DS:4A80`,
Hilfsobjekt, Sichtlinie).

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Mr. Stupid (C3) | kleinste Planung, kein Schussprotokoll; Welle 1 bleibt kurz, Fokus auf Gemeinsamem, Einkauf, Anbindung | Schussprotokoll und Zielwahl über ein Ziel werden erst in Welle 2 gegen die Probe belegt |
| B: Lobber (C4) | belegt Schussprotokoll, Ziel +0Ch, Zielwahl `0129:01A6` gleich mit | länger (Interpolation, `[APPROX]` `12CE:0AB8`, Kreis/Kreuze im Bild); Fortsetzungsgrenze knapp |
| C: Rifleman (C5) | belegt Sichtlinie, die Lob & Shoot und Wind Master wiederverwenden | Sichtlinie zeichnet und löscht im Bild – Anbindung an UI schon in Welle 1 |
| D: Mr. Stupid, Hilfsobjekt-Mechanik (C6: Init mit `Random(4)`, 12h Byte kopieren) synthetisch mit Mr. Stupid als Hilfsobjekt | wie A, und Welle 2 braucht für Lob & Shoot/Wind Master kein Gemeinsames mehr | Mechanik ohne echte Hilfsart nur synthetisch geprüft |

Empfehlung: **D**.

### Welle 1 (eigenes Go)

#### Spur `computer-grund` – Gemeinsames der Computer, Einkauf, Mr. Stupid (R4-D3 = A, R4-D4)

- **Ziel:** Computer spielen ganze Runden wie im Original, zunächst als Mr. Stupid; Grundlage für die übrigen sechs Arten in Welle 2.
- **Inhalt:** `Core/Computer` (neu) nach `runde.md` §6.5: Intelligenzobjekt `0129` mit den Feldern +02h–+0Eh, Init `0129:0000` (C1),
  Befehlsumsetzung `0129:01D0` (C2, ein Befehl je Aufruf, Schritte 100/10/1), Übergaben `0129:018D` (Einkauf) und `0129:01A6`
  (Ziel an die Zielwahl §6.4), Arten über Konstruktor/Zielmethode (VMT +4), Hilfsobjekt-Mechanik (R4-D4 D), Mr. Stupid (C3);
  Anlegen der Intelligenzen `DS:3BE8` (Spielbeginn, Spielerauswahl inkl. Zufallsart, Stand-Felder wie `SavedGameIntelligence`).
  **Einkauf der Computer** `O3:0E1F` mit +0Eh und „Computers Can Buy“ `O3:0F3B` (`Shop`/`BattleRecords` bisher `[APPROX]`).
  **Zufallsaufrufe zwischen zwei Runden** (`RoundSequence` `[APPROX]`). Anbindung: Computerzweig in `TurnSession` (Eingabe ohne
  Warten, Zielwahl) statt `NotSupportedException`, Schussprotokoll `DS:4A80` lesbar für Welle 2, Desktop: Partie Mensch gegen
  Computer. Übrige sechs Arten bis Welle 2: eindeutige `NotSupportedException` mit Verweis, keine stille Ersatzart.
- **Teile:** 1. Probe `tools/reverse-engineering/computer.py` mit Originaldaten (Emulator wie `zug.py`/`tod.py`: Init `0129:0000`
  samt `Random(4)`, `01D0`, Mr. Stupid, Einkauf der Computer, Zufall zwischen Runden; Ergebnis in `docs/analyse/computer.md`); 2. `Core/Computer` Gemeinsames + Mr. Stupid bitgleich
  zur Probe; 3. Einkauf der Computer, Zufall zwischen Runden; 4. Anbindung an Zug und Runde, ganze Runden mit Computern;
  5. Desktop und Bildschirme (Computerzug ohne Warten, `PlayfieldRound*`/`PlayfieldTurn*` `[APPROX]` entfernen; MIRV-Wahl der
  Computer ohne Dialog nur mit Beleg aus der Disassembly, sonst `[APPROX]` mit Begründung behalten, `AGENTS.md` §2.10).
- **Branch / Base:** `paket/computer-grund` von `main` `dfe4803ece5954e2564c8f34713d9a2300298764`.
- **Dateien:** `src/BombRedone.Core/Computer/*` (neu), `tests/BombRedone.Core.Tests/Computer/*` (neu),
  `tools/reverse-engineering/computer*` (neu), `docs/analyse/computer.md` (neu); Erweiterungen in `Core/Turn/*`, `Core/Round/*`,
  `Core/Battle/*`, `Core/Economy/*`, `Core/Setup/*`, `Core/Playfield/RoundSequence.cs`, `UI/Screens/Playfield*`,
  `UI/Screens/PlayerSelect*`, `UI/Screens/ScoreBattleFlow.cs` (Einkauf der Computer ohne `ShopScreen`), `UI/Screens/ShopScreen.cs`
  (nur bei Bedarf), `src/BombRedone.Desktop/*` und deren Tests; `docs/analyse/runde.md` nur §6.5/§6.6 (Korrekturen
  mit Beleg); `src/BombRedone.Tools/Program.cs` höchstens eine Registrierungszeile. Probe-Maschine `feld_cpu.py`/`feld_machine.py`
  nur minimal mit Begründung im PR.
- **Abnahme:** (1) Planung und Befehlsfolge von Mr. Stupid bitgleich zur Probe samt `RandSeed` für feste Startwerte, alle
  Wandarten, Bestände mit und ohne Waffen 1..4, Kraftbegrenzung 10 · Energie; (2) `01D0` je Befehl 1–8 und Schrittweiten gegen die
  Probe; (3) Hilfsobjekt-Mechanik: `Random(4)` im Init gegen die Probe; Kopie der ersten 12h Byte und Rückkopie synthetisch, Kopplung
  bis Welle 2 `[APPROX]` (Mr. Stupid ist im Original nie Hilfsobjekt); (4) Einkauf der Computer mit/ohne
  „Computers Can Buy“ bitgleich; (5) ganze Runden mit Computern (auch nur Computer) mit festem Startwert bis Rundenende samt
  `RandSeed` gleich der Probe, ebenso der Übergang zur nächsten Runde; (6) `[APPROX]`-Stellen zu Computern in `RoundSequence`,
  `BattleRecords`, `BattleSequence` (ohne Autosave, bleibt bis Speichern), `PlayfieldRoundScreen`, `PlayfieldTurnScreen` aufgelöst
  oder begründet; `NotSupportedException` in `TurnSession` für Mr. Stupid entfernt, Hinweise in `Shop` bereinigt; (7) Tests ohne
  Originaldaten synthetisch; Desktop-Partie gegen Mr. Stupid läuft bis zum Endergebnis.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

### Welle 2 (nach Merge von `computer-grund`, eigenes Go; Vorlage Leitstelle 30.11.2026)

Grundlage: [analyse/computer.md](../analyse/computer.md) (Probe `computer.py`, §8 offen), `runde.md` §6.5/§6.6. Abhängigkeiten der Arten: Lob & Shoot
plant mit Hilfsobjekt Rifleman (Wand 1–3) bzw. Lobber, Twanger (`0129:2200`) ohne Wand 1–3 mit Hilfsobjekt Rifleman (nach R4-D7).

**R4-D6 – Zuschnitt der übrigen sechs Arten – entschieden: A (Nutzer 30.11.2026).** Problem: R4-D3 = A sieht zwei parallele Spuren vor; Lob & Shoot braucht
Lobber **und** Rifleman, die Arten zeichnen ins Bild (Kreis/Kreuze, Sichtlinien, Zielkreuz).

| Option | Vorteil | Nachteil |
|---|---|---|
| A: `computer-wurf` (Lobber, Windless Wit, Twanger) und `computer-sicht` (Rifleman, Wind Master, zuletzt Lob & Shoot nach Merge von `computer-wurf`, sonst Teil blockiert) | zwei Themen (Schussprotokoll/Wurfgleichung gegenüber Sichtlinien), Lob & Shoot ohne eigene Spur | letzter Teil von `computer-sicht` wartet ggf. auf den Merge von `computer-wurf` |
| B: wie A, Lob & Shoot als kleine dritte Spur nach Merge beider | keine Wartezeit in einer Spur | dritter Lauf und drittes Review für wenig Code |
| C: `computer-ziel` (Lobber, Rifleman, Lob & Shoot) und `computer-wurf` (Windless Wit, Twanger, Wind Master) | Lob & Shoot ohne Abhängigkeit über Spuren | Wind Master braucht Rifleman aus der anderen Spur; erste Spur deutlich größer |
| D: eine Spur für alle sechs | keine Abhängigkeit, ein Review | lang, Fortsetzungsgrenze 3 knapp, widerspricht R4-D3 = A |

Empfehlung: **A**.

**R4-D7 – Twanger/Wind Master vertauscht – entschieden: A (Nutzer 30.11.2026).** Die Probe beider Spuren belegt: `0129:2200`
(Twanger) plant mit Sichtlinien und Hilfsobjekt Rifleman (Text C9 in `runde.md` §6.5), `0129:1B60` (Wind Master) mit der
Wurfgleichung samt Wind (Text C8); Optionen in `computer.md` §9.4/§10.5. **Tausch:** Wind Master zu `computer-wurf`, Twanger zu
`computer-sicht`; in den Spurabschnitten unten eingearbeitet.

#### Spur `computer-wurf` – Lobber, Windless Wit, Wind Master (R4-D7)

- **Inhalt:** Lobber (C4: Ziel +0Ch, Zielwahl Schüsse 1/2 und ab 3 über das Schussprotokoll `DS:4A80`, Interpolation, Begrenzung
  `12CE:0AB8` – auflösen oder `[APPROX]` mit Beleg der Suche, Kreis um das Ziel und Kreuze, Wiederherstellen aus `DS:E5BC`); Windless
  Wit (C7: Zielwahl, Zielkreuz, bis 41 Versuche, Tabelle `0B25:00BD`); Wind Master (`1B12`/`1B60`, Text C8 in `runde.md` §6.5: Winkel `Random(180)`, Wurfgleichung mit halber Schwerkraft und
  halbem Wind, Kraft auf ±32767 begrenzt; `computer.md` §9.4). Schussprotokoll über Runden (`computer.md` §8: im Original nicht geleert) gegen die Probe. P3-2 (#219, Ziel
  `0129:01A6`) mit dem Lobber abdecken (`Fixes #219`).
- **Grundlagen für Welle 2 (nur diese Spur, zuerst in Teil 1/2):** Zugang der Arten zu Schussprotokoll (`Core/Round` `ShotLog`), Wind,
  Gelände/Puffer über `ComputerContext`; Weg der Zeichenbefehle aus `Core` ins Bild (z. B. Zeichenereignisse am Kontext, `Core` kennt
  `UI` nicht) bis `PlayfieldTurnDriver`; Probe `computer.py` je Art erweiterbar machen (Zielmethode je Art statt `U129_STUPID_PLAN`,
  Generator mit Ausgabepfad je Spur). `computer-sicht` nutzt das und erweitert es nur.
- **Teile:** 1. Probe (Grundlagen oben, Erweiterung für diese drei Arten, Abschnitt in `computer.md`); 2. Lobber samt Zeichenweg; 3. Windless Wit, Wind Master;
  4. Bild (Kreis, Kreuze, Zielkreuz) und ganze Runden mit diesen Arten.
- **Abnahme:** Planung und Befehlsfolgen je Art bitgleich zur Probe samt `RandSeed` (alle Wandarten, mit/ohne Wind, Bestände,
  Lobber über mindestens drei Schüsse einer Runde und über zwei Runden); Zeichnen und Wiederherstellen pixelgleich zur Probe
  (Puffer `DS:E5BC`); ganze Runden mit je einer Art bis Rundenende gleich der Probe; #219 rot ohne Ziel-Übergabe.

#### Spur `computer-sicht` – Rifleman, Twanger, Lob & Shoot (R4-D7)

- **Inhalt:** Rifleman (C5: Wert je Spieler, Sichtlinie in Farbe i + 19 zeichnen und löschen, Winkel über `ArcTan`, Waffenwahl
  2..4/Laser); Twanger (`2192`/`2200`, Text C9 in `runde.md` §6.5: Sichtlinien mit Spiegelung `0129:2300`–`2D00` – auflösen,
  `runde.md` §6.6 –, Schuss über die Decke, ohne Wand 1–3 Hilfsobjekt Rifleman; `computer.md` §10.4/§10.5); Lob & Shoot (C6: Hilfsobjekt Rifleman bzw. Lobber, Kopie und Rückkopie jetzt gegen die Probe,
  `[APPROX]` der Hilfsobjekt-Mechanik aus R4-D4 auflösen).
- **Teile:** 1. Probe (Erweiterung für diese drei Arten, Abschnitt in `computer.md`); 2. Rifleman; 3. Twanger; 4. Bild
  (Sichtlinien) und ganze Runden; 5. Lob & Shoot – erst nach Merge von `computer-wurf` auf `main` rebasen; ist `computer-wurf` nicht
  gemergt, Teil blockiert (`spur-wartet`, Grund in der Übergabe).
- **Abnahme:** wie `computer-wurf` je Art; Sichtlinien zeichnen/löschen pixelgleich zur Probe; Hilfsobjekt (Init `Random(4)`, Kopie,
  Rückkopie) gegen die Probe für Lob & Shoot und Twanger.

**Beide Spuren:**

- **Branch / Base:** `paket/computer-wurf` bzw. `paket/computer-sicht` von `main` nach Merge dieses Plans.
- **Dateien:** je Art eigene Datei in `src/BombRedone.Core/Computer/` (`computer-wurf`: `Lobber.cs`, `WindlessWit.cs`, `WindMaster.cs`;
  `computer-sicht`: `Rifleman.cs`, `Twanger.cs`, `LobAndShoot.cs`); eigene Tests in `tests/BombRedone.Core.Tests/Computer/` und `tests/BombRedone.UI.Tests/Screens/`
  (Präfix der Art bzw. `ComputerWurf*`/`ComputerSicht*`, `PlayfieldComputerWurf*`/`PlayfieldComputerSicht*`); eigene generierte
  Testdaten `ComputerWurfProbeData.cs` bzw. `ComputerSichtProbeData.cs` (die bestehenden `ComputerProbeData.cs`/`ComputerRoundProbeData.cs`
  bleiben unverändert, außer `computer-wurf` muss sie wegen der Grundlagen neu erzeugen); Probe-Befehle je Art in
  `tools/reverse-engineering/computer_wurf.py` bzw. `computer_sicht.py`; Abschnitt in `docs/analyse/computer.md` (§9 `computer-wurf`,
  §10 `computer-sicht`, §8 nachziehen). UI-Helfer `UI/Screens/PlayfieldComputerWurf*` bzw. `PlayfieldComputerSicht*`.
  **Zuerst `computer-wurf`, `computer-sicht` erweitert nur (minimal, Begründung im PR):** `Intelligence.cs` (`computer-wurf` ersetzt den
  Zweig `PendingIntelligence` durch je eine Zeile je eigener Art und lässt `PendingIntelligence` für die übrigen; `computer-sicht` ergänzt
  nach dem Rebase), `ComputerContext.cs`, `UI/Screens/PlayfieldTurnDriver.cs` und übrige `PlayfieldTurn*`, `Core/Round/*` (Zugang
  Schussprotokoll), allgemeine Hilfen in `computer.py`. `ComputerKind.cs` bleibt unverändert (alle sieben Arten vorhanden). Rebase-Konflikte
  in diesen Dateien löst `computer-sicht`. Integrationsfolge: `computer-wurf` → `computer-sicht`.
- **Modell:** Claude Opus 5.5 je Spur. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

### Spur `p3-runde-4a` – gesammelte P3 (vorgezogen vor DOSBox-Sitzung 5, Nutzer 30.11.2026; `zusammenarbeit.md` §5 Punkt 5)

- **Inhalt:** #182 (Testlücke senkrechte Schrift, `GraphText`), #203 (`RowSplitMatcher` meldet den ältesten Schritt als Upper),
  #229 (`runde.md` §6.5: Texte C8/C9 vertauscht – Verweis auf `computer.md`), #232 (Wind Master/Windless Wit: Abbruch bei negativer
  Kraft und an der Grenze 10 · Energie), #233 (Zeichenweg `TurnSession` → `PlayfieldTurnView` über einen Zug), #234 (`[APPROX]` in
  `PlayfieldTurnView`: Reichweite der Wind-Master-Reste), #236 (zwei Zeichenwege `ComputerContext.Drawings`/`ISightLines`
  vereinheitlichen; gelingt das nicht originalgetreu ohne neue `[APPROX]`, nur dokumentieren und Issue offen lassen), #237 (Twanger:
  Gleichstand beim nächsten Ziel, erster gewinnt `0129:28CF`), #238 (Wand 4 Warp bei Rifleman/Lob & Shoot gegen die Probe), #239
  (`ComputerContext`-Kommentar, `PlanWithHelper`). Je Befund roter Test bzw. Mutation vor dem Fix, `Fixes #<nr>`.
- **Teile:** 1. #182, #203, #229; 2. #232, #237, #238 (Probe-Fälle in `computer_wurf.py`/`computer_sicht.py`); 3. #233, #234, #236,
  #239.
- **Branch / Base:** `paket/p3-runde-4a` von `main` nach Merge dieses Plans.
- **Dateien:** die von den Befunden genannten Dateien samt Tests; `tools/reverse-engineering/computer*.py` und deren generierte
  Testdaten; `docs/analyse/computer.md`, `docs/analyse/runde.md` (§6.5); keine Prozessdateien.
- **Abnahme:** jeder Befund mit rotem Test oder Mutation vor dem Fix belegt, danach grün; Probe-Daten bytegleich neu erzeugt;
  bestehende Probe-Tests unverändert grün.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.
- **Leitstelle (in diesem Plan-PR erledigt):** #210 (Archiv Runde 3), #214 (`AGENTS.md` §2.8), #102 (Hinweis für Welle 2 von Runde 2,
  erledigt).

### Spur `tws-abgleich` – Leser gegen die neuen Originalstände (R4-D2 = A; Go Nutzer 10.12.2026)

Grundlage: DOSBox-Sitzungen 5 und 6 im Referenz-Repo (kaaasi/bomb-referenz#16, #17, #18; `original/spielstaende/README.md`,
`bilder/runde-1/README.md`): Stände `s5-1` … `s5-7` (Nr. 1, 2, 5, 6, 7 der Liste in `formate/spielstand.md`), `s6-3-computer`,
`s6-4-teams` (Nr. 3, 4; ersetzen `s5-3`/`s5-4`), Laden (Nr. 8) als Bilder.

- **Ziel:** `SavedGame` liest alle Originalstände; Abschnitt „Abgleich mit Originalständen“ in `formate/spielstand.md` deckt Nr. 1–8
  ab; belegte Felder sind typisiert, Unbelegtes bleibt roh. Grundlage für die Speichern-Spur.
- **Inhalt:** (1) Rundreise bytegleich und Länge nach der Formel für jeden neuen Stand, auch zehn Spieler, Computer (Steuerart 3,
  Intelligenzblock) und Team Play; `BOSS.TWS`. (2) Typisierte Werte je Stand gegen Bilder und README der Aufnahme (Tabelle wie Sitzung 3).
  (3) Beobachtungen klären, je mit Beleg (Bild, Stand, Disassembly): Satzreihenfolge Autosave/Dialog (Nr. 2), Intelligenzblock je Art
  gegen `Core/Computer` (`ComputerKind`, `SavedGameIntelligence`), Teamtabelle und Satz +66h (Nr. 4), Einkauf +2Ah..+5Dh, +13h/+17h
  (Nr. 5), globale Werte gegen abweichende Optionen (Nr. 6), Rundenwerte in `BOSS.TWS` (Nr. 7), Kandidaten +1Bh, +23h, `DS:47D8`,
  `DS:47E6`/`DS:47E8`. Was sich nicht belegen lässt, bleibt als Beobachtung stehen. Laden selbst (`O3:7847`, Verhalten nach dem Laden)
  gehört in die Speichern-Spur; die Bilder Nr. 8 hier nur zuordnen.
- **Teile:** 1. Rundreise und Länge aller Stände, Tests; 2. Werte gegen Bilder (Nr. 1, 2, 5, 6, 7); 3. Computer und Teams (Nr. 3, 4),
  `BOSS.TWS`; 4. Beobachtungen typisieren bzw. dokumentieren.
- **Branch / Base:** `paket/tws-abgleich` von `main` nach Merge dieses Plans.
- **Dateien:** `src/BombRedone.Formats/SavedGame*.cs`, `tests/BombRedone.Formats.Tests/SavedGame*.cs`, `docs/formate/spielstand.md`;
  lesend `Core/Computer/*` (Änderungen dort nur mit Begründung im PR, Abgleich der Arten). Keine Originaldaten ins Repo (Tests nur mit
  `[GameDataFact]` und dem Suchweg von `SavedGameOriginalTests`).
- **Abnahme:** alle neuen Stände bytegleich gelesen und geschrieben; je Stand mindestens die in der README der Aufnahme notierten
  Werte (Spielerzahl, Namen, Geld, Siege, Wind, Teams) als Test gegen den Leser; jede neu typisierte Größe mit Beleg und `[ORIGINAL]`;
  synthetische Tests ohne Originaldaten für neue Typen.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

### Welle 3 – Speichern/Laden und Bildvergleich (Go Nutzer 11.12.2026)

Zwei parallele Spuren. Grundlage: `analyse/runde.md` §1 (`O3:7847`, Autosave `O3:3B54`, Dialog `O3:46DE`), `re-grundlagen.md`
(Laden `O3:4D97`; Boss-Taste und Notsicherung „BOSS“ bei Speichermangel in Einheit `UC02`/`0C02`), `formate/spielstand.md` (Leser und Abgleich aus `tws-abgleich`), Aufnahmen Sitzung 5/6
(`bilder/runde-1/`, `original/spielstaende/` im Referenz-Repo). Integrationsfolge: `speichern` → `bilder-s5`.

#### Spur `speichern` – Autosave, Sichern, Laden, Boss-Taste

- **Ziel:** Speichern und Laden wie im Original; Partie lässt sich mitten in einer Schlacht sichern, beenden und fortsetzen.
- **Inhalt:** Probe `tools/reverse-engineering/speichern.py` (Emulator wie `folge.py`: `O3:3B54`, `O3:46DE`, `O3:4D97`, Boss-Taste und
  Sichern als `BOSS`, Verhalten nach dem Laden bis zum Wiedereinstieg in `O3:7847` samt `RandSeed`, T5c in `spielstand.md`);
  `SavedGame` aus dem Spielzustand bauen und in den Zustand zurückführen (Formats bleibt ohne Core-Abhängigkeit, Abbildung in Core);
  Autosave (`DS:4818`, Name und Zeitpunkt), Dialog „SAVE GAME“, Laden aus Menü und Wertung, Boss-Taste F10 (Schein-DOS, ESC sichert,
  Leertaste zurück; Probe prüft beide Wege: Taste und Speichermangel); Dateiablage im Spielordner über eine Schnittstelle (Core ohne Dateizugriff, `AGENTS.md` §4). Das Core-Abbild führt die **Rohbytes** des geladenen Stands mit (unbelegte Felder, Einkauf +2Ah..+5Dh, Fremdtext), damit Sichern
  nach Laden bytegleich ist; nicht rekonstruierbare Felder beim Sichern eines neuen Zustands sind je Feld `[APPROX]` mit Verweis auf
  `spielstand.md`; #266 (+24h Word) und #267 (`DS:47D8`) mit erledigen. `[APPROX]` in
  `BattleSequence` (Autosave) und die Lade-Abweichungen aus `spielstand.md` „Leser“ auflösen oder begründen.
- **Teile:** 1. Probe, Abschnitt `analyse/speichern.md`; 2. Zustand ↔ `SavedGame` (Core); 3. Autosave und Dialog; 4. Laden und
  Wiedereinstieg; 5. Boss-Taste, Bildschirme, Desktop.
- **Dateien:** `tools/reverse-engineering/speichern*.py` (neu), `docs/analyse/speichern.md` (neu), `src/BombRedone.Core/Save/*` (neu),
  `src/BombRedone.Core/Battle/*`, `src/BombRedone.Formats/SavedGame*.cs`, UI: neue Bildschirme `UI/Screens/Save*`, `Load*`, `Boss*`,
  Erweiterungen `ScoreBattleFlow.cs`, `MenuScreen.cs`; `src/BombRedone.Desktop/*`; Tests dazu (`tests/**/Save*`, `Load*`, `Boss*` und die
  der geänderten Dateien); `docs/formate/spielstand.md` (Abschnitte „Leser“, „Verhalten“). **Minimal, Begründung im PR** (Dateien von
  `bilder-s5`): Hook der Boss-Taste F10 in `UI/Screens/PlayfieldTurnDriver.cs`/`PlayfieldRoundScreen.cs` und `Core/Round/*`; lesender
  bzw. minimaler Zugriff auf `Core/Economy/*`, `Core/Setup/*`, `Core/Playfield/RoundSequence.cs`. Rebase-Konflikte in diesen Dateien löst
  `bilder-s5` (Integrationsfolge).
- **Abnahme:** (1) Sichern aus festem Zustand bytegleich zur Probe (Autosave, Dialog, `BOSS`; unbelegte Felder wie oben); (2) Laden jedes Originalstands
  (`s5-*`, `s6-*`, `ablauf1-*`, `frisch-*`) ergibt den Zustand der Probe samt `RandSeed`, danach Sichern bytegleich zur Datei; (3) Ablauf
  Laden → nächste Runde gleich der Probe; (4) Bildschirme Sichern, Laden, Boss pixelgleich zu den Bildern (Sitzung 5/6: Save-Dialog,
  Load-Auswahl, Ladebilder Nr. 8, Boss); (5) Tests ohne Originaldaten synthetisch; Desktop: sichern, beenden, laden, weiterspielen.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

#### Spur `bilder-s5` – Bildvergleich Sitzung-4-Punkte 6–12

- **Ziel:** Waffen, Gelände und Abläufe der Punkte 6–12 pixelgleich zu den Aufnahmen; Abweichungen als Befund mit rotem Test behoben
  oder begründet.
- **Inhalt:** wie `bilder-s4-feld`/`bilder-s4-zug` (Runde 3, Sitzungen `PlayfieldShotS4Session`): Zustand der Aufnahme nachstellen
  (README `bilder/runde-1/`, Abschnitt „Sitzung 5, Blöcke C und D“: Winkel, Kraft, Wind, Waffe, Gelände), rendern, mit dem Bild
  vergleichen. C6 Krater (`s5_53`–`s5_60`), C7 Erdrutsch (`s5_102`–`s5_112`), C8 Waffen 2–18 (`s5_36`–`s5_50`, `s5_58`, `s5_62`–`s5_70`;
  CRI und Sonic aus Videos als Einzelbilder), C9 Laser (`s5_71`–`s5_75`, `s5_119`–`s5_124`), C10 MIRV (`s5_76`–`s5_90`), D11 Lenkung
  (`s5_91`–`s5_97`), D12 Blitz, Tode (`s5_98`–`s5_101`, `s5_113`–`s5_118`, `s5_52`, `s5_61`). Lässt sich ein Zustand nicht nachstellen
  (Zufall, unbekannte Vorgeschichte), nur die nachstellbaren Teile vergleichen und das begründen. Offene Punkte aus #260 (Zielwahl
  per Maus, Zuordnung der Todesexplosionen) nur dokumentieren.
- **Teile:** 1. C6, C7; 2. C8; 3. C9, C10; 4. D11, D12; je Teil Befunde beheben.
- **Dateien:** Tests `tests/BombRedone.UI.Tests/Screens/*S5*` und `tests/BombRedone.Core.Tests/**/*S5*` (neu), Bericht
  `docs/analyse/bildvergleich-s5.md` (neu); Fixes mit rotem Test in `src/BombRedone.Core/Shot/*`, `Playfield/*`, `Round/*`, `Turn/*`,
  `UI/Screens/Playfield*`, `TankInfoWindow.cs`, `TargetSelectBar.cs`, `MirvSetupDialog.cs`, `WeaponPictures.cs`. Wertung und Einkauf
  (`Score*`, `Shop*`) nur vergleichen; ein Fix dort erst nach Merge von `speichern` (sonst Befund als Issue).
- **Abnahme:** je Bild ein Test (pixelgleich oder dokumentierte, begründete Abweichung mit `[APPROX]` bzw. Issue); jeder behobene Befund
  mit rotem Test vor dem Fix; Probe-Tests der Runden 2–4 unverändert grün.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

**Beide:** Branch `paket/speichern` bzw. `paket/bilder-s5` von `main` nach Merge dieses Plans.

### Spur `p3-runde-4b` – gesammelte P3 zum Rundenende

- **Inhalt:** #277 (Probefälle Autosave vor Sortierung, Energie 100 nach der Wertung, `speichern.py`), #278 (`DesktopGame.Load`:
  `IOException`/`FileNotFoundException` wie das Original melden, mit Beleg; ohne Desktop-Testprojekt Test über `Core`/`UI` – Auswahl →
  Lesefehler als Meldung – oder Begründung im PR, warum keiner möglich ist; lässt das Original den Weg offen, `AGENTS.md` §2.10), #283 (Test vorderer `Restore` in `PlayfieldRoundScreen`),
  #284 (Test rechte Strg für Mass Kill), #285 (veraltete Commit-Hashes in `analyse/bildvergleich-s5.md` und im Abschnitt „Status bilder-s5“ von `arbeitspakete.md`, dort
  auch die Reihenfolge „Teil 3 begonnen“; P3-5 – PR-Text von #272 – ist nach dem Merge nicht mehr behebbar und gilt als begründet
  erledigt), #236 (zwei Zeichenwege der Computer `ComputerContext.Drawings`/`ISightLines`: nach R4-B3 vereinheitlichen, wenn ohne neue
  `[APPROX]` möglich, sonst begründet schließen). Je Befund roter Test bzw. Mutation vor dem Fix, `Fixes #<nr>` im PR-Text.
- **Teile:** 1. #277, #278; 2. #283, #284, #285; 3. #236.
- **Branch / Base:** `paket/p3-runde-4b` von `main` nach Merge dieses Plans.
- **Dateien:** die von den Befunden genannten Dateien samt Tests; `tools/reverse-engineering/speichern*.py` und generierte Testdaten;
  `docs/analyse/speichern.md`, `bildvergleich-s5.md`, `computer.md`; `src/BombRedone.Desktop/*`; in `docs/arbeitspakete.md` nur die
  Abschnitte „Status p3-runde-4b“ und (für #285) „Status bilder-s5“; sonst keine Prozessdateien.
- **Abnahme:** jeder Befund mit rotem Test oder Mutation vor dem Fix belegt (#278 ggf. begründet, s. o.); `tools/pruefen.sh --schnell`
  mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`); Probe-Daten bytegleich neu erzeugt; alle Probe- und
  Bildtests der Runde unverändert grün.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.
- **Leitstelle (in diesem Plan-PR):** #282 (`AGENTS.md` §4, Ausnahme R4-B3), #259 (Namensregel: `<name>`, `<runde>`, Hinweis in den
  Kurzaufrufen, `CLAUDE.md`); #263 erledigt durch `tws-abgleich`; #268 per Daten-PR im Referenz-Repo. Danach Rundenende (Sammel-PR,
  Gesamtreview, Archiv).

### Zuständigkeit für gemeinsame Dateien (Runde 4)

- `AGENTS.md`, `CLAUDE.md`, `docs/prozess/*`, `docs/vorlagen/*`, `docs/entscheidungen.md`, `tools/pruefen*.sh`,
  `tools/originalschutz-selbsttest.sh`, `.gitignore`, `.github/*`, `tests/**/Support/`: allein die Leitstelle.
- Welle 1: alle unter „Dateien“ genannten Bereiche nur `computer-grund`.
- Welle 3: Dateien je Spur wie oben; `ScoreBattleFlow.cs`, `MenuScreen.cs`, `Core/Battle/*` nur `speichern`.
- Welle 2: eigene Dateien je Spur wie oben; gemeinsame nur minimal, Integrationsfolge `computer-wurf` → `computer-sicht`.
- `docs/arbeitspakete.md`: jede Spur nur ihr eigener Statusabschnitt.

### Status

- 29.11.2026: Runde 3 archiviert; Entwurf Runde 4.
- 30.11.2026: R4-D1 = A, R4-D2 = A, R4-D3 = A (Nutzer). Welle 1 geschnitten (Leitstelle); R4-D4 = D und Go für `computer-grund` (Nutzer).
- 30.11.2026: R4-D5 = C (Nutzer); `computer-grund` gemergt (#215, Reviews #217, #220). Welle 2 geschnitten; R4-D6 = A und Go für Welle 2 (Nutzer).
- 30.11.2026: R4-D7 = A (Nutzer): Wind Master zu `computer-wurf`, Twanger zu `computer-sicht`.
- 30.11.2026: `computer-wurf` (#225) und `computer-sicht` (#226) gemergt; alle sieben Arten fertig. P3-Lauf `p3-runde-4a` vorgezogen (Nutzer); `tws-abgleich`, Speichern/Laden nach DOSBox-Sitzung 5.
- 10.12.2026: DOSBox-Sitzungen 5 und 6 abgelegt (bomb-referenz#16–#18); `tws-abgleich` geplant, Go Nutzer.
- 11.12.2026: `tws-abgleich` gemergt (#264). Welle 3 `speichern` und `bilder-s5` geplant, Go Nutzer.
- 11.12.2026: `speichern` (#273) und `bilder-s5` (#272) gemergt; R4-B1..B3 entschieden. P3-Lauf `p3-runde-4b` geplant, danach Rundenende.
- 11.12.2026 (Leitstelle): `p3-runde-4b` gemergt (#289, Review #290); Runde 4 abgeschlossen und archiviert, Entwurf Runde 5.

### Status p3-runde-4b

- 11.12.2026: geplant (P3-Lauf zum Rundenende).
- 11.12.2026: Teil 1 begonnen (Claude Code, geplanter Lauf), Branch `paket/p3-runde-4b`, PR (Draft).
- 11.12.2026: Teil 1: #277 fertig (Probefall 42); #278 blockiert – Original meldet Lesefehler nicht (SP15), Entscheidung Nutzer (PR #289).
- 11.12.2026: Teil 2 fertig (#283, #284 Tests mit Mutation rot; #285 Hashes). Teil 3: #236 begründet geschlossen (`computer.md` §10.7).
- 11.12.2026: Fortsetzung 1: #278 nach R4-B4 (Meldung, zurück ins Hauptmenü, `SaveReadException`); alle Teile fertig, Review.

### Status speichern

- 11.12.2026: geplant (Go Nutzer).
- 11.12.2026: Teil 1 fertig (Probe `speichern.py`, `analyse/speichern.md` SP1–SP14), PR #273 (Draft).
- 11.12.2026: Teil 2 fertig (`Core/Save/SaveImage`, `SaveGlobals`; #266, #267 erledigt).
- 11.12.2026: Teil 3 fertig (`SaveSession`, Autosave und Dialog in `BattleSequence`, Löschen am Schlachtende).
- 11.12.2026: Teil 4 fertig (Laden aus dem Hauptmenü, `BattleSequence.Resume` ab der Wertung; Ablauf bis zur nächsten Runde gleich der Probe).
- 11.12.2026: Teil 5 teilweise (Fortsetzung 1): Dialoge Sichern und Laden pixelgleich, Anbindung Wertung, Menü und Desktop, `SaveBoss`; Boss-Bildschirm und F10 blockiert (Entscheidung Nutzer, PR #273).
- 11.12.2026: Teil 5 fertig (Fortsetzung 2, B1 = A, B2 = A): Boss-Bildschirm pixelgleich zu `s5_13`, F10 über allen Bildschirmen, 4:3 auf F12, Rundenreste im Desktop; Spur fertig – Review (PR #273).

### Status bilder-s5

- 11.12.2026: geplant (Go Nutzer).
- 11.12.2026: Teil 1 begonnen (Claude Code, geplanter Lauf), Branch `paket/bilder-s5`. C6 `s5_53`–`s5_59` pixelgleich, `s5_60` (Video) offen; C7 offen.
- 11.12.2026: Teil 1 fertig (Fortsetzung 1): C7 `s5_104`–`s5_112` pixelgleich, Videos `s5_60`, `s5_106`, `s5_108`, `s5_111` mit eigenem
  ZMBV-Leser verglichen; Restlücke `s5_60` nach dem Todesbild (Bericht §2).
- 11.12.2026: Teil 2 fertig (Fortsetzung 1): C8 `s5_36`–`s5_50`, `s5_62`–`s5_70` pixelgleich, Videos CRI und Sonic verglichen; Befund:
  Mass Kill (Strg+M, `s5_51`) fehlt im Remake (für Teil 4).
- 11.12.2026: Teil 3 begonnen (Fortsetzung 1): C9/C10 `s5_71`–`s5_80` pixelgleich (bis auf 1 Kopfzeilenpixel in `s5_80`, offener Befund),
  MIRV-Dialog `s5_81`–`s5_89`; Befund DAC bei offenem Fenster behoben. Offen: `s5_119`–`s5_124`.
- 11.12.2026: Teil 3 fertig (Fortsetzungen 1 und 2): C9/C10 `s5_71`–`s5_80`, `s5_119`–`s5_124` pixelgleich (Video `s5_122` verglichen),
  MIRV-Dialog `s5_81`–`s5_89`; Befund DAC bei offenem Fenster behoben; offen: Kopfzeilenpixel `s5_80`.
- 11.12.2026: Teil 4 fertig (Fortsetzung 2): Befund Mass Kill behoben (roter Test 3cb2c3a); `s5_51`, `s5_52`, `s5_61`, `s5_113`–`s5_118`
  pixelgleich (Partie B Runden 1 und 2 bis zum Ende), Zielwahlleisten D11; Blitz nicht nachstellbar. Offen: Desktop-Tasten für
  Mass Kill, `s5_60`-Restlücke, Kopfzeilenpixel `s5_80`.
- 11.12.2026: Fortsetzung 3: Rebase auf `main` nach #273; `s5_80` = B (R4-B3) umgesetzt, `s5_80` pixelgleich (gemeinsamer
  Bildschirmspeicher); Mass-Kill-Tasten in `DesktopGame`. Spur fertig – Review; offen nur die Restlücke `s5_60`.

### Status tws-abgleich

- 10.12.2026: geplant (Go Nutzer, keine Entscheidung nötig).
- 10.12.2026: Teil 1 begonnen (Claude Code, geplanter Lauf), Branch `paket/tws-abgleich`.
- 10.12.2026: Teile 1–4 fertig (#264, ein Lauf, Fortsetzungen 0 von 3); Ready for review.

### Status p3-runde-4a

- 30.11.2026: geplant (Nutzer: P3 jetzt schon).
- 30.11.2026: gestartet (Claude Code, geplanter Lauf), Branch `paket/p3-runde-4a` von `main` `92fd431`, PR #243.
- 30.11.2026: Teil 1 fertig: #182 (Test senkrechte Schrift), #203 (`RowSplitMatcher`), #229 (`runde.md` §6.5 C8/C9).
- 30.11.2026: Teil 2 fertig: #232 (`plan` 88–92), #237 (Twanger Gleichstand), #238 (Runden 25/26 mit Warp); Probe-Daten alt bytegleich.
- 30.11.2026: Teil 3 fertig: #233 (Test Zeichenweg), #234 (`[APPROX]`), #239 (Kommentare); #236 nur dokumentiert
  ([analyse/computer.md](../analyse/computer.md) §10.7), Issue offen. Spur fertig – Review.

### Status computer-wurf

- 30.11.2026: geplant (Go Nutzer).
- 30.11.2026: gestartet (Claude Code, geplanter Lauf), Branch `paket/computer-wurf` von `main` `63b0599`; Teil 1 (Probe) in Arbeit.
- 30.11.2026: Teil 1 fertig: Probe `tools/reverse-engineering/computer_wurf.py`, Ergebnis [analyse/computer.md](../analyse/computer.md) §9; Befund: Twanger `2200` ist inhaltlich C9 (Sichtlinien, Hilfsobjekt Rifleman), Wind Master `1B60` C8 (Wurfgleichung) – Teil 3 (Twanger) **Entscheidung Nutzer**.
- 30.11.2026: Teil 2 fertig: `Core/Computer/Lobber.cs`, Schussprotokoll und Zeichenbefehle über `ComputerContext` bis `PlayfieldTurnView`; 45 Lobber-Fälle bitgleich und pixelgleich zur Probe. #219: Probe-Zug mit Lenkung liegt vor, Test mit Teil 4.
- 30.11.2026: Teil 3 fertig (Fortsetzung 1, nach R4-D7 = A): `Core/Computer/WindlessWit.cs`, `WindMaster.cs`, Zielkreuz (`UCC8:017D`/`0687`) im Zeichenweg, Wind über `ComputerContext`; 18 Windless-Wit- und 21 Wind-Master-Fälle bit- und pixelgleich zur Probe (`computer.md` §9.7/§9.8).
- 30.11.2026: Teil 4 fertig: alle Züge, Runden und Folgen der Probe mit Lobber, Windless Wit und Wind Master gleich (`ComputerWurfRoundProbeTests`), Runde 11 deckt #219 ab, Zielkreuz im Bild (`PlayfieldComputerWurfViewTests`), `computer.md` §9.9. Spur fertig – Review.

### Status computer-sicht

- 30.11.2026: geplant (Go Nutzer).
- 30.11.2026: gestartet (Claude Code, geplanter Lauf), Branch `paket/computer-sicht` von `main` `63b0599`; Teil 1 (Probe) in Arbeit.
- 30.11.2026: Teil 1 fertig: Probe `computer_sicht.py`, [analyse/computer.md](../analyse/computer.md) §10; Befund: Twanger/Wind Master in runde.md vertauscht beschrieben – **Entscheidung Nutzer** (§10.5), Teil 3 blockiert.
- 30.11.2026: Teil 2 fertig: `Core/Computer/Rifleman.cs`, 11 ganze Runden bitgleich zur Probe (Planungen, Werte, Sichtlinien-Pixel).
- 30.11.2026: Teil 4 fertig (für den Rifleman): Sichtlinien im Bild ein Bild lang (`PlayfieldComputerSicht`, `[APPROX]` Dauer), ganze Runden bitgleich (Teil 2). Teil 3 blockiert (Entscheidung §10.5), Teil 5 wartet auf Merge von `computer-wurf`.
- 30.11.2026: Fortsetzung 1: Teil 3 fertig nach R4-D7 = A: `Core/Computer/Twanger.cs` (gespiegelte Sichtlinien, Hilfsobjekt Rifleman ohne Wand), 8 ganze Runden mit Twanger bitgleich zur Probe (Runden 13–15, 20–24), im Bild zwei Zeichnungen nacheinander ([analyse/computer.md](../analyse/computer.md) §10.6). Teil 5 wartet auf Merge von `computer-wurf`.
- 30.11.2026: Fortsetzung 2: `main` mit `computer-wurf` (#225) integriert; Teil 5 fertig: `Core/Computer/LobAndShoot.cs` (Hilfsobjekt Rifleman bei Wand 1–3, sonst Lobber), Runden 9–12 bitgleich zur Probe samt Hilfsobjekt-Befehl, Sichtlinien- und Lobber-Pixeln; alle 25 Runden der Probe laufen ([analyse/computer.md](../analyse/computer.md) §10.2). Alle Teile fertig – Review.

### Status computer-grund

- 30.11.2026: geplant, nicht gestartet.
- 30.11.2026: gestartet (Claude Code, geplanter Lauf), Branch `paket/computer-grund` von `main` `a34b57c`; Teil 1 (Probe) in Arbeit.
- 30.11.2026: Teil 1 fertig: Probe `tools/reverse-engineering/computer.py`, Ergebnis [analyse/computer.md](../analyse/computer.md); Befund: Einkauf der Computer hängt bei viel Geld (§7, Entscheidung für Teil 3 offen).
- 30.11.2026: Teil 2 fertig: `Core/Computer` (Intelligenz mit Init und `01D0`, Mr. Stupid, Hilfsobjekt-Mechanik synthetisch, übrige Arten `NotSupportedException`), Anlegen in `PlayerRoster.Start` mit `Random(4)`; Tests gegen die Probe (`init`, `befehl`, `plan`).
- 30.11.2026: Teil 3 fertig: Einkauf der Computer (`ComputerShopping`, `ShopVisits` mit „Computers Can Buy“, Einkauf in `BattleSequence` ohne eigenen Schritt), kein Zufall zwischen den Runden (Probe `folge`); Hängen bei viel Geld als `InvalidOperationException` gemeldet – **Entscheidung Nutzer** (Vorlage [analyse/computer.md](../analyse/computer.md) §7).
- 30.11.2026: Teil 4 fertig: Computerzweig in `TurnSession` (Befehl der Intelligenz ohne `Delay(TS)`, Ziel `0129:01A6`, MIRV ohne Dialog), Intelligenz über `RoundGame` an `TurnPlayer`; Probe-Tests bitgleich: 16 Computerzüge, 7 ganze Runden, 4 Folgen von zwei Spielen (Runde, Wertung, Einkauf, Mischen, Runde).
- 30.11.2026: Teil 5 fertig: `PlayfieldTurnDriver` spielt den Computerzug (ein Befehl je Bild, `[APPROX]`), MIRV der Computer ohne Dialog (`[ORIGINAL]` `O4:15A3`/`18CF`), `[APPROX]` zu Computern in `PlayfieldRoundScreen`/`PlayfieldTurnScreen` entfernt; Schlacht Mensch gegen Mr. Stupid bis zum Endergebnis (Test ohne Bildschirme). Spur fertig – Review.
- 30.11.2026: Fixlauf: R4-D5 = C umgesetzt (wirkt „+“ nicht mehr, drückt der Computer Done; `[APPROX]`, statt `InvalidOperationException`), Tests der `hang`-Fälle gegen den Stand der Probe; P3-1 (#218) mit Probe-Fällen 32/33. Nachprüfung durch die Leitstelle.
- 30.11.2026 (Leitstelle): Nachprüfung #220 ja, gemergt (#215); P3 #218 erledigt, #219 an Welle 2.
