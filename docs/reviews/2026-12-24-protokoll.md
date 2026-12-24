# Erstreview Fehlerprotokoll (PR #461)

- **PR:** #461 · **Base:** `9f64755d6516e0135b5be141b63ca62611c9563c` · **Head:** `edba178550a6c35f7d6da847612eedaaed4ee94f`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · 24.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; Proben und Mutationen in getrennten Arbeitskopien

## 1. Merge-Empfehlung

**Nein** für diesen Head, aus zwei Gründen:

- **P2-1:** Namen von Spielständen mit Leerzeichen und bestimmte Ordner stehen im Protokoll, obwohl `docs/spielen.md` das ausschließt.
- **P2-2:** Ein neuer Test scheitert mit Originaldaten in 5 von 7 vollen Läufen, `tools/pruefen.sh` ist damit meist rot.

Beide Fixe sind klein; danach genügt die Delta-Prüfung der Leitstelle. Erfassung des Fehlers, Rückgabewert, Aufräumen im Normalfall,
Spielablauf und Wiedergabe verhalten sich wie im Paket verlangt.

## 2. Befunde

### P2-1: Namen von Spielständen und Ordner bleiben im Protokoll stehen

[`ErrorReport.cs`, `Part` und `SavedGame()`, Zeilen 390 und 508](https://github.com/kaaasi/bomb-redone/blob/edba178550a6c35f7d6da847612eedaaed4ee94f/src/BombRedone.Desktop/ErrorReport.cs#L390)

**a) Spielstände.** Das Muster nimmt nur Zeichen ohne Leerraum. Der Namenseditor lässt Leerzeichen im Namen aber zu (`SaveSession.Rename`).
Probe: `Rename("ANNA MEY")`, Laden einer fehlenden Datei, danach Speichern auf einen vollen Datenträger (tmpfs), Fehler an `Crashed`:

| Name | Zeile unter „Meldungen“ | Zeile unter „Fehler“ |
|---|---|---|
| `ANNA` | `Saved game … cannot be read: ….TWS` | `No space left on device : '…/….TWS'` |
| `ANNA MEY` | `Saved game ANNA MEY cannot be read: ANNA ….TWS` | `No space left on device : '…/ANNA ….TWS'` |

Der zweite Weg ist ein echter Absturz: `SaveDialog` fängt Schreibfehler nicht ab.

**b) Ordner mit Apostroph am Wortende.** Das ganze Programm unter Linux mit `--replay "…/Hans' Spiele/fehlt.bombrec" --report` schreibt
`Could not find file '…/Hans' Spiele/fehlt.bombrec'`. `D:\Hans' Spiele\gamedata\BOMB.EXE` wird ebenso zu `…\Hans' Spiele\gamedata\BOMB.EXE`.

**c) Weitere Formen, nur am Filter geprüft** (`PrivateText.Clean`), im Programm kein Weg dorthin gefunden:

- `\\?\UNC\nas-mueller\jörg\x.txt` → `UNC\nas-mueller\jörg\x.txt`
- `D:\Jörg Müller` am Ende einer Meldung → `…\Jörg Müller`
- `file:///home/anna/x.txt` bleibt unverändert
- `… has already been added. Key: Anna` bleibt unverändert

Vorschlag: Leerzeichen in beiden Zweigen von `SavedGame()` zulassen, `\\?\UNC\` wie `\\` behandeln, und einen Pfad in Anführungszeichen bis
zum schließenden Zeichen vor Leerraum, Satzzeichen oder Zeilenende als Ganzes ersetzen. Testfälle aus der Tabelle und aus b) ergänzen.

**In Ordnung:** `C:\Users\Jörg Müller\…`, `C:\Users\JOERG~1` (auch am Pfadende), `C:\Users\a`, `\\SERVER\Freigabe\x`, Klammern und Kommas im
Ordner, Benutzer- und Rechnername in anderer Schreibweise, Werte in Hochkommas auch in inneren und zusammengefassten Ausnahmen. Heißt der
Benutzer „Bomb“, bleiben Aufrufliste und Typnamen vollständig. Der Name „a“ bleibt außerhalb von Pfaden stehen, das ist im Code begründet.

### P2-2: `A_defect_in_a_battle_is_reported_with_its_recording` scheitert meistens

[`ErrorReportTests.cs`, Zeilen 192–193](https://github.com/kaaasi/bomb-redone/blob/edba178550a6c35f7d6da847612eedaaed4ee94f/tests/BombRedone.Desktop.Tests/ErrorReportTests.cs#L192):
Der Test verlangt `UnsteadyOutput.Note(` und `PlaybackLoop.Update(` in der Aufrufliste. Laufen vorher andere Tests, übersetzt der JIT beide
Methoden optimiert und setzt sie in den Aufrufer ein; dann fehlen die Zeilen.

- `BOMB_REQUIRE_GAMEDATA=1 dotnet test tests/BombRedone.Desktop.Tests -c Release`: in 5 von 7 Läufen rot, darunter beide Läufe von
  `tools/pruefen.sh`. Allein (`--filter A_defect_in_a_battle`) 5 von 5 grün.
- In einem roten Lauf steht `UnsteadyOutput.Play(…)` direkt unter dem Fehler, `Note` und `PlaybackLoop.Update` fehlen.
- Mit `NoInlining` an `Note` bleibt der Test unzuverlässig: Dann fehlt `PlaybackLoop.Update(`.
- Die CI sieht das nicht, weil sie keine Originaldaten hat.

Das Protokoll selbst ist richtig, der Test erwartet zu viel. Vorschlag: gegen `error.StackTrace` vergleichen (jede Zeile ohne Ordner kommt vor)
oder nur Methoden verlangen, die nicht eingesetzt werden können.

### P3-1: Voller Datenträger hinterlässt Bruchstücke und mehr als 10 Dateien

[`ReportFiles.Write`, Zeilen 328–353](https://github.com/kaaasi/bomb-redone/blob/edba178550a6c35f7d6da847612eedaaed4ee94f/src/BombRedone.Desktop/ErrorReport.cs#L328): Ein angefangenes Protokoll gilt als
„anderes Spiel war schneller“, und der Versuch beginnt unter dem nächsten Namen neu. Probe auf vollem tmpfs mit 10 alten Protokollen: Jeder
Absturz lässt ein Bruchstück (4 bis 8 KB) und eine leere Datei zurück, danach sind es **11** Dateien. Nach drei Abstürzen sind 5 der 10 alten
Protokolle gelöscht. Die Meldung sagt richtig „Kein Fehlerprotokoll“, der ursprüngliche Fehler bleibt erhalten.
Vorschlag: nur das Anlegen wiederholen, bei einem Schreibfehler die eigene Datei löschen, erst nach dem Schreiben aufräumen. Passt zu #458.

### P3-2: Verstellte Uhr

Bei 10 Protokollen mit Datum 2099 überlebt von drei neuen nur das letzte, die alten bleiben für immer. Dasselbe Verhalten wie bei den
Aufzeichnungen (#458), gemeinsam lösen.

### P3-3: Umwege wegen der Dateigrenzen

- **Name über den Zeitpunkt:** Fehlerrisiko gering. Eine ältere Aufzeichnung derselben Sekunde wird ausgeschlossen; nur zwei Starts in derselben
  Sekunde nennen zwei Namen. Die Lösung hängt aber daran, dass die erste Zeitabfrage die der Aufzeichnung ist, und das sichert nur ein Test.
- **`--report` außerhalb von `ProgramOptions`:** `--replay --report` (Datei vergessen) gilt als Wiedergabe der Datei `--report`, das Protokoll nennt
  `Wiedergabe von: --report`. Alle anderen Reihenfolgen und Wiederholungen stimmen.

Empfehlung für den Aufräumlauf: `ProgramRun` gibt den Dateinamen heraus, `ProgramOptions` liest beide Parameter.

### P3-4: Testlücken

Zwei Mutationen bleiben grün: `lock (_sync)` in `Crashed` durch eine wirkungslose Sperre ersetzt, und das Warten am Ende von `Finished` entfernt.
Das Verhalten des Heads ist richtig (Abschnitt 3), ein Rückschritt fiele nicht auf.

### Erwartet offen, bestätigt

Probe unter Windows durch den Nutzer; Stapelüberlauf, nativer Absturz und Beenden von außen nicht erfassbar; #453 und #458 offen (P3-Lauf).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, `bilder` und `ton` geladen): **nicht bestanden**, einziger Fehler ist P2-2; `--schnell` danach ebenso
(3765/1/0). CI auf dem Head: Build grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3765 | 1 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3148 | 0 | 298 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3148 | 618 | 0 |

- **Gegenbeispiele** (ganzes Programm, Linux, Xvfb, Fehler in einer Kopie eingebaut): Ausnahme im laufenden Programm im Hauptfaden und in einem
  Hintergrundfaden, 9 Fäden gleichzeitig (3-mal), Absturz beim Beenden (3-mal), kein Bildschirm, fehlende `BombRedone.UI`/`.Core`/`.Formats`: jeweils ein
  Protokoll, Rückgabewert 134, Meldung der Laufzeit vorhanden, kein Hängen. Fehler mitten in der Partie und fehlende MonoGame-Bibliothek: über die Tests der Spur. Fehlende
  Originaldateien mit `--report`: Protokoll mit Meldung der Startprüfung. Fehlendes Tongerät: Grund im Namen des Geräts.
- **#450 P3-2:** Wiedergabe mit Ausnahme ohne `--report`: kein Protokoll, Meldung nennt den Parameter; mit `--report`: Protokoll mit „Wiedergabe von“.
- **Bitgleich zur Base:** 4 Partien mit Originaldaten (68 200 Updates): Tonbefehle, Bilder (jedes 10. Update) und Aufzeichnungen gleich, bis auf
  den Commit im Kopf und die davon abhängigen Prüfsummen.
- **Meldungsfenster:** Signatur, Zeichensatz und Schalter durch Lesen richtig. Probe in C mit denselben Aufrufen und der `SDL2.dll` des Pakets
  unter Wine 9.0: im Fenster, im Vollbild und aus einem Hintergrundfaden sichtbar und schließbar; `alcGetString(0x1013)` liefert den Gerätenamen.
  Das .NET-Programm selbst lief nicht unter Wine (keine Windows-Laufzeit erreichbar).
- **Mutationen:** 20, davon 16 rot. Grün: die zwei aus P3-4 und `NoInlining` → `AggressiveInlining` (Grund nicht untersucht).
  Ohne `if (_crashed) return;` kein eindeutiges Ergebnis: Der zuständige Test allein hängt (nach 280 s abgebrochen), der Klassenlauf meldete grün.
- **`docs/spielen.md`:** stimmt bis auf „Nicht enthalten“ (P2-1) und „die letzten 10“ in den Fällen P3-1 und P3-2.
- **Akzeptierte `[APPROX]`:** keine neuen.
