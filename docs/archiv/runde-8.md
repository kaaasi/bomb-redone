# Runde 8 – Kleine Helfer (Entwurf 23.12.2026, abgeschlossen 24.12.2026)

Go des Nutzers am 24.12.2026 für alle drei Spuren und den P3-Lauf. Ergebnis: **Fenster merken (E1), Aufzeichnung und Wiedergabe (E12) und
Fehlerprotokoll (E15) sind auf `main`**; das Originalverhalten ist unverändert bis auf die berichtigte Zeit des Richtungswechsels und die
übrigen Punkte aus #453 sowie den Fall Teiler 0 bei Computergegnern (R8-D2).

| Ergebnis | Stand |
|---|---|
| `aufzeichnung` (E12) | #456 (Erstreview #457) |
| `fenster` (E1) | #459 (Erstreview #460, Fixlauf, Delta-Prüfung der Leitstelle) |
| `protokoll` (E15) | #461 (Erstreview #462, Fixlauf, Delta-Prüfung der Leitstelle) |
| `p3-runde-8` | #464 (Erstreview #465); erledigt #453, #458, #463 |
| `teiler-null` (R8-D2) | #470 (Erstreview #471); erledigt #467: Computergegner teilen nicht mehr durch 0 |

**Offen:** Probe unter Windows durch den Nutzer (Aufzeichnung und Wiedergabe samt Schreibzeit, Fenster mit mehreren Bildschirmen und Skalierung,
Meldungsfenster, Gerätenamen; Übergaben von #456, #459 und #461). Der Fix für F11 aus „maximiert“ ist nur mit der Windows-SDL unter Wine belegt.
Die Probe unter Windows hat der Nutzer am 25.12.2026 bestanden (Fenster, Neustart, Wiedergabe, Protokoll); der Ablageort wurde danach nach
R8-D4 geändert (`userdata` neben `BombRedone.exe` statt `%LOCALAPPDATA%\BombRedone`).

**Bekannte Folge:** Aufzeichnungen lassen sich nur mit genau der Version (Commit) wiedergeben, die sie geschrieben hat.

**Offene Issues am Rundenende:** #466 (P3), #472 (Hänger ohne Waffe, Entscheidung R8-D3 des Nutzers).

## Plan und Status (Stand Rundenende)

## Runde 8 – Kleine Helfer (Entwurf Leitstelle 23.12.2026, R7-D11 = A)

Runde 7 ist abgeschlossen ([archiv/runde-7.md](runde-7.md)). Die Spuren beginnen erst nach dem Go des Nutzers. Grundsatz aus
`erweiterungen/katalog.md`: Das Originalverhalten ändert sich nicht. Alle drei Erweiterungen liegen im Desktop-Projekt; Core, Audio und Zufall
bleiben unverändert. Eigene Dateien des Remakes liegen unter `%LOCALAPPDATA%\BombRedone\`, nie im Ordner der Originaldateien.

| Spur | Inhalt | Reihenfolge | Modell |
|---|---|---|---|
| `aufzeichnung` | E12: Partie aufzeichnen und wieder abspielen | 1. | Claude Opus 5.6 |
| `fenster` | E1: Fenster und Vollbild merken | 2. | Claude Opus 5.6 |
| `protokoll` | E15: Fehlerprotokoll, verweist auf die Aufzeichnung | 3. | Claude Opus 5.6 |

Gemeinsam berührte Dateien (`DesktopGame.cs`, `GameFlow.cs`, `Program.cs`, `SpeakerOutput.cs`, `docs/spielen.md`) ändert immer nur die laufende
Spur; deshalb laufen die drei Spuren **nacheinander**, jede vom `main` nach dem Merge der vorigen.

**P3-Lauf am Rundenende (#453):** Tastendruck beim Tastenwechsel, Zeit des Richtungswechsels, Zeitverlust ab etwa
TS 85, Angaben in `zug.md` §9, Testlücken. Dateien:
`src/BombRedone.UI/Screens/PlayfieldTurnDriver.cs`, `TurnTiming.cs`, `docs/analyse/zug.md`, Tests dazu. Weitere P3 der Runde
kommen hinzu. Abnahme: roter Test vor jedem Fix, `tools/pruefen.sh --schnell`. Modell: Claude Opus 5.6.

### Spur `aufzeichnung` (E12)

- **Wann (R8-D1 = A, Nutzer 23.12.2026):** immer; die letzten 10 Programmläufe bleiben erhalten, ältere werden gelöscht. Schlägt das
  Schreiben fehl (Rechte, voller Datenträger), läuft das Spiel ohne Aufzeichnung weiter.
- **Aufgezeichnete Eingaben** (alles, wovon ein Programmlauf abhängt; vor der Umsetzung per Codesuche auf Vollständigkeit prüfen):
  1. Uhrzeit für `Randomize` (`GameFlow`, Parameter `clock`), Laufwerk des Boss-Bildschirms (`GameFlow.CurrentDrive`);
  2. je Update die vergangene Zeit (auch nach `ResetElapsedTime`), `ScreenInput` und jede Abfrage der gehaltenen Tasten;
  3. jede Antwort der Tonausgabe, die den Ablauf steuert (`TurnEnded`; hängt über `SampleQueue.SoundLeft` vom Tongerät ab);
  4. jede Antwort von `ISaveStorage` (Namen, `Exists`, gelesene Inhalte, Lese- und Schreibfehler) und der Inhalt der `BOMB.CFG`;
  5. Herkunft und Prüfsumme der beiden Schriften (Referenz- oder Ersatzschrift), Prüfsummen der vier Originaldateien;
  6. Version mit Commit-Kennung und in Abständen Prüfpunkte (`RandSeed`, Prüfsumme des Bildschirms).
- **Absturzfest:** Die Eingabe eines Updates ist an das Betriebssystem übergeben, bevor das Update rechnet. Das gilt auch für Antworten, die erst
  während des Updates entstehen (gehaltene Tasten, `TurnEnded`, `ISaveStorage`): erst sichern, dann verwenden (#450).
- **Wiedergabe** über einen Befehlszeilenparameter des Remakes (R6-D6 betrifft nur die Parameter des Originals), sichtbar gekennzeichnet.
  Spielstände liegen dabei nur im Arbeitsspeicher (eigene `ISaveStorage`, die Schreiben und Löschen nachhält); auf dem Datenträger ändert
  sich nichts. Passen Kennung, Prüfsummen, Schrift oder ein Prüfpunkt nicht: Meldung mit Grund statt falscher Wiedergabe.
- **Originalschutz:** Eine Aufzeichnung kann `BOMB.CFG` und Spielstände enthalten. Sie bekommt eine feste Endung (`.bombrec`), gesperrt in
  `.gitignore` und in `GUARDED_SUFFIXES` (`originalschutz_pruefen.py`). Originaldateien werden nie aufgenommen, eingecheckte
  Aufzeichnungen gibt es nicht; Tests erzeugen ihre selbst.
- **Dateien:** neue Dateien in `src/BombRedone.Desktop/`, dazu `DesktopGame.cs`, `GameFlow.cs`, `Program.cs`, `PlaybackLoop.cs`, `SpeakerOutput.cs`,
  `FolderSaveStorage.cs` (nur Anbindung), `Directory.Build.props` (nur Commit-Kennung, falls nötig), `.gitignore`,
  `.github/scripts/originalschutz_pruefen.py`, `tools/originalschutz-selbsttest.sh`, `tests/BombRedone.Desktop.Tests/**`, `docs/spielen.md`.
- **Abnahme:** ganze Partien ohne Fenster (`GameFlow`) aufzeichnen und wiedergeben: `RandSeed`, Bildschirm und Tonbefehle je Update gleich, auch
  mit Computern, geladenem und gespeichertem Spielstand, Boss-Taste und einer Tonausgabe, deren `TurnEnded` wechselnde Werte über 0
  liefert; Ausnahme mitten im Lauf → die Wiedergabe erreicht sie; abgeschnittene oder beschädigte Datei ohne Absturz. Höchstens 5 MB je
  Spielstunde und 0,5 ms je Update. Spielverlauf mit laufender Aufzeichnung bitgleich zur Base. `tools/pruefen.sh` ohne Option (`.github/` geändert).

### Spur `fenster` (E1)

- **Schon vorhanden:** F11 Vollbild, F12 4:3-Korrektur, ganzzahlige Skalierung (`Presentation`).
- **Inhalt:** Größe und Lage des Fensters, Vollbild und 4:3 werden beim Beenden gemerkt und beim Start wiederhergestellt. Fehlende oder
  beschädigte Einstellungen und ein nicht mehr vorhandener Bildschirm führen zur heutigen Grundeinstellung. Eine Wiedergabe ändert die
  Einstellungen nicht.
- **Dateien:** neue Datei in `src/BombRedone.Desktop/`, `DesktopGame.cs`, `tests/BombRedone.Desktop.Tests/**`, `docs/spielen.md`.
- **Abnahme:** Tests für Lesen, Schreiben und die Rückfälle; Probe unter Windows durch den Nutzer.

### Spur `protokoll` (E15)

- **Inhalt:** Bei einem Absturz entsteht eine Textdatei: Version mit Commit-Kennung, Windows-Version, Grafik- und Tongerät, Fehler mit
  Aufrufliste, Name der Aufzeichnung. Mit einem Befehlszeilenparameter entsteht sie auch ohne Fehler beim Beenden; eine Taste wird dafür nicht
  belegt. Nur lokal, keine Übertragung, keine Benutzernamen in Pfaden. Verständliche Meldung, wo die Datei liegt.
  Vor der Umsetzung festlegen und im PR begründen, ob bei einer Ausnahme während der Wiedergabe ein Protokoll entsteht (#450).
- **Dateien:** neue Datei in `src/BombRedone.Desktop/`, `Program.cs`, `DesktopGame.cs`, `SpeakerOutput.cs` (nur Name des Geräts),
  `tests/BombRedone.Desktop.Tests/**`, `docs/spielen.md`.
- **Abnahme:** Test mit absichtlich ausgelöstem Fehler; Inhalt ohne persönliche Angaben; höchstens 10 Dateien zu je 1 MB, ältere werden gelöscht.

### Status

- 24.12.2026: Runde 7 archiviert; Runde 8 wartet auf das Go des Nutzers (Leitstelle).
- 24.12.2026: Go des Nutzers für Spur `aufzeichnung`; alle vier Teile umgesetzt, wartet auf Review (#456).
- 24.12.2026: Go des Nutzers für Spur `fenster`; umgesetzt, Befunde des Erstreviews behoben, wartet auf Delta-Prüfung (#459).
- 24.12.2026: Go des Nutzers für Spur `protokoll`; umgesetzt, Befunde des Erstreviews behoben, wartet auf Delta-Prüfung (#461).
- 24.12.2026: Go des Nutzers für den P3-Lauf am Rundenende (`p3-runde-8`: #453, #458, #463); alle drei Teile umgesetzt, wartet auf Review (#464).
- 24.12.2026: Alle Spuren und der P3-Lauf gemergt; Runde 8 abgeschlossen (Leitstelle).
