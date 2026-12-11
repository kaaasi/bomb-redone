# Review: Spur `speichern` – PR #273 (Erstreview)

Base `04b7d2dcde42a4707072b933571756508168ba30` · Head `4d39a235673206a1515012774b923bb96cd37b6c` · Reviewer: Claude (frische
Sitzung, geplanter Lauf, Opus 5.5), keine Mitarbeit an der Spur. Checkout nachgewiesen: `git rev-parse HEAD` = Head,
`git status --porcelain` leer.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Läufe von `tools/pruefen.sh` grün (2900/0/0 mit Daten), Probe reproduziert (`befunde` 6/6,
`cases` 42 Fälle, `csharp` bytegleich zu `SaveProbeData.cs`), Abnahme (1)–(4) belegt, (5) synthetisch belegt bis auf den erwartet
offenen Desktop-Ablauf. Gezielte Mutationen in Core und UI werden rot (Tabelle unten). Core ohne Dateizugriff, Berührungsliste
unberührt, Dateigrenzen eingehalten. Nur P3. `main` ist seit der Base um zwei Doku-Commits (R4-B1/B2, #274/#275) weiter;
`git merge-tree origin/main HEAD` ohne Konflikt, PR-Inhalt stimmt mit den Einträgen überein.

## 2. Befunde

| ID | Stufe | Befund und Beleg |
|---|---|---|
| SP-R1 | P3 | PR-Text schließt #266/#267 nicht (`Fixes #…` fehlt, `zusammenarbeit.md` §5 „Befunde als Issues“); beide Issues offen (`gh api repos/kaaasi/bomb-redone/issues/266` → `open`, ebenso 267), obwohl `arbeitspakete.md` „#266, #267 erledigt“ meldet. Inhaltlich erledigt: #266 Word bei `O2:02AB` (`BOMB.OVR 0x893` = `26 c7 45 24 01 00`, `mov word es:[di+24h],1`), Regressionstest `SavedGameTests`; #267 nur Doku (`spielstand.md`, XML-Doku), kein eigener Test – für P3 genügt das. Leitstelle schließt beim Merge. |
| SP-R2 | P3 | Probefall 40 (Autosave) unterscheidet die Reihenfolge Autosave → Sortierung (SP10) nicht: Mutation „`SortForRating()` vor `AfterGame`“ in `src/BombRedone.Core/Battle/BattleSequence.cs` (Methode `Rating`) lässt alle Probe-Tests grün; rot wird nur der synthetische `SaveSessionTests.The_autosave_holds_the_records_before_the_sort_of_the_rating_and_the_end_deletes_it`. Ebenso deckt Fall 41 SP12 nicht ab (Entfernen von `Image?.SetEnergy(100)` → nur `SaveSessionTests.The_rating_sets_the_energy_of_every_record_to_100` rot), weil der Rundendouble keine Energie setzt. Abgesichert ist beides, aber nur synthetisch; ein Probefall mit Sieger auf Platz 2 und Energie < 100 würde es am Original binden. |
| SP-R3 | P3 Verdacht | `DesktopGame.Load` fängt nur `SavedGameException`; eine zwischen Auswahl und Lesen verschwundene oder gesperrte Datei (`FileNotFoundException`/`IOException` aus `FolderSaveStorage.Read`) beendet das Programm mit Ausnahme statt wie das Original. Ohne Desktop-Testprojekt nicht ausführbar belegt; nur Codelesen. |

Keine Befunde über P3.

## 3. Ausgeführte Prüfungen

**Zugriff und Einrichtung:** `git ls-remote https://github.com/kaaasi/bomb-referenz HEAD` → `6a998e6…`;
`tools/claude/fetch-reference.sh`, `… bilder`, `tools/claude/setup-workspace.sh ~/referenz/original/gamedata` (Prüfsummen ok,
356 Bilder, Schriften inkl. `dosbox-0.74-3-vga-8x16.bin`); `dotnet --version` 10.0.402.

**`tools/pruefen.sh` (alle drei Läufe, Head `4d39a23`):**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2900 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2558 | 0 | 123 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2558 | 342 | 0 |

CI am Head: `build` success.

**Probe:** `python3 -I tools/reverse-engineering/speichern.py befunde` → 6× ok; `… cases` (43 s) → 42 Fälle, Dateiereignisse wie in
`analyse/speichern.md`; `… csharp` → `diff` gegen `tests/BombRedone.Core.Tests/Save/SaveProbeData.cs` leer.

**Abnahme der Spur:**
- (1) Sichern bytegleich zur Probe: Dialog 25–30, Boss 31–34, Autosave/Dialog/Löschen 40–41 (SHA-256 je Schreibvorgang) in
  `SaveSessionProbeTests` grün. Boss mitten in der Runde (`TakeRound`) nur synthetisch (`SaveRoundTests`), die Probe kennt keinen
  Rundenzustand – als `[APPROX]` ausgewiesen.
- (2) Alle 14 Stände: `SaveImageOriginalTests` (Fälle 0–17) – `RandSeed` nach dem Laden und Zahl der `Random`-Aufrufe wie die
  Probe, Sichern nach Laden bytegleich zur Datei; Rohbytes je Satz, `RawGlobals`, Teamtabelle bleiben erhalten.
- (3) `LoadProbeTests`: Menü-Laden 35–39 (Einstiegs-Seed, Name), Fall 35 bis zur nächsten Runde (Seed, Reihenfolge, SHA der Sätze).
- (4) Pixelgleich (nur Mauszeiger-Kasten 12×19 ausgenommen): Save-Dialog 6 Bilder + Namenseingabe `s3_14`–`s3_16`, Ladeauswahl
  `s2_36/37`, `s3_19`, `s6_07`, `s6_20`, erste Wertung nach Laden 9 Bilder, Boss `s5_13` ganz ohne Ausnahme samt Palette und
  Referenzschrift (`font.IsReference`). 55 Tests gezielt mit `--logger console;verbosity=normal` gesehen, keiner übersprungen.
- (5) Synthetisch: `SaveImageTests`, `SaveSessionTests`, `SaveRoundTests`, `BossScreenTests`, `SaveDialogTests`, `LoadDialogTests`,
  `ScoreBattleFlowTests`.

**Mutationen** (temporärer Worktree außerhalb des Repos, je Mutation `dotnet test` mit Originaldaten, danach zurückgesetzt):

| Mutation | Ergebnis |
|---|---|
| `SaveImage.Load`: Computer-Init mit eigenem `TurboPascalRandom(0)` statt Spiel-Random | 14 rot |
| `BattleSequence.NextGame`: `Saving?.EndOfBattle()` entfernt | 4 rot |
| `BattleSequence.Resume`: `Game + 1` | 2 rot |
| `BattleSequence.Continue`: Dialog nach Einzelwertung nie zur Teamwertung | 1 rot |
| `SaveSession.LoadChoices` ohne Sortierung | 1 rot |
| `SaveSession.Load` ohne Übernahme des Namens (SP9) | 6 rot |
| `SaveImage.SetRoundFields` ohne Energie | 1 rot |
| `BattleSequence.Rating`: `SetEnergy(100)` entfernt / Sortierung vor Autosave | je 1 rot (SP-R2) |
| `SaveDialog`: Rahmen 220 → 221 | 7 rot |
| `BossScreen`: Zeichenfarbe 15 statt Attribut 7 | 1 rot |
| `SaveImage.RecordBytes`: +24h nur Low-Byte | grün – gleichwertig (Hochbyte bleibt aus Rohbytes 0, Waffennummern < 256) |

**Fundstellen (Stichprobe):** `BOMB.OVR 0x893` (s. SP-R1); `BOMB.EXE 0x0DA09` = `cmp byte [456Eh],1` (F10 = `DS:452A`+44h);
`BOMB.EXE 0x0D77C` = Prolog `push bp; mov bp,sp; sub sp,620h` von `0C02:00BC`.

**Entscheidungen R4-B1/B2:** F10 über `BossKeyScreen` als Hülle aller Bildschirme, `WindowKeys = [F11, F12]`, 4:3 auf F12;
Boss mit `schriften/dosbox-0.74-3-vga-8x16.bin`, ohne Datei 8×8 doppelt (`[APPROX]`). `README.md` nur die Tastenzeile, im PR begründet.

**Architektur und Grenzen:** `ISaveStorage` in Core, Dateizugriff nur in `Desktop/FolderSaveStorage`; in `Core/Save`, `Core/Battle`
kein `File.`/`Directory.`/`Random.Shared`/`DateTime.Now`. Diff (`--stat`, 35 Dateien) nur in erlaubten Pfaden; `PlayfieldTurnDriver`,
`PlayfieldRoundScreen`, `Core/Round`, Economy/Setup/`RoundSequence` unverändert (nur lesend genutzt: `RoundGame`, `GameSetup`).
`spielstand.md`: neben „Leser“/„Verhalten“ zwei Tabellenzeilen (+24h, `DS:47D8`) – Auftrag #266/#267, akzeptiert.

**Akzeptierte `[APPROX]`** (wie in der Übergabe, bestätigt): Wischen nicht animiert; getippte statt gehaltene Tasten (Ladeauswahl,
Boss); Cursor-Blinken 8/8 bei 70,086 Hz; Laufwerksbuchstabe aus dem Prozessverzeichnis; Boss vor der ersten Schlacht ohne Datei;
8×8 doppelt ohne Referenzschrift; Tasten im selben Bild wie F10; `DS:47D8/47EA/47EE` wie geladen bzw. neu; `NewRecord`,
`TeamTableFor` (übrige Bytes 0); Steuerart 3 ohne Intelligenz, Art außerhalb 1..7; ungültige Datei: Meldung auf der Konsole.

**Erwartet offen, bestätigt:** Desktop-Ablauf (sichern, beenden, laden, weiterspielen, Boss) nicht interaktiv geprüft – auch in
diesem Lauf nicht (kein Bildschirm), kein Desktop-Testprojekt.

**Annahmen (nicht geprüft):** Gleichwertigkeit von Rundenabbruch per Boss (`RoundGame.Finish` + `TakeRound`) mit dem Speicherbild
des Originals mitten in der Runde; Verhalten der Leertaste nach Rückkehr in eine laufende Runde (gehaltene Taste).
