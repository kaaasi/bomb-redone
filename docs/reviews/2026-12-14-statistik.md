# Review: Spur `statistik` – Statistik Spieler/Team und Dialog „Add“ (PR #340)

**Reviewer:** Claude Code (geplanter Lauf „Bomb R6 statistik – Erstreview“, Claude Opus 5.5; Sitzungsname nicht setzbar, hier
genannt), unabhängige Sitzung ohne Implementierungskontext · **Datum:** 14.12.2026 · **Base:** `dcc3a02` (= `main`) · **Head:**
`2f71baa37c6a82cc41afd811d8e9246f9613cdea` (`git rev-parse HEAD` = Head, `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Probe neu erzeugt: Testdaten (`StatisticProbeData.cs`, `StatisticTextProbeData.cs`) bytegleich zur
Neuerzeugung, `befunde` 5/5. Alle 19 Probefälle bitgleich (Pixel je Tastenwartung, Spielzahl danach), Real48-Teamsummen zusätzlich
direkt gegen die Probe verglichen (50 Teams, 0 Abweichungen), `s7_20` pixelgleich bis auf den Mauszeiger. ST11 (Knöpfe der
Teamwertung nach dem letzten Spiel) mit Regressionstest belegt, Dateigrenzen eingehalten. Alle drei Läufe von `tools/pruefen.sh`
grün. Jede Gegenprobe (12 Mutationen) macht die zuständigen Tests rot.

## 2. Befunde

Keine P0–P2. Kein P3.

Geprüft und ohne Befund (Schwerpunkte der Anfrage):

1. **Werte und Bild bitgleich zur Probe.** Spieler: Fälle 0–3, 13 (Undefined, negative Werte, 10 Spieler/Taste 0, Team Play mit
   Teamkasten). Team: Fälle 14–16, auch **leerer Platz** (Fall 14, Ziffer 5 bei 6 Spielern/3 Teams → Team 4, alle Werte 0,
   „Computer: YES“). `TeamNumberAt` ([ScoreBattleFlow.cs:235](https://github.com/kaaasi/bomb-redone/blob/2f71baa37c6a82cc41afd811d8e9246f9613cdea/src/BombRedone.UI/Screens/ScoreBattleFlow.cs#L235))
   ist durch Fall 14 abgedeckt (Mutation M5 rot). Teamsummen `StatisticValues.TeamSums` gegen `teams[].sums` der Probe
   (Fälle 14–18, Score/Fatalities/Wins/Hits/Kills/Shots als Real48-Bytes, darunter Siege 3/7 = `7f6edbb66d5b`): gleich.
   Teamflag „Computer“: gemischtes Team (Fall 15, Team 2) hat in der Probe `+0Eh` = 0 → „NO“, wie `All(Computer)`.
   `Str(Real:w:d)`: Prüfsumme über 7865 Werte gleich zur neu erzeugten Probe.
2. **Dialog „Add“.** Eingabe, Grenzen (dritte Stelle wird überschrieben, Höchstwert 999, „1 3“ → 0, Pos1, Entf, Ende, Links/Rechts),
   **Esc übernimmt** (Fall 5), Erhöhung über `BattleSequence.AddGames`, Rückkehr in die wartende Wertung und neuer Titel
   (`ShowGames`, Fälle 4, 6, 13). Nach dem letzten Spiel geht die Schlacht nach „Add“ weiter
   (`ScoreBattleFlowTests.Add_opens_the_dialog_…`). Zusatzprüfung in der Disassembly: die Wertung liest `DS:4812` nur einmal vor der
   Warteschleife (`BOMB.OVR` O3:60A5, Schleife O3:61DE–65B9 ohne erneute Abfrage) – dass die Wertung nach „Add“ trotz
   `DS:4812` = 1 weiter auf eine Taste wartet, stimmt also mit dem unveränderlichen `_buttons` des `ScoreScreen` überein.
3. **Ablauf `ScoreBattleFlow`.** Ziffer/Klick → Statistik, Taste beendet sie ohne Weiterwirken; `A` nur in der Einzelwertung;
   ST11: `_allComputersFlag` ([Z. 106](https://github.com/kaaasi/bomb-redone/blob/2f71baa37c6a82cc41afd811d8e9246f9613cdea/src/BombRedone.UI/Screens/ScoreBattleFlow.cs#L106),
   [Z. 144](https://github.com/kaaasi/bomb-redone/blob/2f71baa37c6a82cc41afd811d8e9246f9613cdea/src/BombRedone.UI/Screens/ScoreBattleFlow.cs#L144))
   wie O3:5AF9/5B06/6349. `Resume` beginnt immer mit `Rating`, das Flag ist also auch nach dem Laden gesetzt. Zufall und
   Spielstand: Statistik und Werte lesen nur; einzige Änderung ist `Games += n` (`AddGames`).
   `docs/anforderungen/wertung-einkauf.md` §5/§7 passt zum Code (Korrektur zu `O3:6574` durch Disassembly O3:6349 bestätigt).
4. **Dateigrenzen.** Geänderte Dateien liegen alle im Plan der Spur (`Score*`, `ScoreBattleFlow.cs`, `Core/Battle/Statistic*`,
   Tests, Probe, Analyse, eigene Zeile `docs/analyse/README.md`, eigener Status in `docs/arbeitspakete.md`). `Core/Economy/*` und
   `Desktop/GameFlow.cs` unverändert. Das Diff enthält außer SHA-256-Prüfsummen (134 × 64 Hex) keine längeren Bytefolgen;
   `originalschutz_pruefen.py` ok.

**Erwartet offen (bestätigt):** Bildvergleich Teamstatistik/Add gegen DOSBox steht aus – im Referenz-Repo gibt es noch keine
Bilder der Sitzung 8 (nur `s7_20` als Statistikbild); bleibt Aufgabe von `abgleich-s8`. Ebenso ohne Probe: die Mauswege (Probe ohne
Maus, nur nach Disassembly).

## 3. Ausgeführte Prüfungen

Einrichtung: `tools/claude/fetch-reference.sh` (+ `bilder`, `ton`), `tools/claude/setup-workspace.sh`, SDK 10.0.402.
Hinweis: Der erste Lauf ohne `bilder` hatte 153 rote Bildtests (fehlende Referenzbilder, Umgebung, nicht der PR); nach dem Laden
der Bilder voller Lauf neu:

```
tools/pruefen.sh   # Head 2f71baa, alle drei Läufe
```

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3137 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2666 | 0 | 198 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2666 | 471 | 0 |

Ergebnis: bestanden. CI des Heads: `build` success.

Probe neu erzeugt und verglichen:

```
python3 -I tools/reverse-engineering/statistik.py befunde          # 5 von 5 ok
python3 -I tools/reverse-engineering/statistik.py cases            # 19 Fälle, Ablauf wie in docs/analyse/statistik.md
python3 -I tools/reverse-engineering/statistik.py strings          # 7865 Werte
statistik.py csharp strings | diff - tests/BombRedone.Core.Tests/Battle/StatisticTextProbeData.cs   # gleich
statistik.py csharp screens | diff - tests/BombRedone.UI.Tests/Screens/StatisticProbeData.cs        # gleich
```

DAC in den Probebildern: je Fall über alle Wartungen unverändert (19/19), wie ST2 sagt. Teamsummen: temporärer Test (nicht
committet) schreibt `TeamSums(...).ToHex()` je Team der Fälle 14–18, Vergleich mit `cases.json` → 50 Teams, 0 Abweichungen.

Gegenproben (temporärer Worktree, je eine Mutation, gezielter Testlauf mit `BOMB_REQUIRE_GAMEDATA=1`):

| Nr | Mutation | Ergebnis |
|---|---|---|
| M1 | Teamwertung mit `!_allComputers` statt `!_allComputersFlag` (aus der PR-Beschreibung) | `ScoreBattleFlowTests` 1 rot |
| M2 | „Add“ setzt `_allComputersFlag` nicht zurück | `ScoreBattleFlowTests` 1 rot |
| M3 | Esc beendet den Dialog nicht | `StatisticProbeTests` 1 rot (Fall 5) |
| M4 | Spielerstatistik stellt (0, 178)–(86, 197) nicht aus dem Hintergrund her (ST5) | 4 rot |
| M5 | leerer Platz → immer erste freie Teamnummer | 1 rot (Fall 14) |
| M6 | `ShowGames` ohne Fläche in Farbe 18 | 8 rot |
| M7 | `Str`-Rundung `> '5'` statt `>= '5'` | `StatisticText*` 3 rot |
| M8 | Siege des Teams nicht gemittelt | 3 rot |
| M9 | Cursor ohne Stück Hintergrund (ST7) | 11 rot |
| M10 | Pos1 setzt Länge 1 statt 2 | 1 rot |
| M11 | Wertfarbe 13 statt 14 | `StatisticS7Tests` rot |
| M12 | Linie unter dem Namen fehlt | `StatisticS7Tests` rot |

**Akzeptierte `[APPROX]`:** `StatisticText` Zehnerpotenzen nur bis 10^16 (Werte der Statistik bleiben darunter);
`StatisticValues.ForPlayer` leerer Typtext für Steuerwörter außer 1..3 (kommt nicht vor); Schlussblende O3:79B2 (unverändert, nicht
aus diesem PR).

**Annahmen (nicht geprüft):** Mauswege (Zeile, Knopf „Add“, Ende der Statistik per Mausknopf) nur gegen die Beschreibung in
`statistik.md` gelesen, nicht gegen Original belegt. Tasten, die im selben Bild nach Enter/Esc des Dialogs kommen, verwirft der
Dialog (das Original ließe sie im BIOS-Puffer); das folgt der Konvention der übrigen Bildschirme und ist bei Bildtakt praktisch
nicht erreichbar.
