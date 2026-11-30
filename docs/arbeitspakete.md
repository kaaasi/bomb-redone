# Arbeitspakete

Die Portierung ist in Pakete (Spuren) aufgeteilt, die parallel in eigenen Chats bearbeitet werden können. Jede Spur hat einen
Branch `paket/<name>` mit einem PR, eigene Dateien und klare Abnahmekriterien. Regeln und Einrichtung: [AGENTS.md](../AGENTS.md).
Den Status pflegt jede Spur nur in ihrem eigenen Abschnitt. Abgeschlossene Runden stehen in [archiv/](archiv/).

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Plan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)). **Spuren starten erst nach dem Go des Nutzers.**

## Aktuelle Runde: Runde 4 – Computer, Speichern und Laden (Entwurf 29.11.2026, R4-D1 bis R4-D4 entschieden 30.11.2026)

Runde 3 abgeschlossen: [archiv/runde-3.md](archiv/runde-3.md) (Übernommenes oben in der Tabelle dort). Grundlagen: [analyse/runde.md](analyse/runde.md)
§6.5/§6.6 (Computer), [formate/spielstand.md](formate/spielstand.md) (Speichern, Laden, „Benötigte Originalstände“), R1-D3, #71.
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

**Welle 2 (Zuschnitt nach Merge von `computer-grund`, eigenes Go):** zwei parallele Spuren für Lobber, Rifleman, Lob & Shoot,
Windless Wit, Twanger, Wind Master (Vorschlag: Wurfbahn/Schussprotokoll gegenüber Sichtlinien); offene Punkte `runde.md` §6.6.

### Zuständigkeit für gemeinsame Dateien (Runde 4)

- `AGENTS.md`, `CLAUDE.md`, `docs/prozess/*`, `docs/vorlagen/*`, `docs/entscheidungen.md`, `tools/pruefen*.sh`,
  `tools/originalschutz-selbsttest.sh`, `.gitignore`, `.github/*`, `tests/**/Support/`: allein die Leitstelle.
- Welle 1: alle unter „Dateien“ genannten Bereiche nur `computer-grund`.
- `docs/arbeitspakete.md`: jede Spur nur ihr eigener Statusabschnitt.

### Status

- 29.11.2026: Runde 3 archiviert; Entwurf Runde 4.
- 30.11.2026: R4-D1 = A, R4-D2 = A, R4-D3 = A (Nutzer). Welle 1 geschnitten (Leitstelle); R4-D4 = D und Go für `computer-grund` (Nutzer).

### Status computer-grund

- 30.11.2026: geplant, nicht gestartet.
- 30.11.2026: gestartet (Claude Code, geplanter Lauf), Branch `paket/computer-grund` von `main` `a34b57c`; Teil 1 (Probe) in Arbeit.
- 30.11.2026: Teil 1 fertig: Probe `tools/reverse-engineering/computer.py`, Ergebnis [analyse/computer.md](analyse/computer.md); Befund: Einkauf der Computer hängt bei viel Geld (§7, Entscheidung für Teil 3 offen).
- 30.11.2026: Teil 2 fertig: `Core/Computer` (Intelligenz mit Init und `01D0`, Mr. Stupid, Hilfsobjekt-Mechanik synthetisch, übrige Arten `NotSupportedException`), Anlegen in `PlayerRoster.Start` mit `Random(4)`; Tests gegen die Probe (`init`, `befehl`, `plan`).
- 30.11.2026: Teil 3 fertig: Einkauf der Computer (`ComputerShopping`, `ShopVisits` mit „Computers Can Buy“, Einkauf in `BattleSequence` ohne eigenen Schritt), kein Zufall zwischen den Runden (Probe `folge`); Hängen bei viel Geld als `InvalidOperationException` gemeldet – **Entscheidung Nutzer** (Vorlage [analyse/computer.md](analyse/computer.md) §7).
- 30.11.2026: Teil 4 fertig: Computerzweig in `TurnSession` (Befehl der Intelligenz ohne `Delay(TS)`, Ziel `0129:01A6`, MIRV ohne Dialog), Intelligenz über `RoundGame` an `TurnPlayer`; Probe-Tests bitgleich: 16 Computerzüge, 7 ganze Runden, 4 Folgen von zwei Spielen (Runde, Wertung, Einkauf, Mischen, Runde).
- 30.11.2026: Teil 5 fertig: `PlayfieldTurnDriver` spielt den Computerzug (ein Befehl je Bild, `[APPROX]`), MIRV der Computer ohne Dialog (`[ORIGINAL]` `O4:15A3`/`18CF`), `[APPROX]` zu Computern in `PlayfieldRoundScreen`/`PlayfieldTurnScreen` entfernt; Schlacht Mensch gegen Mr. Stupid bis zum Endergebnis (Test ohne Bildschirme). Spur fertig – Review.
- 30.11.2026: Fixlauf: R4-D5 = C umgesetzt (wirkt „+“ nicht mehr, drückt der Computer Done; `[APPROX]`, statt `InvalidOperationException`), Tests der `hang`-Fälle gegen den Stand der Probe; P3-1 (#218) mit Probe-Fällen 32/33. Nachprüfung durch die Leitstelle.
