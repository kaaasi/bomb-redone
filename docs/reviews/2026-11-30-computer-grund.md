# Review: Spur computer-grund (PR #215)

Geprüft: Head `b41e9eb4b13d878f71951002714a9dd5cfc00213`, Base `a34b57cf` (`git rev-parse HEAD` = Head, `git status --porcelain`
leer; Merge-Base = Base = aktueller `main`). Reviewer: Claude Opus 5.5, frische Sitzung, geplanter Lauf, Erstreview.
Head-Links: `https://github.com/kaaasi/bomb-redone/blob/b41e9eb/<pfad>#L<z>`.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Läufe von `tools/pruefen.sh` grün; die Probe `tools/reverse-engineering/computer.py`
lief vollständig neu (`befunde` 7/7, `init`, `befehl`, `plan`, `zug`, `einkauf`, `runde`, `folge`) und erzeugt mit `csharp` und
`csharp-runden` **bytegleich** die eingecheckten Testdaten `ComputerProbeData.cs` (193 Z.) und `ComputerRoundProbeData.cs` (1091 Z.).
Die Tests vergleichen Befehlsfolgen, `RandSeed`, Feld-/DAC-/Schussprotokoll-Hashes und Satzkurzformen; 15 von 17 Mutationen werden
rot (eine gleichwertig, eine nicht erreichbar, siehe P3). Abnahme (1)–(7) erfüllt, Dateigrenzen eingehalten. Keine P0–P2.
Beide erwarteten offenen Punkte bestätigt (unten).

## 2. Befunde

Keine P0–P2.

- **P3-1 Testlücke** `src/BombRedone.Core/Computer/ComputerShopping.cs#L114` (`units < 20` für Kachel 1): Mutation `< 20` → `<= 20`
  bleibt grün (Befehl unten, M10). Die Grenze trifft nur Bestand Incinerator genau 20 mit 0 gewählten Bündeln (Bündel 100); die
  Probe hat keinen solchen Fall. Vorschlag: einen `einkauf`-Fall mit Bestand Waffe 1 = 20 und = 19 ergänzen.
- **P3-2 Testlücke** `src/BombRedone.Core/Turn/TurnSession.cs#L741` (Ziel `0129:01A6` an die Zielwahl): Mutation „Zeile entfernen“
  bleibt grün (M14). In Welle 1 nicht erreichbar: Computer schalten keine Lenkung (01D0 gibt nie 9/10) und kaufen keine (Strategien
  1–4 ohne Gruppe 1), Mr. Stupid hat +0Ch = −1. Mit dem Lobber (Welle 2) gegen die Probe abdecken.

**Erwartet offen – bestätigt:**

- **Hängen des Computer-Einkaufs bei viel Geld:** Probe `einkauf` Fälle 28–31 „hang“ (z. B. Fall 28 `1:2`, 1 000 000 Punkte,
  `selected 0/4:9`), die Tests erwarten genau dort die `InvalidOperationException` mit `[APPROX]`
  (`ComputerShopping.cs#L49`), sonst bitgleiche Bestände. Hinweis zur Tragweite für die Entscheidung (`computer.md` §7): Die
  Ausnahme läuft aus `BattleSequence.Continue` (`BattleSequence.cs#L189`) bis in den Desktop; „Computers Can Buy“ ist in
  `BOMB.CFG` standardmäßig an (`GameConfig.cs#L57`), der Fall ist also in langen Schlachten im normalen Spiel erreichbar.
- **Kopie/Rückkopie der Hilfsobjekt-Mechanik nur synthetisch** (R4-D4 = D): `Intelligence.PlanWithHelper` mit `[APPROX]`, Init mit
  `Random(4)` für alle sieben Arten gegen die Probe (`init`, 49 Fälle, M6 rot), Kopie/Doppelschritt der Kraft synthetisch
  (`IntelligenceTests`). Mutation „Kopie ohne +10h“ (M8) bleibt grün – gleichwertig, weil der Helfer mit derselben Spielernummer
  angelegt wird; kein Befund.

## 3. Ausgeführte Prüfungen

**Prüfung** (`source ~/claude-tools/env.sh; tools/pruefen.sh`, alle drei Läufe, SDK 10.0.402, Originaldaten und Referenzbilder
per `tools/claude/fetch-reference.sh` und `… bilder`; erster Lauf ohne `bilder/` hatte 51 rote Bildtests – Umgebung, nicht PR):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2562 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2319 | 0 | 92 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2319 | 243 | 0 |

CI auf dem Head: `build` success. `python3 -I .github/scripts/originalschutz_pruefen.py`: „Keine Originaldateien eingecheckt.“

**Probe:** `python3 -I tools/reverse-engineering/computer.py --gamedata gamedata all --jobs 2` (alle Fälle `ok` bzw. erwartetes
`hang`; `runde` 7, `folge` 4 Fälle, Endstände wie `computer.md` §6, z. B. Runde 0: 54 Züge, `RandSeed` 12964DD2h), dann `csharp`
und `csharp-runden` → `diff -q` gegen die Testdaten: keine Unterschiede.

**Disassembly** (`bombre.py listings`, nur in `analyse/`):
- `O2:5A2C–5AC3`: je Spieler zuerst `Random(7)` (nur Steuerart 3 und Name „Random“), dann `call O2:0078` – die Verschränkung von
  `Random(7)` und `Random(4)` in `PlayerRoster.Start` stimmt (M16 rot). `O2:0078` vergleicht den Namen ohne Steuerart-Prüfung und
  ruft `0129:050A`, `06A8`, `0E9C`, `1466`, `1612`, … mit VMT `DS:0002`, `000E`, `001A`, `0026`, `0032` (wie `computer.md` §2).
- `O3:0F3B–0F62`: Steuerart 3 → `0129:018D` ≠ 0 und `DS:E8BA` ≠ 0, sonst kein Besuch; danach dieselbe Geldprüfung wie beim Menschen
  (`O3:0F65`) – wie `BattleRecords.ShopVisits`.
- `O4:13D4–15BB`: Die MIRV-Seite wird auch für Computer gezeichnet und auf losgelassene Maustasten gewartet, die Schleifen nur bei
  Steuerart 1/2 – wie `TurnSession.MirvSetup` und der Treiber.
- Dateioffsets: `0129` = `BOMB.EXE 0x02930` (0000 → 0x02930, 01D0 → 0x02B00, 050A → 0x02E3A, 0578 → 0x02EA8, 14D4 → 0x03E04),
  `O3` = `BOMB.OVR 0x08A8C` (1608 → 0x0A094, 0F1C → 0x099A8) – alle Angaben im Code stimmen.

**Mutationen** (Kopie des Heads, je eine Änderung, `dotnet test tests/BombRedone.Core.Tests -c Release` mit
`BOMB_REQUIRE_GAMEDATA=1`; Zahl der roten Tests):
M1 Mr. Stupid `N div 2 >= Spieler` → `>` (12) · M2 Wandmenge ohne Accelerate (6) · M3 `Random(300)` → `301` (48) · M4 01D0 ohne
−9-Schritt (29) · M5 01D0 ohne Laserkürzung (2) · M6 Rifleman ohne Entscheidung 3 (1) · M7 Feuer löscht Plan nicht (29) · M8 Kopie
ohne +10h (0, gleichwertig) · M9 Einkauf 1 `< 20` → `<= 20` (4) · **M10** Kachel 1 `< 20` → `<= 20` (0, P3-1) · M11 Einkauf 4
aufwärts (4) · M12 `ShopVisits` ohne „Computers Can Buy“ (2) · M13 `Swap` ohne +10h (4; ein weiterer Test lief > 10 min und wurde abgebrochen) · **M14** Ziel an
Zielwahl entfernt (0, P3-2) · M15 Computer mit `Delay(TS)` (16) · M16 Init ohne Spielzufall (1) · M17 `BattleSequence` ohne
Computer-Einkauf (2).

**Abnahme der Spur:** (1) `plan` 48 + `zug` 16 Fälle bitgleich samt `RandSeed`, Wände 0–3, Waffen 1..4/11, Kraft ≤ 10 · Energie;
(2) `befehl` 30 Fälle, Befehle 1–8, Schritte 100/10/1; (3) `Random(4)` im Init 49 Fälle, Kopie synthetisch; (4) `einkauf` 32 Fälle
mit/ohne Option; (5) 7 Runden (auch nur Computer, Mensch gegen Computer) und 4 Folgen bis zur zweiten Runde; (6) `[APPROX]` in
`RoundSequence`, `BattleRecords`, `PlayfieldRound/TurnScreen` aufgelöst, `NotSupportedException` für Mr. Stupid entfernt, Autosave
bleibt `[APPROX]`; (7) synthetische Schlacht Mensch gegen Mr. Stupid bis zum Endergebnis (`ComputerBattleTests`), UI-Runde mit zwei
Mr. Stupid über den Treiber gleich dem Kern (`PlayfieldRoundScreenTests`). Desktop-Fenster nicht gestartet (kein Display).

**Dateigrenzen:** 32 Dateien, alle unter den für `computer-grund` genannten Pfaden; `runde.md` nur §6.5 (Korrektur Twanger/Wind
Master mit Beleg `init`), `arbeitspakete.md` nur eigener Status; `feld_*.py` unverändert.

**Akzeptierte `[APPROX]`:** Einkauf-Hängen als Ausnahme (bis Entscheidung); Hilfsobjekt-Kopplung (R4-D4 = D); ein Computerbefehl je
Bild im Treiber (Original: so schnell wie die Maschine); 01D0 ohne Bestand als Ausnahme statt Endlosschleife; Autosave.
**Annahmen (nicht geprüft):** Der Emulator `feld_machine.py` führt den Originalcode richtig aus (frühere Reviews); die Globals
`DS:47AE`/`DS:47B4` des Inits haben in Welle 1 keinen Leser.
