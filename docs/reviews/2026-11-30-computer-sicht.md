# Review: Spur computer-sicht (PR #226)

Geprüft: Head `4dba2f660eac9432354cb8bdf0452982dada5357`, Base `3b553d0` (`git rev-parse HEAD` = Head, `git status --porcelain`
leer; Head ist ein Merge-Commit mit den Eltern `78b2068` (Spur) und `3b553d0` (`main` mit `computer-wurf`)). Reviewer: Claude
Opus 5.5, frische Sitzung, geplanter Lauf, Erstreview. Head-Links: `https://github.com/kaaasi/bomb-redone/blob/4dba2f6/<pfad>#L<z>`.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Läufe von `tools/pruefen.sh` grün (Tabelle unten). Die Probe
`tools/reverse-engineering/computer_sicht.py` lief vollständig neu (`befunde` 4/4 ok, `runde --jobs 2`: 25/25 Fälle `ok`, 16 min);
`csharp` erzeugt **bytegleich** die eingecheckte `ComputerSichtProbeData.cs` (1567 Z.). `ComputerSichtProbeTests` vergleicht je
Runde alle Prüfpunkte (Befehle, `RandSeed`, Feld-Hash, DAC, Schussprotokoll, Sätze) und je Planung Objekt, Werte, Pixel-Hash je
Rückkopie aus `DS:E5BC` und den verworfenen Befehl des Hilfsobjekts. Die Sichtlinien mit Spiegelung (`0129:2200`–`2F4D`) stimmen
mit `BOMB.EXE` überein (Abschnitt 3). 7 von 8 Mutationen werden rot bzw. hängen; die grüne ist eine Testlücke (P3-2). Abnahme
R4-D7 = A erfüllt (Rifleman, Twanger `2200`, Lob & Shoot; Hilfsobjekt Init `Random(4)`, Kopie, Rückkopie gegen die Probe). Der
Merge mit `computer-wurf` lässt dessen Dateien unverändert, Lobber/Windless Wit/Wind Master bleiben bitgleich. Keine P0–P2.

## 2. Befunde

Keine P0–P2.

- **P3-1 Zwei Zeichenwege mit unterschiedlicher Sichtbarkeit.** Weg A (`computer-wurf`): `ComputerContext.Drawings` →
  `TurnSession.cs#L566` → `PlayfieldTurnView.cs#L61` spielt Zeichnen und Rückkopie in einem Update ab, im Bild also **nie**
  sichtbar (`[APPROX]` dort). Weg B (diese Spur): `ISightLines.Drawings` wird in `PlayfieldRoundScreen.cs#L103` über den
  Zähler `Plans` abgefragt und **ein Bild lang** gezeigt (`[APPROX]` in `PlayfieldComputerSicht`). Folgen: Lob & Shoot zeigt mit
  Wand 1–3 Linien, ohne Wand (Lobber als Hilfsobjekt) nichts; Weg B hängt nur am Rundenbildschirm – `PlayfieldTurnScreen.cs#L59`
  baut eine eigene `TurnSession` ohne den Helfer (Codesuche `PlayfieldComputerSicht` in `src/`: nur `PlayfieldRoundScreen.cs`).
  Architektur §4 ist eingehalten (`Core` kennt weder `UI` noch MonoGame, `IndexBuffer` ist `Core.Graphics`; Codesuche nach
  `BombRedone.UI`/`Xna`/`Random.Shared` in `src/BombRedone.Core` leer), beide Wege bitgleich zur Probe. Vorschlag für eine spätere
  Runde: ein Weg (z. B. Pixel je Rückkopie als `ComputerDrawing` über `ITurnView`) mit gemeinsamer Anzeigedauer; verwandt mit #233.
- **P3-2 Testlücke Twanger – Gleichstand beim nächsten Ziel.** `src/BombRedone.Core/Computer/Twanger.cs#L166`–`L175`: `>` → `>=`
  (der letzte statt der erste gleich nahe Spieler wird Ziel, M2) bleibt grün (362/362 `Computer`-Tests). Gleiche Abstände unter
  den Ranggleichen kommen in den 8 Twanger-Runden nicht vor; `TwangerTests` prüft nur einen eindeutigen nächsten. Vorschlag:
  synthetischer Test mit zwei gleich weit entfernten, gleich gut sichtbaren Gegnern (Original `0129:28CF` `jng` → erster gewinnt).
- **P3-3 Testlücke Wand 4 (Warp).** `ComputerSichtProbeTests.cs#L80` verlangt nur die Wände {0, 1, 2, 3}; keine der 25
  Probe-Runden hat Warp. Der Code behandelt 4 wie keine Wand (Mengen `U129:0EEA`/`14B4`/`21E0` = {1, 2, 3}, im Code
  `WallKind.Sticky or Elastic or Accelerate`), das ist laut Disassembly richtig, aber für Hilfsobjekt-Wahl und Flug nicht gegen
  die Probe belegt. Vorschlag: je eine Runde Rifleman und Lob & Shoot mit Wand 4.
- **P3-4 Doku/Restcode.** `ComputerContext.cs#L11` sagt weiterhin „Core does not know the screen“, obwohl der Kontext jetzt
  `Screen` (A000:0) trägt und Rifleman/Twanger daraus lesen. `Intelligence.PlanWithHelper` (`Intelligence.cs#L188`) hat keinen
  Aufrufer mehr außerhalb von `IntelligenceTests` (Lob & Shoot und Twanger nutzen `PlanThrough`). Vorschlag: Satz anpassen,
  `PlanWithHelper` entfernen oder als Testhilfe kennzeichnen.

Erwartet offen, bestätigt (Issues offen, durch diesen PR nicht berührt außer wie genannt): #229 (C8/C9 in `runde.md` §6.5 – nur
§6.6 wurde hier nachgezogen), #232, #233 (siehe P3-1), #234.

## 3. Ausgeführte Prüfungen

Einrichtung: `tools/claude/fetch-reference.sh` (+ `bilder`), `tools/claude/setup-workspace.sh`, `dotnet --version` 10.0.402.
`git ls-remote https://github.com/kaaasi/bomb-referenz HEAD` → `00983050…` (Zugriff ok).

`tools/pruefen.sh` (alle drei Läufe, Head `4dba2f6`):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2728 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2485 | 0 | 92 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2485 | 243 | 0 |

(Ein erster Lauf ohne `bilder/` hatte 51 rote Bildtests – Umgebung, nicht Code; nach dem Laden der Bilder wie oben.)
Gezielt: `--filter ComputerSicht` 26/26, `ComputerWurf` 113/113, `Computer` 362/362. CI zum Head: `build` success.

Probe: `python3 -I tools/reverse-engineering/computer_sicht.py befunde` (4× ok), `… runde --jobs 2` (Fälle 0–24 `ok`),
`… csharp > gen.cs; diff gen.cs <eingecheckt>` → identisch.

Disassembly `ndisasm -b16` von `BOMB.EXE` ab `0x04B30` (= `U129:2200`) bis `2F4D`, verglichen mit `Twanger.cs`:
Neigung `|(Δy + 2·(y_t − 1Ch)) / Δx|` mit `and dh,7Fh` (`2352`–`2375`), `t = ArcTan`, `h = y − 1Ch` (`23B0`), `w = Trunc(dir·h /
(Sin t / Cos t))` (`12CE:1301`/`12EE`); Aufwärtslinie `x + w/d·k`, `y − h/d·k`, Wert −3 bei Farbe 2 (`2519`); Abwärtslinie ab
`(x + w, y − h)` mit `+`, −1 (`2689`); Wert −1 für sich selbst, Tote, eigenes Team (`2279`–`22E4`); Ränge, Löschen unter dem
höchsten, `1000 − Trunc(Abstand)`, erster mit größtem Wert (`26B2`–`28F5`); Rückkopie `2913`, Ziellinie mit Richtung nach
Spielernummer (`29B0`), Rückkopie `2DD2`; Kraft `Random(51) + 950` (`2D3B`), Winkel, Waffe 2..4 nach Radius 15/30/60 bei Wert
> 990, sonst Laser bei Bestand > 100 (`2DEE`–`2EB6`); ohne Wand Hilfsobjekt Rifleman `0E9C`, `Move` 12h hin/zurück, `[VMT+4]`,
`Done [VMT+8]`, dann eigenes `01D0` (`2EC6`–`2F3E`). Keine Abweichung.

Merge: `git diff 3b553d0 4dba2f6` berührt `Lobber.cs`, `WindlessWit.cs`, `WindMaster.cs`, `ComputerDrawing.cs` und die
`ComputerWurf*`-Tests nicht; Konfliktdateien (`ComputerContext` – `screen` hinter `log`, `Intelligence.Create`, `TurnSession`,
`computer.md` §8–§10) sind konsistent, `docs/arbeitspakete.md` nur im eigenen Statusabschnitt. Teil 5 und Merge in einem
Commit (Force-Push abgelehnt) erschwert das Nachvollziehen, ist aber durch die bitgleiche Probe abgesichert.

Mutationen (temporär im Arbeitsbaum, danach `git checkout`; Core-Tests `--filter Computer`, UI `PlayfieldComputerSicht`):

| Nr | Mutation | Ergebnis |
|---|---|---|
| M1 | Twanger aufwärts −3 → −2 | rot (7) |
| M2 | Twanger nächstes Ziel `>` → `>=` | **grün** (P3-2) |
| M3 | Lob & Shoot: Hilfsobjekte Rifleman/Lobber vertauscht | rot (8) |
| M4 | `PlanThrough` ohne Rückkopie | Testlauf hängt (Plan nie offen; kein Timeout im Test) |
| M5 | Rifleman ohne ÷ 10 bei tieferem Gegner | rot (15) |
| M6 | Hilfsobjekt-Init ohne `Random(4)` | rot (6) |
| M7 | Rundenbildschirm ohne Aufschub für die Linien | rot (1 UI) |
| M8 | Twanger ohne Wert 1000 vor der Ziellinie | rot (9) |

Akzeptierte `[APPROX]`: Sichtlinien ein Bild lang (`PlayfieldComputerSicht`; Original: Rechenzeit der Planung);
`Twanger.cs` Ausnahme bei Ziel 0 (`U129:28F7` nähme Satz 0) – im Spiel unerreichbar, da gerankte Spieler stets
`1000 − Abstand > 0` haben und ohne lebenden Gegner die Runde endet.
Annahmen (nicht geprüft): `SetColor(Spieler + 19)` und der Pufferinhalt `DS:E5BC` danach sowie `DS:47AE`/`47B4` beim Hilfsobjekt
sind ohne Leser (laut PR); die Probe-Runden bleiben damit bitgleich, ein Leser wurde nicht gesucht. Rifleman `0F0A` und
Lob & Shoot `14D4` nur über die Probe geprüft, nicht zusätzlich per Disassembly.
