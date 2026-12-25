# Gesamtreview Runde 8

- Unabhängiges Review durch Codex, Sitzung **Bomb R8 Codex**, 25.12.2026.
- Base `8468d2b2bba56bf8b73a1ffc879d654078879e2a` · Head `e601984b708bec580ceaa92bee29e44914b07324` (`main`).
- `git rev-parse HEAD` und `origin/main` ergaben den angegebenen Head, `git merge-base` die angegebene Base. Der Prüfbaum war sauber.

## 1. Merge-Empfehlung

**Ja** für `e601984b708bec580ceaa92bee29e44914b07324`. Beide Gegenbeispiele sind nachgestellt. Die Wiedergabe erreichte
den Abbruch und ließ im geprüften Ablauf die Dateien unverändert. Der Teiler-0-Ersatz greift in den geprüften Fällen.
Der einzige neue Befund betrifft einen seltenen Pfadnamen bei einem ausdrücklich angeforderten Protokoll unter Linux.

## 2. Befunde

### P3-1 · Ein Zeilenumbruch im Linux-Pfad lässt einen Verzeichnisteil im Fehlerprotokoll stehen

Die Fehlermeldung zu einer fehlenden Aufzeichnung gelangt über `Stop` in das Protokoll. Die Pfaderkennung endet am
Zeilenumbruch. Ein Verzeichnisname nach dem Umbruch kann damit in einer Datei stehen, die laut Anleitung zum Weitergeben
gedacht ist. Die Datei entsteht in dieser Probe lokal und nur durch `--report`.
[ProgramRun.cs#L168](https://github.com/kaaasi/bomb-redone/blob/e601984b708bec580ceaa92bee29e44914b07324/src/BombRedone.Desktop/ProgramRun.cs#L168)
· [ErrorReport.cs#L171](https://github.com/kaaasi/bomb-redone/blob/e601984b708bec580ceaa92bee29e44914b07324/src/BombRedone.Desktop/ErrorReport.cs#L171)
· [Pfaderkennung#L512](https://github.com/kaaasi/bomb-redone/blob/e601984b708bec580ceaa92bee29e44914b07324/src/BombRedone.Desktop/ErrorReport.cs#L512)

Reproduktion unter Linux mit Originaldaten im Arbeitsordner. Die fehlende Datei ist beabsichtigt. Das Spiel nach der
Wiedergabemeldung schließen.

```bash
probe="$(mktemp -d)"
XDG_DATA_HOME="$probe" dotnet src/BombRedone.Desktop/bin/Release/net10.0/BombRedone.dll \
  --replay "$probe/"$'Umbruch\nFiktiver Privatname/fehlend.bombrec' --report
rg -n 'Fiktiver Privatname' "$probe/BombRedone"/report-*.txt
```

Der Ablauf wurde mit `ProgramRun` und `ErrorReport.Finished()` ohne Fenster ausgeführt. Ergebnis war Programmcode 1,
unter „Meldungen“ stand `Fiktiver Privatname/fehlend.bombrec`. Der Pfad wurde von der echten .NET-Dateiausnahme geliefert.

**Erwartet offen, bestätigt**

- [#466](https://github.com/kaaasi/bomb-redone/issues/466) ist offen. Der seltene doppelte Druck derselben Taste und die bekannten **Testlücken** bei Aufräumen und Protokollzuordnung sind dort erfasst.
- [#472](https://github.com/kaaasi/bomb-redone/issues/472) ist offen. Entscheidung R8-D3 zum Hänger bei leerem Waffenbestand steht aus.
- Die Windows-Probe zu Schreibzeit und Wiedergabe, Mehrschirmbetrieb und Skalierung, Meldungsfenstern und Gerätenamen steht aus.

## 3. Ausgeführte Prüfungen

`REFERENZ=<privater Referenzcheckout> tools/pruefen.sh --schnell` mit SDK 10.0.402. Release-Build mit Warnungen
als Fehler bestanden. Referenzdaten aus `5dd8fdd94d55a52dbfa9bb2487dcf3fb37099d0f`, `gamedata` als Symlink.
`tools/originalschutz-selbsttest.sh` bestanden.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3892 | 0 | 0 |

- **Absturz mitten im Update.** `dotnet test tests/BombRedone.Desktop.Tests -c Release --filter FullyQualifiedName~The_replay_of_a_crashed_run_reaches_the_crash`
  bestand mit Originalstand `s6-3-computer`. Ausnahme, Update und Prüfsumme der Tonbefehle stimmten überein. In einer
  separaten Prozessprobe beendete `SIGKILL` die Aufnahme in der Abfrage gehaltener Tasten von Update 311 (Exit 137).
  Ein neuer Prozess erreichte denselben Abfragepunkt und meldete das Aufzeichnungsende. Der Dateiinhalt hatte dieselbe SHA-256.
- **Windless Wit und Twanger (#467).** `dotnet test tests/BombRedone.Core.Tests -c Release --filter FullyQualifiedName~ZeroDivisorTests`
  ergab 21 grüne Fälle. Die Rückmutation `Divisor.NonZero(d) => d` im separaten Worktree machte den Windless-Wit-Fall
  bei Winkel 0 und fünf Twanger-Fälle mit Laufzeitfehler 200 rot. Mit `computer_wurf.run_plan` aus
  `tools/reverse-engineering` lief auch das Original im Emulator in Exit 200 (`P(WIT, 2, 1, 0xE46771DA)`,
  Panzer bei (100,100) und (200,101), `BOMB.EXE` und `BOMB.OVR` aus der Referenz). `computer_wurf.py befunde` bestand.
- **Aufzeichnung, Wiedergabe und Desktop-Umbau.** `ReplayGameTests` vergleichen je Update Bild, Zufall und Ton. Geprüft
  wurden abweichende Live-Uhr, Live-Tasten und Tonausgabe, `BOMB.CFG` aus der Aufzeichnung und Dateizustände vor und
  nach Wiedergabe. Die Originalstände `s9-2-nach-spiel-2` und `s6-3-computer` durchlaufen Laden, Wertung, Rundenwechsel
  und Einkauf. Der Test mit Boss-Taste deckt Speichern und Beenden ab. Die echte Wiedergabe nutzt Speicher für
  Spielstände. Fensterzustand und Fehlerprotokoll haben eigene Schreibbedingungen (`--report` als bewusste Ausnahme).
- **Spielablauf und Originalbelege.** `LoadResumePictureTests` vergleicht den geladenen Status aus `s6-3-computer`
  pixelgenau mit `s6_08_laden-3-status.png` außerhalb des Mauszeigers. Das Bild zeigt Spiel 1 von 10 und 10.100 Punkte
  für Player 1. `AcceptanceS9Tests`, `GameFlowEndS9Tests` und die Core-Proben im Schnelllauf decken Schussverlauf,
  Rundenende, Geld und Einkauf an den Übergängen ab.
- **Bedienung (#453) und Fenster.** `PlayfieldTurnTempoTests` prüft Tastenwechsel im Loslass-Frame, Guthaben bei langen
  Verzögerungen und Takt nach angehaltenem Frame. `WindowSettingsTests` prüft Rückfälle und das Ausbleiben des Schreibens
  bei Wiedergabe. Native Windows-Integration und Schreibzeit wurden hier nicht gemessen.
- **Entscheidungen.** R8-D1 bestätigt: automatische Aufzeichnung, zehn Läufe, bei Schreibfehler bleibt das Spiel bedienbar.
  R8-D2 bestätigt: 0,001 bei genau 0, die übrigen Teiler bleiben erhalten. Die Kraftgrenze im Windless-Wit-Ersatzfall
  greift vor dem Kürzen auf 16 Bit. E1 und E15 sind mit den beschriebenen Windows-Restprüfungen im Rundenarchiv erfasst.
- **Akzeptierte `[APPROX]`.** R8-D2 samt Kraftgrenze im Ersatzfall. Bei #453 bleiben das puffergestützte Polling
  kurzer Tastendrücke und die fehlende Typematic-Wiederholung die dokumentierten Annäherungen.
- **Prüfgrenzen.** Linux, gezielte Originalbeispiele und die vorhandenen Tests. Keine Vollinventur der Physik,
  Originalbilder, Sollwerte oder Zufallsfälle. Der nicht dokumentierte Startwert des ursprünglichen #467-Zufallslaufs
  wurde durch den deterministischen Fall oben ersetzt.
