# Nachprüfung: PR #215 – Spur computer-grund

- **PR:** #215 · **Base:** `a34b57cf92531d7fc0546803b635ff3f745b41fa` · **Head:** `d2320007acaeecc717b979d4c6b1f5c0accec512`
  (zuvor geprüft: `b41e9eb4b13d878f71951002714a9dd5cfc00213`, Review `2026-11-30-computer-grund.md`, PR #217)
- **Prüfstand:** Checkout genau auf dem Head (`git rev-parse HEAD` = Head, `git status --porcelain` leer; Base = aktueller `main`).
  Nur Delta `b41e9eb..d232000` (1 Commit, 6 Dateien, +130/−74) und die genannten Befunde. Reviewer: Claude Opus 5.5, frische
  Sitzung, geplanter Lauf, keine Mitarbeit am PR. Head-Links: `https://github.com/kaaasi/bomb-redone/blob/d232000/<pfad>#L<z>`.

## 1. Merge-Empfehlung: **ja** (für diesen Head)

P3-1 ist geschlossen (Mutation jetzt rot), R4-D5 = C ist wie entschieden umgesetzt und gegen den Probe-Stand der acht `hang`-Fälle
getestet; die Probe erzeugt die eingecheckten `Shops`-Daten (34 Zeilen) gleich. `tools/pruefen.sh --schnell` grün, CI `build`
grün. Kein neuer P0–P3. P3-2 bleibt erwartet offen (#219, Welle 2). **Merge-Reihenfolge:** Code und Test verweisen auf R4-D5 in
`docs/entscheidungen.md`; der Eintrag kommt erst mit Leitstellen-PR #216 (offen) – #216 vor oder mit #215 mergen.

## 2. Befunde

| ID | Alt | Stand am neuen Head |
|---|---|---|
| P3-1 | P3 | **behoben** (#218 kann geschlossen werden) |
| P3-2 | P3 | **offen wie erwartet** (#219, Welle 2) |
| Hängen (erwartet offen) | – | **aufgelöst** durch R4-D5 = C |

Gegenbeispiele erneut ausgeführt (Befehl → Ergebnis):

- **P3-1:** Mutation `return units < 20 ?` → `<= 20` in
  [`ComputerShopping.cs#L109`](https://github.com/kaaasi/bomb-redone/blob/d232000/src/BombRedone.Core/Computer/ComputerShopping.cs#L109)
  (Kopie des Heads), `BOMB_REQUIRE_GAMEDATA=1 dotnet test tests/BombRedone.Core.Tests -c Release --filter
  FullyQualifiedName~ComputerShopping` → **rot**: 1 von 40 (`shop 32`). Gegenrichtung `< 19` → rot (`shop 33`). Grenze beidseitig
  abgedeckt. Probe-Fälle 32/33 (Strategie 2, 25000, Bestand Waffe 1 = 20 bzw. 19): 32 kauft 1 × Waffe 2 + 2 × Waffe 4 (24000),
  33 zuerst 1 × Waffe 1 (+100), dann 2 × Waffe 4 (23000) – stimmt mit `[ORIGINAL] O3:17E0–181C` überein.
- **R4-D5:** `python3 -I tools/reverse-engineering/computer.py einkauf --only 4 9 32 33` (38 s) → Fall 4 `hang player 1 pending 71000
  selected 0/2:2,0/3:9`, Fall 9 `hang player 1 pending 90000 selected 0/4:9`, 32/33 `ok` mit den Beständen oben – gleich
  `ComputerProbeData.Shops`. Zusätzlich `einkauf` vollständig (34 Fälle, 2:54 min, 8 × `hang`: 4, 9, 14, 19, 28–31) und die
  `Shops`-Zeilen mit der Formatierung aus `cmd_csharp` neu erzeugt → 34/34 gleich den eingecheckten Zeilen.

**Besonders geprüft:**

- **`ComputerShopping.Visit`** ([#L46](https://github.com/kaaasi/bomb-redone/blob/d232000/src/BombRedone.Core/Computer/ComputerShopping.cs#L46)):
  `if (pick is null || !shop.Select(pick)) return shop.Done();` – Done erst, wenn „+“ auf die gewählte Kachel nicht wirkt; bis
  dahin unveränderte Schleife `Choose`/`Select`, also dieselben Bündel wie das Original. `[APPROX]` mit Verweis auf R4-D5 und
  `computer.md` §7 (#L34–39), `InvalidOperationException` entfernt; `grep` in `src/` findet keinen Rest der alten Meldung
  (`Intelligence.cs#L132` ist der getrennte, akzeptierte 01D6-Fall). Mutation „wieder werfen statt Done“ → rot: 9 von 40 (alle
  acht `hang`-Fälle + `A_rich_computer_ends_its_visit_with_Done_and_the_battle_goes_on`).
- **Herleitung `AfterDone`** ([Test #L196](https://github.com/kaaasi/bomb-redone/blob/d232000/tests/BombRedone.Core.Tests/Computer/ComputerShoppingTests.cs#L196)):
  Erwartung = Konto vor dem Besuch + `pending` (`DS:3FDA`) auf `Spent` + je Kachel `Amount · Bündel` auf den Bestand, alles aus der
  Probe-Spalte `status`. Nachgerechnet: Fall 4 = 2 × 4000 (Waffe 2) + 9 × 7000 (Waffe 3) = 71000, Fall 9 = 9 × 10000 (Waffe 4) =
  90000. Nicht tautologisch: Der Stand stammt aus dem Emulatorlauf des Originals, nicht aus dem Remake; Mutation im Test
  `a.Spent += pending` → `+= 0` → rot (8 von 40). Dass der Stand an der Schrittgrenze dem Stand beim ersten wirkungslosen „+“
  entspricht, folgt daraus, dass die Schleife danach dieselbe Kachel ohne Änderung wählt (Annahme, siehe 3). `AfterDone` setzt einen
  einzigen hängenden Spieler voraus – gilt für alle acht Fälle (je ein Computer).
- **Hinweis Wortlaut (kein Befund):** R4-D5 in #216 nennt „wirkt ‚+‘ nicht mehr (9 Bündel)“, Code/`computer.md` zusätzlich
  „oder zu wenig Geld“. Der Geldfall ist nur über `FirstTile` (ohne Geldprüfung) denkbar und nicht erreichbar: Ein Besuch setzt
  Geld ≥ Preis des billigsten Artikels (Kachel 1) voraus, und nach einem Bündel Waffe 1 (Menge 100) gilt `units ≥ 20`. Gleiches
  Verhalten, nur breitere Formulierung.

## 3. Ausgeführte Prüfungen und Annahmen

`tools/claude/fetch-reference.sh`, `… bilder`, `tools/claude/setup-workspace.sh`, `source ~/claude-tools/env.sh`,
`tools/pruefen.sh --schnell` (Nachprüfung, `zusammenarbeit.md` §5):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2566 | 0 | 0 |

Commit `d2320007…`, SDK 10.0.402. +4 gegenüber dem Erstreview (Fälle 32/33, zwei neue Facts). CI auf dem Head: `build` success.
`python3 -I .github/scripts/originalschutz_pruefen.py` → „Keine Originaldateien eingecheckt.“

**Mutationen** (Kopie des Heads, Filter `ComputerShopping`, rote Tests von 40): `units <= 20` (1) · `units < 19` (1) · Ausnahme
statt Done (9) · `AfterDone` ohne `pending` (8).

**Dateigrenzen:** Delta nur in `src/BombRedone.Core/Computer/`, `tests/BombRedone.Core.Tests/Computer/`,
`tools/reverse-engineering/computer.py` (zwei Fälle, Generator mit Spalte `Hang`), `docs/analyse/computer.md` §1/§7,
`docs/arbeitspakete.md` nur eigener Status – innerhalb der Spur.

**Akzeptierte `[APPROX]`:** Done bei wirkungslosem „+“ (R4-D5 = C, im Original Endlosschleife); übrige wie im Erstreview.
**Annahmen (nicht geprüft):** Der Emulator `feld_machine.py` führt den Originalcode richtig aus (frühere Reviews); die
Endlosschleife verändert nach dem ersten wirkungslosen „+“ keinen Zustand mehr (aus `computer.md` §7, Disassembly hier nicht
erneut gelesen); R4-D5 = C ist laut Auftrag Entscheidung des Nutzers vom 30.11.2026 (im Repo erst mit #216 belegt).
