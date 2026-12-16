# Nachprüfung PR #390 – Plan Runde 7 (Spur `release-v09`)

Reviewer: Claude (Sonnet 5.5), geplanter Lauf, frische Sitzung ohne Mitarbeit am PR. Nachprüfung von
`docs/reviews/2026-12-16-plan-runde-7.md` (PR #391). Bisher geprüft: `138a55f6aeea539b452d7eb369336855791fc28e`.
Jetzt: Head `9a122ea2297d6ed0fda2cef51a8f7a7be829177a`, Base `15962b242d2a7122fb1d0654d7380fae3dd205af`.
Checkout verifiziert (`git rev-parse HEAD` = Head, `git status --porcelain` leer). Delta `138a55f..9a122ea` = zwei Dokumente
(`docs/arbeitspakete.md`, `docs/entscheidungen.md`): **nur Dokumentprüfung/Codelesen**, `tools/pruefen.sh` nicht ausgeführt,
Originaldaten nicht geprüft, Workflow nicht ausgeführt (Actions-Pfad aus der Sitzung gesperrt).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head, als Plan. P2-1, P2-2, P2-3 und P3-A…P3-C sind im Plan so behoben, dass `release-v09` ohne Rückfrage
umsetzbar ist. R7-D5 = C ist richtig umgesetzt. Offen wie erwartet: R7-D6 (Katalog der Erweiterungen). Ein neuer P3-Hinweis (§2) ist
kein Hindernis.

## 2. Befunde

Prüfung der früheren Befunde im Delta ([`arbeitspakete.md`](https://github.com/kaaasi/bomb-redone/blob/9a122ea2297d6ed0fda2cef51a8f7a7be829177a/docs/arbeitspakete.md)):

- **P2-1 behoben.** Inhalt 1: neuer Bildschirm in `src/BombRedone.UI/Screens/` (zeichnet in `Surface`), englischer ASCII-Text mit Begründung
  (Ersatzschrift nur Zeichen 0–127), „eine Taste beendet“. Dateigrenzen enthalten `src/BombRedone.UI/Screens/` und `tests/**`.
  Abnahme verlangt Test des Bildschirms (Zeichnen, Taste → Ende) – damit ist auch P3-C (prüfbare Tastenabnahme) erledigt.
- **P2-2 behoben.** R7-D5 = C: Pflicht nur `BOMB.EXE`, `BOMB.OVR`, `BOMB1.RAW`, `BOMB2.RAW`, Werte aus `original/SHA256SUMS` als Konstanten;
  übrige Paketdateien, `BOMB.CFG`, `*.TWS` nicht geprüft; Meldung nennt „Tank Wars 3.2“. Die vier Namen sind in `GameData.PackageFiles`
  (`GameData.cs` Z. 19) und `ORIGINAL_SHA256` (`originalschutz_pruefen.py`) vorhanden, also für die Konstanten auffindbar. `GameData.Locate`-Suchorte
  nur dokumentieren – wie gefordert. Abnahme enthält „nicht gelesene Datei fehlt oder weicht ab → kein Fehler“.
- **P2-3 behoben.** Prüfschritt = SHA-256 jeder ZIP-Datei gegen `ORIGINAL_SHA256` und `BitmapFontSource.ReferenceSha256`
  (`BitmapFontSource.cs` Z. 39); Skript oder Ordnermodus erlaubt, dann `tools/originalschutz-selbsttest.sh`; `.github/scripts/**` und
  `tools/originalschutz-selbsttest.sh` stehen in den Dateigrenzen. Gegenprobe in der Abnahme (Datei mit Original-Prüfsumme im
  Ausgabeordner → rot). Build und Tests vor dem Release (wie `build.yml`, ohne Originaldaten) stehen im Plan.
- **P3-A behoben.** Zusätzlicher Auslöser `pull_request` auf `.github/workflows/release.yml` im Probe-Modus; Abnahme verlangt den
  Probe-Lauf auf dem PR statt `--ref`-Dispatch.
- **P3-B behoben.** `permissions: contents: write`; Tag nur mit `GITHUB_TOKEN` (damit `build.yml` auf `v*` nicht zusätzlich startet).
- **R7-D5 in `entscheidungen.md`** ([Z. 84](https://github.com/kaaasi/bomb-redone/blob/9a122ea2297d6ed0fda2cef51a8f7a7be829177a/docs/entscheidungen.md#L84)):
  Text deckt sich mit dem Plan (vier Dateien, SHA-256, Release 3.2, übrige nicht geprüft). Der alte Platzhalter „R7-D5 = Katalog“ ist
  überall zu **R7-D6** geworden (`grep -rn "R7-D5\|R7-D6" docs` außerhalb `docs/reviews`: nur diese drei Stellen, konsistent).
  **R7-D6 erwartet offen, bestätigt** (`docs/erweiterungen/` existiert noch nicht, Entscheidungstabelle endet bei R7-D5).

**P3-D (Hinweis, kein Beleg für Fehler) – „gelesene Dateien“ stimmt für `BOMB.OVR` nur in den Tests.** Probe:
`grep -rn "OVR" src --include=*.cs` (ohne Kommentare) → einziger Treffer ist die Liste `GameData.PackageFiles`; `BOMB.OVR` wird nur von
Tests mit Originaldaten gelesen (`tests/**/…OriginalTests.cs`), das Spiel zur Laufzeit liest `BOMB.EXE` (`BgiFontLibrary.cs` Z. 44) und
`BOMB1/2.RAW` (`TitleImages.cs` Z. 45). Die Entscheidung R7-D5 = C nennt aber ausdrücklich vier Dateien; der Plan setzt sie richtig um.
Folge: Wer nur EXE und RAW hat, bekommt eine Meldung wegen `BOMB.OVR`. Kein Handlungsbedarf für die Spur; die Leitstelle kann bei
Gelegenheit den Wortlaut „gelesene“ zu „vom Remake und seinen Tests gelesene“ schärfen. Die Spur soll R7-D5 wörtlich umsetzen
(Regel 10: nicht selbst ändern).

Neue P0–P2: keine.

## 3. Ausgeführte Prüfungen, `[APPROX]`

- `git rev-parse HEAD` = `9a122ea…`, `git status --porcelain` leer; `git diff 138a55f..9a122ea` (2 Dateien, nur Doku) vollständig gelesen.
- Querverweise R7-D5/R7-D6 per `grep` geprüft (s. o.); Dateinamen der vier Dateien gegen `GameData.PackageFiles` und `ORIGINAL_SHA256` geprüft.
- Codesuche zu P3-D (s. o.).
- Nicht ausgeführt: `tools/pruefen.sh` (nur Doku, Nachprüfung), Workflow-Probe, Rechte- und Dispatch-Prüfung (Actions-Pfad gesperrt).
- Akzeptierte `[APPROX]`: unverändert Ersatzschrift `BitmapFontSubstitute` im Release. Annahmen (nicht geprüft): Standardrechte des
  Workflow-Tokens; dass `pull_request` auf einen geänderten Workflow-Pfad für PRs desselben Repos auslöst.
