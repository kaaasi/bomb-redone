# Abschlussprüfung Runde 6 (Claude) – originalgetreue Fassung

Sitzung `Bomb R6 Abschlussprüfung – Claude` (geplanter Lauf, unbeaufsichtigt), Modell Claude Opus 5.5. Geprüfter Stand: `main`
Head `ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe`, Base `b16b90b` (Gesamtreview Runde 5); geprüft wurde die ganze Fassung, nicht nur
das Delta (R6-D4 = C, `docs/prozess/anhang.md` C). Checkout nachgewiesen: `git rev-parse HEAD` = Head, `git status --porcelain` leer,
SDK 10.0.402, Originaldaten, Bilder, Spielstände und Tonaufnahmen aus `kaaasi/bomb-referenz` (`b2b5fe7`). Die parallele Prüfung
`…-abschlusspruefung-chatgpt*` wurde nicht gelesen. Nach dem Head liegt auf `main` nur #375 (E7, reine Doku).

## 1. Freigabe der originalgetreuen Fassung: **nein**

Build, alle drei Testläufe, Abdeckung (rot 0) und Markerliste (0 unklassifiziert) sind grün; die Abnahme s9 und die Probe-Sollwerte
tragen nachweislich Originalwerte (§3). Gegen die Freigabe steht **P1-1**: Fünf Tasten, die das Original jederzeit im Spiel auswertet
und die die eigene Tastenübersicht (F1) anbietet – Pause/Status (Strg+P), Ton aus (Strg+S), neue Hintergrundfarben (Strg+R),
Rotation langsamer/schneller (F3/F4) –, sind im Remake nicht verdrahtet; weder Entscheidung noch `[APPROX]` noch Issue nennt das.
Dazu fehlen die Befehlszeilenparameter samt `BOMB /NEW` aus dem Schnellstart der Anleitung (P2-1). Beide Lücken färbt die
Abdeckungskarte blau „umgesetzt“: „rot 0“ belegt deshalb nicht, dass jede Originalfunktion erreichbar ist. Nach Fix von P1-1 und
einer Entscheidung zu P2-1 (nachbauen oder begründet weglassen) genügt eine Nachprüfung des Deltas.

## 2. Befunde

Links auf den Head: `https://github.com/kaaasi/bomb-redone/blob/ec34d8d/<pfad>#L<zeile>`.

**P1-1 – Jederzeit-Tasten Strg+P, Strg+S, Strg+R, F3, F4 wirken im Spiel nicht.**
Original: Tastaturhaken `UC02:0349` (`BOMB.EXE 0x0DA09`), Tabelle in `docs/analyse/tastenhilfe.md` Z. 46–52: F3/F4 ändern
`DS:E8C2` (0x0DA4D/0x0DA68), Strg+S schaltet `DS:E8B3` und ruft `NoSound` (0x0DA93), Strg+P ruft das Statusfenster `0431:0F1B`
(0x0DADF), Strg+R die neuen Farben `0431:000C` (0x0DAF2). Remake: `src/BombRedone.UI/Screens/KeyHelpKeyScreen.cs` wertet nur F1,
Strg+Q (und F10 über den Boss) aus, `PlayfieldRoundScreen.cs:172` nur Strg+M; `Scancode` (`src/BombRedone.Core/Turn/TurnInput.cs:9-26`)
kennt P, R, S, F3, F4 nicht; `new StatusWindow` gibt es nur in `src/BombRedone.Tools/RenderCommand.cs:86`. Die Übersicht bietet
die Tasten an (`KeyHelpScreen.cs:44-46`), `tastenhilfe.md` Z. 51–52 nennt P und R „umgesetzt“ (nur die Bausteine sind es).
Beleg: `grep -rn 'StatusWindow' src --include=*.cs` → nur Definition und `RenderCommand.cs`; Probe (temporärer Test im Worktree,
`dotnet test tests/BombRedone.Desktop.Tests --filter ProbeAnyTimeKeys`, Strg+P bzw. Strg+S im Zug über `FlowRun`): beide rot – Bild
vor/nach Strg+P gleich, nach Strg+S und Schuss weiter Tonbefehle. Fix: Tasten im Haken nachbauen (je Druck eine Wirkung, else-Kette
wie im Original), Regressionstests; Abdeckung/`tastenhilfe.md` korrigieren.

**P2-1 – Befehlszeilenparameter fehlen (`BOMB /NEW`, `SKIP`, `PT`/`PV`, CFG-Schalter, …).**
Original: Auswertung ab `O2:6611` (`BOMB.OVR 0x06BF9`), Schlüsselwörter als Pascal-Strings u. a. `NOCRUDE` 0x62A9, `SKIP` 0x62BD,
`NEW` 0x62C2, `SHOWMEM` 0x62D0; `BOMB.DOC` Z. 31 (Schnellstart mit `/NEW`) und Z. 511 ff. („COMMAND LINE PARAMETERS“: Parameter
überschreiben die Voreinstellungen). `NEW` setzt `DS:E8BF` – der in `docs/anforderungen/menue.md` Z. 11/75 als „Bedeutung offen“
geführte Sonderweg ohne Menü (`O2:3D6A`). Remake: `src/BombRedone.Desktop/Program.cs` liest keine Argumente;
`grep -rn 'GetCommandLineArgs\|string\[\] args' src --include=*.cs | grep -v Tools` → leer. Entschieden ist nur `DEBUG` (R6-B1).
`docs/analyse/abdeckung-grafik/farben.csv` Z. 459 färbt `O2:6611` (5659 Byte) blau allein über Treffer in `GameConfig.cs`.
Vorschlag: Entscheidung nach `AGENTS.md` §2.9 (nachbauen / Teilmenge `NEW`+`SKIP`+CFG-Schalter / begründet weglassen, grau mit Beleg).

**P2-2 – R4-B4 nur teilweise: eine zu kurze `*.TWS` beendet das Programm statt ins Hauptmenü zu führen.**
`docs/entscheidungen.md` R4-B4: „nicht gelesen werden (Lesefehler, zu kurz) … zurück ins Hauptmenü“. `SavedGame.Take`
(`src/BombRedone.Formats/SavedGame.cs:140`) wirft `SavedGameException(TooShort)`, `GameFlow.Load` behandelt sie wie den falschen
Kopf und endet (`src/BombRedone.Desktop/GameFlow.cs:255-258`, `return null`); nur `SaveReadException` (I/O) führt ins Menü (:260-263).
Beleg: temporärer Test im Worktree (in `GameFlowTests`: `s5-1-grundfall` als `GAME.TWS`, letzte 10 Byte abgeschnitten, Laden, dann
`Assert.True(run.Host.IsRunning)`), `BOMB_REQUIRE_GAMEDATA=1 dotnet test tests/BombRedone.Desktop.Tests --filter ProbeShortFile` →
`Failed: 1`, „Saved game ends at offset 880 inside the team table (needs 890 bytes)“, Programm beendet. Fix: `TooShort` (bei
passendem Kopf) wie R4-B4 ins Menü, oder R4-B4 vom Nutzer präzisieren lassen.

**P2-3 – Testlücke: der echte Programmablauf (`GameFlow`) ist für Runde und Optionen nicht gegen das Original abgesichert.**
Die Abnahme s9 treibt die Partie über einen eigenen Treiber (`tests/BombRedone.UI.Tests/Screens/S9Battle.cs:133-138`:
`PlayfieldOptions.FromConfig`, eigene `RoundSettings`, `new TurnSettings()`); `GameFlow.PlayRound`
(`src/BombRedone.Desktop/GameFlow.cs:286-301`) baut diese Werte selbst. Statisch stimmen beide überein (Reihenfolge und
Zufallsaufrufe gegen `O3:7847`, `O3:2417` nachgelesen), aber kein Test bindet sie. Beleg (Mutation im Worktree, je
`BOMB_REQUIRE_GAMEDATA=1 dotnet test tests/BombRedone.Desktop.Tests`): Crumble/Tanks-Fall der Runde auf `0, false` → weiter
`Passed: 123`; Wind der `PlayfieldOptions` auf 0 → `Passed: 123`; Kontrolle (Sollwert in `GameFlowEndS9Tests` verfälscht) →
`Failed: 1`. Vorschlag: gemeinsame Fabrik für die Rundeneinstellungen oder ein Desktop-Test, der s9 Spiel 1 über `FlowRun` mit dem
Startwert `6BA01211` spielt und `RandSeed`/Feld mit `S9Battle` vergleicht.

**P3** (Sammel-P3, gehören zu #372):
1. `GameFlow.cs:225` Doc-Kommentar „…end result and back to menu“ veraltet seit dem s9-Fix (`:335-341` endet); dazu bekannt
   `docs/analyse/feld.md` Z. 537.
2. `src/BombRedone.Audio/BombRedone.Audio.csproj:6` verweist auf `Formats`, genutzt wird nur `Core.Sound`
   (`grep -rn 'using BombRedone' src/BombRedone.Audio` → nur `Core.Sound`); widerspricht „Desktop → Audio → Core“ (`AGENTS.md` §4).
3. `docs/arbeitspakete.md` Z. 206 (`statistik`) und Z. 243 (`p3-runde-6`) melden „Review offen“, die PRs #340 und #356 sind gemergt.
4. `docs/prozess/anhang.md` B (Z. 25 „Lage im privaten Repo“) nach E7-Änderung (#375) zu aktualisieren.
5. Umgebung: Ohne `tools/claude/fetch-reference.sh ton` scheitern 16 Tontests (`PlayfieldSoundS7/S8SessionTests`) mit Daten;
   `CLAUDE.md` „Umgebung einrichten“ nennt nur `bilder`. Kein Produktfehler (mit `ton`: grün), Einrichtungshinweis ergänzen.
6. Testlücke: `src/BombRedone.Desktop/SpeakerOutput.cs` (Puffer, `SubmitBuffer`) ohne Test (`grep -rln SpeakerOutput tests` →
   nur ein Kommentar); `SpeakerSynth` ist mit unabhängig nachgerechneten PIT-Werten getestet.
7. Testlücke (bekannt, `[APPROX]`): `…OriginalTests` der Menü-, Options-, Spielerauswahl-, Team-, Wertungs-, Einkaufs- und
   Statusbildschirme vergleichen mit selbst erzeugten Prüfsummen („RecordedChecksum“, ehrlich markiert); bis auf die Teamwertung
   (keine Team-Play-Aufnahme, `wertung-einkauf.md` §7) sind sie zusätzlich durch Bildtests s7–s9 belegt.
8. `GameFlow.cs:217-219`: `BattleOptions.From(SaveGlobals).Games` beim Laden ungenutzt (Mutation `+2` überlebt); harmlos, da
   `BattleSequence.FromSave` die Spielzahl aus dem Stand nimmt.
9. Verdacht: `TeamStanding.AverageWins` (`src/BombRedone.Core/Economy/TeamStandings.cs:20`) rechnet mit `double` ohne Marker; ungenutzt.

## 3. Ausgeführte Prüfungen

```
tools/pruefen.sh                     (ohne Option, Head ec34d8d, nach Nachladen von `ton`)
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3347 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`)   | 2784 | 0 | 251 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2784 | 563 | 0 |
Ergebnis: bestanden
```

Erster Lauf ohne `ton`: 16 Fehler, alle `PlayfieldSound*SessionTests` (fehlende WAV, P3-5); danach gezielt 18/18 grün, dann voller
Lauf wie oben. `abdeckung_grafik.py gamedata --out <tmp> --stand ec34d8d`: 514 Funktionen, grün 223, gelb 3 (A081, A054, A135),
blau 16, grau 272, **rot 0**, Probe Bytes/Anzahl `True`; `farben.csv` gleich der eingecheckten, `abdeckung.html` nur im Stand-Vermerk
anders. `markerliste.py`: Rückgabe 0, **0 unklassifiziert** (nur „Klasse ohne Marker (entfallen)“). `originalschutz_pruefen.py`:
keine Originaldateien.

**Entscheidungen** (`docs/entscheidungen.md`, je gegen Code/Doku): E1–E6, R1-D1…D6, R1-schrift-1, GR1-1, R2-D1…D10, R3-D1…D4,
R4-D1…D7, R4-B1…B3, R5-D1…D4, R6-D1…D3, R6-B1, P-0912 umgesetzt bzw. erledigt (z. B. E6 `Presentation.cs:16-31`, F12
`DesktopGame.cs:86`; R1-D5 `GameConfig.cs:42-43`; R2-D2 Real48 in allen Physikpfaden; R4-D5 `ComputerShopping.cs:34` `[APPROX]`;
R4-B1 `DesktopInput.cs:160`; R4-B2 `BossFont.cs`; R6-D2/B1 `abdeckung_grafik.py` GREY). R4-B4 teilweise (P2-2). R6-D5 hinfällig,
dokumentiert. E7 stand am Head auf „privat“, das Repo ist öffentlich; auf `main` durch #375 nachgetragen (Rest P3-4).
Architektur (§4) per grep: in Core kein `Random.Shared`, `new Random(`, `DateTime.Now`, `Stopwatch`, `TickCount`; Core ohne UI/Audio/
Xna, UI ohne Xna/Audio, Audio nur von Desktop eingebunden.

**Abläufe gegen Disassembly (Stichproben, stimmen):** Hauptprogramm `0000:04DB–052C` (Menü einmal, `O3[0]`, CloseGraph, `O3[1]`,
Ende) = `GameFlow` mit `GameFlowEndS9Tests`; Spielfolge `O3:7847` (Mischen `O3:2417` je Spiel, Bonus, Autosave vor Sortierung SP10,
Wertung, SetEnergy SP12, Dialog, Einkauf außer nach dem letzten Spiel, Löschen SP11) = `BattleSequence`; in O3 ruft nur `2417`
`Random` (`runde.py randoms`); Laden (`O2:3F03–3F99`, Wertung zuerst SP4, `Random(4)` je Computer SP3); Spielerauswahl (`Random(7)`,
`O2:0078` mit `Random(4)`, Teamnamen `Random(11)`); F1-Übersicht: 57 Texte bytegleich ab `BOMB.EXE 0x70F5`, `tastenhilfe.py befunde`
ok; Ton `ton.py befunde` T2–T5 ok; Boss gegen `s5_13` (`BossScreenPictureTests`); Strg+Q mit Exitcode 1.

**Tests (Herkunft der Sollwerte):** Kein Zirkelschluss bei als Original ausgewiesenen Werten. Nachgerechnet: `VgaDrawTests`
Ellipse (`cf26a5d5…`) und `BgiDrawTests` Linien (`a1e412d5…`) mit `feld.py --gamedata … call` aus dem emulierten Original identisch;
`RawImageTests.cs:120-121` = `sha256` der Originalbytes; `SavedGameSynthetic.cs:19-21` mit `tws.py` reproduziert (Zweitimplementierung,
nicht Original). Mutation `Tones.Flight` 600 → 601: `Failed: 3` von 52 (Filter `Sound`). Abnahme s9: Bild-/Videovergleich gegen
Aufnahmen, Startwerte aus den Sternen.

**Bestätigt offen, nicht neu gemeldet:** #372 (Sammel-P3), #360 (`pruefen.sh` wertet „aborted“/„crash“ in Testnamen), #365
(`wertung-einkauf.md` §7 „fehlt“); `[APPROX]`/Klassen `restliste-v1-klassen.csv` (141: K 70, E 47, D 15, V 9), darunter A053
(Übergänge), A134 (Blende); `bildvergleich-s9.md` §8 (Spiel-2-Anfang, Einkauf eines Menschen, Ende nach Exit nicht aufgenommen);
R6-B1 (`BOMB DEBUG` nicht nachgebaut).

**Nicht geprüft:** Pixelvergleich Einkauf/Dialog/Wertung über die vorhandenen Bildtests hinaus, Tonfolgen einzeln gegen `folgen.tsv`,
Maus-Hotkeys des Menüs, `PlayfieldTurnDriver` gegen die Wartepunkte des Treibers, Gesamtlauf s9 durch `GameFlow` (P2-3).
Alle Proben liefen in temporären Worktrees außerhalb des Repos; nichts davon ist committet.
