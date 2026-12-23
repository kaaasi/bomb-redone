# Arbeitspakete

Die Portierung ist in Pakete (Spuren) aufgeteilt, die parallel in eigenen Chats bearbeitet werden können. Jede Spur hat einen
Branch `paket/<name>` mit einem PR, eigene Dateien und klare Abnahmekriterien. Regeln und Einrichtung: [AGENTS.md](../AGENTS.md).
Den Status pflegt jede Spur nur in ihrem eigenen Abschnitt. Abgeschlossene Runden stehen in [archiv/](archiv/).

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Plan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)). **Spuren starten erst nach dem Go des Nutzers.**

## Aktuelle Runde: Runde 7 – Veröffentlichung v0.9 und Katalog der Erweiterungen (Entwurf 16.12.2026)

Runde 6 ist abgeschlossen ([archiv/runde-6.md](archiv/runde-6.md)); die originalgetreue Fassung ist fertig. Entscheidungen
R7-D1 = C (v0.9 als Testversion, dazu Katalog der Erweiterungen), R7-D2 = C (zunächst keine Lizenz), R7-D3 = A (Originale beschafft der
Spieler, Startprüfung), R7-D4 = C (nur Windows), R7-D5 = C (Startprüfung nur der gelesenen Dateien) vom 16.12.2026 (`entscheidungen.md`). Regeln wie Runde 6.

### Ablauf (Plan Leitstelle 16.12.2026)

| Schritt | Inhalt | Voraussetzung |
|---|---|---|
| Spur | `release-v09` (Opus) | Go des Nutzers |
| Leitstelle | Katalog der Erweiterungen `docs/erweiterungen/katalog.md`, Vorlage zur Priorisierung (R7-D6) | – |
| Veröffentlichung | entfällt für v0.9 (R7-D7 = C): Test über das Artefakt des Probe-Laufs `BombRedone-0.9.0-win-x64-…` (Lauf 49846700208, bis 23.12.2026) | – |
| Test | Nutzer testet v0.9 unter Windows; Befunde als Issues | Veröffentlichung |
| Rundenende | Fixe aus dem Test, Archiv; v1.0 und erste Erweiterungen in Runde 8 | Test des Nutzers |

### Spur `release-v09` – Veröffentlichung der Testversion

- **Inhalt:**
  1. **Startprüfung (R7-D3 = A):** Beim Start sucht das Remake die Originaldateien (`GameData.Locate`, sucht `gamedata/` schon im
     Arbeitsordner, im Ordner der EXE und darüber – Suchorte nur dokumentieren) und prüft sie gegen die SHA-256-Werte des Release 3.2
     (R7-D5 = C: nur die vier gelesenen Dateien `BOMB.EXE`, `BOMB.OVR`, `BOMB1.RAW`, `BOMB2.RAW`; ihre Werte aus `original/SHA256SUMS`
     des Referenz-Repos als Konstanten, keine Dateien). Die übrigen Dateien des Pakets, `BOMB.CFG` und `*.TWS` werden nicht geprüft. Fehlen Dateien oder weichen sie ab: neuer Bildschirm in `src/BombRedone.UI/Screens/`
     (zeichnet in `Surface`) mit englischem ASCII-Text (die Ersatzschrift ohne Originale hat nur Zeichen 0–127): welche Datei, wohin
     legen, „Tank Wars 3.2“; kein Absturz; eine Taste beendet.
  2. **Version:** `0.9.0` zentral (`Directory.Build.props`), im Fenstertitel sichtbar.
  3. **Release-Workflow (R7-D4 = C):** neuer Workflow `.github/workflows/release.yml` (`workflow_dispatch` mit Eingaben Version und
     „Probe“): `dotnet publish` nur `win-x64`, self-contained, eine ZIP mit dem Spiel (ohne `bombtool`, sofern nicht nötig);
     vorher Build und Tests wie `build.yml` (ohne Originaldaten); Prüfschritt: SHA-256 jeder Datei im ZIP gegen die Prüfsummen der
     Originale (`ORIGINAL_SHA256` in `.github/scripts/originalschutz_pruefen.py`) und der DOSBox-Schrift (`BitmapFontSource.ReferenceSha256`)
     – kein Treffer erlaubt (eigenes kleines Skript oder Ordnermodus des vorhandenen, dann mit `tools/originalschutz-selbsttest.sh`).
     `permissions: contents: write`; ohne „Probe“ Tag `v<version>` (nur mit `GITHUB_TOKEN`, damit `build.yml` nicht zusätzlich startet)
     und GitHub-Release als **Vorabversion** mit Hinweistext (Testversion, Originale erforderlich, keine Lizenz – alle Rechte vorbehalten).
     Mit „Probe“ nur Artefakt; zusätzlich Auslöser `pull_request` auf `.github/workflows/release.yml` im Probe-Modus (ein neuer Workflow
     ist per `workflow_dispatch` erst nach dem Merge aufrufbar). `build.yml` bleibt (CI-Build aller Ziele).
  4. **Anleitung für Spieler:** `docs/spielen.md` (Deutsch): Voraussetzungen, Originaldateien beschaffen und ablegen, Start, Steuerung
     (Verweis auf die Tastenübersicht F1), bekannte Grenzen (R6-B1, R6-D6, Klassen K/E in Kurzform), Speicherorte der Spielstände;
     Abschnitt „Spielen“ in `README.md`.
- **Dateien:** `src/BombRedone.Desktop/**` (Startprüfung, Titel), `src/BombRedone.Formats/GameData.cs` und eine neue Datei für die
  Prüfsummen, neuer Bildschirm in `src/BombRedone.UI/Screens/`, zugehörige Tests in `tests/**`, `.github/workflows/release.yml` (neu),
  `.github/scripts/**` und `tools/originalschutz-selbsttest.sh` (nur für den Prüfschritt), `Directory.Build.props` (nur Version),
  `README.md` (Abschnitt Spielen), `docs/spielen.md` (neu), `.github/originalschutz-erlaubt.txt` nur mit Begründung.
- **Abnahme:** Startprüfung mit synthetischen Tests (fehlt, falsche Prüfsumme, richtig, nicht gelesene Datei fehlt oder weicht ab → kein Fehler) und mit
  Originaldaten (richtig); Test des Meldungsbildschirms (Zeichnen, Taste → Ende); kein Absturz ohne Originale; Probe-Lauf des
  Release-Workflows auf dem PR (Auslöser `pull_request`) grün, Artefakt ohne Originale (Prüfschritt im Log; Gegenprobe: eine Datei mit
  Original-Prüfsumme im Ausgabeordner → rot); `tools/pruefen.sh` ohne Option (`.github/` geändert). Kein echtes Release aus der Spur.
  **Modell:** Claude Opus 5.5.

### Status release-v09

- 16.12.2026: geplant, wartet auf Go.
- 16.12.2026: Teile 1–4 umgesetzt (PR #393, Claude Code, Opus 5.5); Probe des Release-Workflows auf dem PR grün; wartet auf Erstreview.

## Nächste Runde: Runde 8 – Kleine Helfer (Entwurf Leitstelle 23.12.2026, R7-D11 = A)

Beginnt nach dem Rundenende von Runde 7 (restliche Töne #440, Hörprobe des Nutzers) und erst nach dem Go des Nutzers. Grundsatz aus
`erweiterungen/katalog.md`: Das Originalverhalten ändert sich nicht. Alle drei Erweiterungen liegen im Desktop-Projekt; Core, Audio und Zufall
bleiben unverändert. Eigene Dateien des Remakes liegen unter `%LOCALAPPDATA%\BombRedone\`, nie im Ordner der Originaldateien.

| Spur | Inhalt | Reihenfolge | Modell |
|---|---|---|---|
| `aufzeichnung` | E12: Partie aufzeichnen und wieder abspielen | 1. | Claude Opus 5.6 |
| `fenster` | E1: Fenster und Vollbild merken | 2. | Claude Opus 5.6 |
| `protokoll` | E15: Fehlerprotokoll, verweist auf die Aufzeichnung | 3. | Claude Opus 5.6 |

Gemeinsam berührte Dateien (`DesktopGame.cs`, `GameFlow.cs`, `Program.cs`, `SpeakerOutput.cs`, `docs/spielen.md`) ändert immer nur die laufende
Spur; deshalb laufen die drei Spuren **nacheinander**, jede vom `main` nach dem Merge der vorigen.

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
- **Absturzfest:** Die Eingabe eines Updates liegt auf dem Datenträger, bevor das Update rechnet.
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
- **Dateien:** neue Datei in `src/BombRedone.Desktop/`, `Program.cs`, `DesktopGame.cs`, `SpeakerOutput.cs` (nur Name des Geräts),
  `tests/BombRedone.Desktop.Tests/**`, `docs/spielen.md`.
- **Abnahme:** Test mit absichtlich ausgelöstem Fehler; Inhalt ohne persönliche Angaben; höchstens 10 Dateien zu je 1 MB, ältere werden gelöscht.
