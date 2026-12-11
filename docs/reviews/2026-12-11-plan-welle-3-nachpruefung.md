# Nachprüfung: Plan Runde 4 Welle 3 (`speichern`, `bilder-s5`) – PR #269

Base `46432f48672c94d82427eeab5a96a87feb831ab3` · Head `9a4155e296c919cc48677f2a2387abe1a572fbe3` · Reviewer: Claude (frische Sitzung, Sonnet 5.5)
Vorgänger: `docs/reviews/2026-12-11-plan-welle-3.md` (geprüfter Head `4058d537b5895ac2b182c1ea97b987f5998d7d30`). Delta `4058d53..9a4155e`.
Prüfart: reiner Doku-PR, **nur Codelesen** (kein Build, kein `tools/pruefen.sh`).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. P2-1, P2-2 und P3-1 sind behoben, kein neuer Befund über P3. Keine Nutzerentscheidung offen.

## 2. Befunde

| ID | Stand | Beleg (erneut ausgeführt) |
|---|---|---|
| P2-1 | **behoben** | `git diff 4058d53 9a4155e` ergänzt in „Dateien“ von `speichern` die Berührungsliste („Minimal, Begründung im PR“): F10-Hook in `UI/Screens/PlayfieldTurnDriver.cs`/`PlayfieldRoundScreen.cs` und `Core/Round/*`, lesender bzw. minimaler Zugriff auf `Core/Economy/*`, `Core/Setup/*`, `Core/Playfield/RoundSequence.cs`; Konfliktregel „Rebase-Konflikte löst `bilder-s5`“. `ls`: alle genannten Dateien und Ordner existieren; `grep -rni boss src --include=*.cs` trifft weiter nur `GameConfig.cs`/`ConfigCommand.cs` (Hook fehlt im Code, wird jetzt freigegeben). Konfliktregel passt zur Integrationsfolge `speichern` → `bilder-s5`, die Fix-Dateien von `bilder-s5` (`Playfield/*`, `Round/*`, `UI/Screens/Playfield*`) decken die Liste ab. |
| P2-2 | **behoben** | Plan: Core-Abbild führt **Rohbytes** des geladenen Stands mit (unbelegte Felder, Einkauf +2Ah..+5Dh, Fremdtext); Sichern nach Laden bytegleich; nicht rekonstruierbare Felder bei neuem Zustand je Feld `[APPROX]` mit Verweis auf `spielstand.md`; #266 und #267 genannt. `gh api issues/266`, `/267`: beide offen, Titel „Satz +24h ist ein Word“ bzw. „DS:47D8 nach CRI im Gelände 0“ – passen. Abnahme (1) nennt „unbelegte Felder wie oben“, Abnahme (2) „danach Sichern bytegleich zur Datei“ ist damit erfüllbar. |
| P3-1 | **behoben** | Plan: „Boss-Taste und Notsicherung ‚BOSS‘ bei Speichermangel in Einheit `UC02`/`0C02`“, Probe „prüft beide Wege: Taste und Speichermangel“. `spielstand.md` Z. 151 (`UC02`, Taste) und `re-grundlagen.md` Z. 31 (`0C02`, Speichermangel) bestätigen die Zuordnung. |
| P3-2 | **offen, erwartet** (Bestätigung, kein Mangel) | Überlapp `speichern`/`bilder-s5` jetzt nur über die ausdrücklich genannte Berührungsliste; sonst eindeutig getrennt (`ScoreBattleFlow`, `MenuScreen`, `Core/Battle/*` nur `speichern`; `Score*`/`Shop*` für `bilder-s5` nur lesend). |

Keine neuen Befunde. Hinweis ohne Mangel: Der Satz „Welle 3: Dateien je Spur wie oben“ in „Zuständigkeit für gemeinsame Dateien“ schließt die Berührungsliste ein („wie oben“); eindeutig genug.

## 3. Geprüft (ohne Befund)

- **Reiner Doku-PR:** `git diff --stat 46432f4 9a4155e`: 1 Datei (`docs/arbeitspakete.md`), 64 Einfügungen, keine Löschung; `gh api …/pulls/269/files` nennt nur diese Datei; Head laut API = `9a4155e`, Base = `46432f4`. Delta `4058d53..9a4155e` = 1 Commit, 1 Datei, 5 Zeilen neu bzw. 15 Zeilen geändert. CI entfällt (`paths-ignore` Doku), nach `zusammenarbeit.md` §6 Nr. 3 „entfällt, nur Doku“.
- **Berührungsliste und Konfliktregel eindeutig:** Dateien benannt, Bedingung („minimal, Begründung im PR“), Richtung der Auflösung (`bilder-s5`) und Reihenfolge stimmen überein.
- Reste des Plans unverändert zum Vorreview; dort Geprüftes (Fundstellen, Bildnummern, Modellwahl) nicht erneut geprüft.
- **Akzeptierte `[APPROX]`:** keine neuen; Plan verlangt `[APPROX]` je nicht rekonstruierbarem Feld.

## 4. Ausgeführte Prüfungen

`git rev-parse HEAD` (Checkout PR-Head) = `9a4155e…`, `git status --porcelain` leer; `git diff 4058d53 9a4155e`, `git diff --stat`, `gh api pulls/269` und `…/files`, `gh api issues/266` und `/267`, `ls` der freigegebenen Pfade, `grep` Boss im Code und `0C02`/`UC02` in den Doku-Dateien. Kein Build, keine Tests (nur Doku).
