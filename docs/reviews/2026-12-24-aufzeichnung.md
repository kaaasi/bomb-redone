# Erstreview Aufzeichnung (PR #456)

- **PR:** #456 · **Base:** `8468d2b2bba56bf8b73a1ffc879d654078879e2a` · **Head:** `4792c0dc249ec62b0a6f80d7f8785034c1924954`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · 24.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; eigene Proben und Mutationen in getrennten Arbeitskopien

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. In acht eigenen Läufen sind Zufall, Bild, Ton und Spielstände bitgleich zur Base. Die Wiedergabe erreicht jeden der drei harten Abbrüche mitten im Update und ändert nichts auf dem Datenträger.
Alle vier Befunde sind P3. P3-1 widerspricht dem Prüfpunkt „kein Hängen, keine unbegrenzte Speicheranforderung“ der Anfrage, betrifft aber nur absichtlich veränderte oder sehr große fremde Dateien, nicht das Spiel und
nicht die Abnahme („abgeschnittene oder beschädigte Datei ohne Absturz“ ist erfüllt).

## 2. Befunde

### P3-1: Manipulierte oder sehr große Dateien können die Wiedergabe anhalten oder ohne Meldung beenden

Die Prüfsumme schützt vor Beschädigung, nicht vor Absicht. Drei Fälle, jeweils mit `RecordingCopy`/`RecordingWriter` aus `ReplayRig.cs` (gültige Prüfsummen) und `rig.Start(…, replay: datei)`:

| Datei | Ergebnis |
|---|---|
| Update 400 mit vergangener Zeit `900_000_000_000 s` | hängt (nach 20 s abgebrochen); mit einem Jahr 11,8 s Stillstand |
| Kopf mit `Build` aus 1 Mio. Zeichen / 20 Mio. Zeichen | 5,6 s und 25 GB Speicherdurchsatz / nach 20 s noch nicht fertig |
| Kopf mit `Build` aus 2 000 Zeichen | 59 Zeilen, „Press any key to quit.“ liegt unter dem Bildrand |
| fremde Datei, 5 GB (nur Nullen) | `OutOfMemoryException`, nicht abgefangen: Absturz statt Meldung (Container mit begrenztem Speicher) |

- Zeit: [`GameReplay.cs`, Zeile 74](https://github.com/kaaasi/bomb-redone/blob/4792c0dc249ec62b0a6f80d7f8785034c1924954/src/BombRedone.Desktop/GameReplay.cs#L74) übernimmt jeden Wert, `PaletteRotation.Advance` holt ihn Tick für Tick nach.
  Vorschlag: Zeiten weit über dem, was das Fenster liefert, als beschädigt ablehnen.
- Meldung: [`ReplayScreen.cs`, `Wrap`](https://github.com/kaaasi/bomb-redone/blob/4792c0dc249ec62b0a6f80d7f8785034c1924954/src/BombRedone.Desktop/ReplayScreen.cs#L95) kopiert je Zeile den ganzen Rest (quadratisch). Vorschlag: Länge der Kennung beim Lesen begrenzen.
- Größe: [`Recording.Load`](https://github.com/kaaasi/bomb-redone/blob/4792c0dc249ec62b0a6f80d7f8785034c1924954/src/BombRedone.Desktop/Recording.cs#L38) liest alles, bevor die ersten 8 Bytes geprüft sind. Vorschlag: erst Kennung und Dateigröße prüfen.

Ohne Befund: 400 Dateien mit zufällig veränderten Inhalten und gültigen Prüfsummen (keine Ausnahme, jede mit Meldung), 150 MB aus lauter `HeldSame` (1,2 s), Ordner statt Datei.

### P3-2: Bei vollem Datenträger verdrängen leere Aufzeichnungen die brauchbaren

[`RecordingFiles.Create`](https://github.com/kaaasi/bomb-redone/blob/4792c0dc249ec62b0a6f80d7f8785034c1924954/src/BombRedone.Desktop/RecordingFiles.cs#L31) löscht zuerst die älteste Datei und legt dann eine neue an, die auch nach einem Schreibfehler liegen bleibt und mitzählt.
Probe: tmpfs mit 64 KB, zehn vorhandene Aufzeichnungen, Rest gefüllt, zehnmal `new GameRecorder(() => RecordingFiles.Create(…))` mit Schreiben bis zum Fehler. Danach ist keine der zehn alten Dateien mehr da, nur zehn abgebrochene zu 4 096 Bytes.
Das Spiel läuft wie verlangt weiter. Vorschlag: eine Datei löschen, deren Kopf nicht vollständig geschrieben wurde, und erst nach dem Kopf aufräumen.

### P3-3: Nach einer vorgestellten Uhr bleibt nur die jeweils letzte Aufzeichnung

„Älteste“ richtet sich nach der Ortszeit im Namen (`Own`, `RecordingFiles.cs`). Probe: zehn Läufe mit Uhr 2030, danach drei mit 24.12.2026. Jeder neue Start löscht die Aufzeichnung des vorigen Laufs, die zehn aus 2030 bleiben.
Nach der Rückstellung auf Winterzeit gilt dasselbe im Kleinen für eine Stunde. Eine Aufzeichnung nach einem Absturz ist dann mit dem nächsten Spielstart weg; die Wiedergabe selbst löscht nichts. Vorschlag: neue Läufe hinter dem neuesten vorhandenen Namen einreihen oder in
`docs/spielen.md` erwähnen.

### P3-4: Testlücken

Diese Mutationen bleiben in `RecordingTests` und `ReplayGameTests` grün (44 von 44):

- `GameRecorder.BeginUpdate`: `Signed(input.MouseX - _mouseX)` → `Signed(0)`, die waagerechte Mausposition fehlt in der Datei
- `ProgramRun.ReplayFlow`: `replay.Header.Drive` → `inputs.Drive`, Laufwerk des Abspielrechners im Boss-Bildschirm
- `GameReplay.EndUpdate`: Vergleich von `ExitCode` entfernt

Der Code ist richtig: 50 000 zufällige `ScreenInput` (alle Felder, dazu Zeit) und das Laufwerk kommen in meiner Probe unverändert zurück. Ein solcher Hin-und-zurück-Test ist kurz und läuft ohne Originaldaten.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, `bilder` und `ton` geladen): bestanden.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3677 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3061 | 0 | 296 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3061 | 616 | 0 |

`tools/originalschutz-selbsttest.sh`: bestanden; ohne die Zeile in `.gitignore` bzw. ohne `.bombrec` in `GUARDED_SUFFIXES` schlägt er fehl. CI auf dem Head: grün.

- **#450 P3-1:** Prozess mit `Kill` mitten im Update beendet, dreimal: in einem Tonbefehl, in der Abfrage der gehaltenen Tasten, kurz nach dem Schreiben eines Spielstands. Ein neuer Prozess spielt bis zu genau diesem Update und erreicht denselben Stand der Tonbefehle.
  Codelesen: `Held`, `TurnEnded`, `Clock`, `Config` und alle fünf Methoden von `ISaveStorage` schreiben vor der Rückgabe, mit `bufferSize: 0`. Mit Puffer werden drei Tests rot.
- **Ausnahme mitten im Lauf, abgeschnittene und beschädigte Datei:** Tests der Spur laufen und werden bei Rückmutation rot (letztes Update nach Beschädigung behalten; Ausnahme am Ende verschluckt).
- **(1) Eingaben:** eigene Suche in Desktop, UI, Core, Audio und Formats nach Zeit, Zufall, Threads, Dateien, Umgebung, Kultur, statischem Zustand und Hash-Reihenfolgen: nichts über die Tabelle im PR hinaus. Alle `Draw`-Methoden der Bildschirme gelesen, keine ändert Zustand.
  Gegenprobe: Wiedergabe ganz ohne Bild und mit anderem Tongerät stimmt an allen Prüfpunkten.
- **(2) Bitgleich zur Base:** eigene Probe, auf der Base über `GameFlow`/`PlaybackLoop` wie das alte `DesktopGame`, auf dem Head über `ProgramRun` mit Aufzeichnung. Acht Läufe, 81 880 Updates mit unregelmäßiger Zeit und ausgelassenen oder doppelten Bildern: Computerpartien, geladene Partien, Teams, Speichern,
  Boss-Taste (Leertaste, Esc), `BOMB.CFG`; vier davon mit `SpeakerOutput` und Prüfsumme der Samples. RandSeed, Bild, Tonbefehle, `ResetElapsedTime`, Endergebnis und Spielstände sind gleich (`cmp`). Reihenfolge von Update, Ton und Bild, Startprüfung und Rückgabewert in `DesktopGame` sind unverändert.
- **(3) Datenträger:** Namen, Inhalte und Zeiten aller Dateien vor und nach acht Wiedergaben gleich; eine Wiedergabe ruft `RecordingFiles.Create` nie auf. Zwei Spiele zur selben Sekunde: zwei Dateien, gleiches Spiel. Wiedergabe einer noch laufenden Aufzeichnung geht.
  Ordner im Lauf gelöscht (Linux), Datenträger voll: das Spiel läuft weiter. Nicht anlegbarer Ordner: Test der Spur, bei Rückmutation rot.
- **(5) Inhalt:** kein Ordner-, Benutzer- oder Rechnername in der Datei; Fehler ohne Meldungstext. Keine Originaldateien im Diff.
- **(6) Messung** (Linux-Container): 2,5–2,9 MB je Spielstunde; je Update 0,0014 bis 0,0021 ms mehr als ohne Aufzeichnung.
- **(7) `docs/spielen.md`:** stimmt mit dem Verhalten überein. Fenster unter Xvfb: aufgezeichnet, mit `kill -9` beendet, wiedergegeben; Marke und Schlussmeldung sichtbar (nur Titelbild).
- **Mutationen:** 17 im Programm, 14 rot, 3 grün (P3-4).

**Erwartet offen, bestätigt:** Probe unter Windows und Schreibzeit dort (hier nicht prüfbar, auch nicht gesperrte Dateien unter Windows); eine Abweichung fällt spätestens am nächsten Prüfpunkt auf (alle 300 Updates); #453 ist unberührt.

**Akzeptierte `[APPROX]`:** keine neuen.
**Annahme:** Der Vergleich deckt das Fenster selbst nur durch Lesen von `DesktopGame` und den Xvfb-Lauf ab.
