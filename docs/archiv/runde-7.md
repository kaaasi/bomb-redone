# Runde 7 – Testversion v0.9, Ton und Tempo wie im Original (Entwurf 16.12.2026, abgeschlossen 24.12.2026)

Entscheidungen R7-D1 bis R7-D14 (`entscheidungen.md`). Ergebnis: **v0.9 als nicht öffentliche Testversion, vom Nutzer unter Windows getestet**
(24.12.2026, Paket zu `89b8011`: keine Fehler aufgefallen). Ton und Bildtempo sind an die Aufnahmen des Originals angeglichen.

| Ergebnis | Stand |
|---|---|
| Testversion | `release-v09` #393 (Review #396), P3 #398 |
| Katalog der Erweiterungen | #394; Reihenfolge R7-D11 |
| Ton zum Bild | `ton-zeit` #402 (Review #403), `ton-versatz` #407 (#408), `ton-uhr` #413 (Erstreview #415), `ton-abschuss` #421 (#423) |
| Ersatzschrift | `schrift-pfeile` #414 (#416) |
| Bildtempo | `bild-tempo` #424 (#425), `cri-tempo` #427 (#429), `erd-bewegung` #431 (#432) |
| Fehlende Töne | `cri-sirene` #436 (#438), `todesbild-ton` #439 (#441), `resttoene` #443 (#445) |
| Zieltempo | `zieltempo` #451 (#452) |
| DOSBox- und Windows-Aufnahmen | Sitzungen 11–17: bomb-referenz#28–#37 |
| Leitstelle | Pläne #390 (#391, #392), #442 (#447, #448); Entscheidungen #387, #388, #395, #399; Modellwahl #409 |

**Bekannte, entschiedene Grenzen:** Die CRI-Sirene ist nach den Aufnahmen nachgebaut und gemessen, aber nicht vom Nutzer gehört (R7-D14). Die
Planungszeit der Computer vor dem ersten Befehl fehlt weiter (A121). Vor jeder öffentlichen Veröffentlichung sind die Lizenzhinweise zu
vervollständigen (R7-D7). Messungen: `analyse/ton.md` §12, `analyse/zug.md` §9.

**Offene Issues am Rundenende:** #453 (P3 zum Zug, geht in den P3-Lauf am Ende von Runde 8), #450 (Klärungen, in den Plan von Runde 8 übernommen).

## Plan und Status (Stand Rundenende)

## Runde 7 – Veröffentlichung v0.9 und Katalog der Erweiterungen (Entwurf 16.12.2026)

Runde 6 ist abgeschlossen ([archiv/runde-6.md](runde-6.md)); die originalgetreue Fassung ist fertig. Entscheidungen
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
- 24.12.2026: Spur mit #393 und #398 fertig; Test durch den Nutzer bestanden.
