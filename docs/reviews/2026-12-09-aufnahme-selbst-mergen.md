# Review PR #254 – Aufnahme-Agent merged Daten-PR selbst

Geprüft: Base `403f88a`, Head `a4fe428`. Reviewer: Claude Sonnet 5.5 (frische Sitzung, keine Mitarbeit am PR).
Nur Codelesen: reiner Doku-PR, kein Build, kein `tools/pruefen.sh`.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Die Entscheidung des Nutzers (09.12.2026) ist in der automatischen Aufnahme eindeutig umgesetzt.
Kein P0/P1. Die P2-Punkte sind Doku-Lücken und können als Folge-PR (oder im selben PR) behoben werden.

## 2. Befunde

Belege sind Befehle auf dem Head; „Probe“ = `grep`/`git` im Klon.

- **P2 – Entscheidung fehlt in `docs/entscheidungen.md`.** `AGENTS.md` §2 Nr. 9 verlangt „Ergebnis mit Datum in
  `docs/entscheidungen.md`“. Probe: `git diff --stat 403f88a a4fe428` → nur `AGENTS.md`, `docs/vorlagen/dosbox-aufnahme.md`;
  `grep -n "09.12" docs/entscheidungen.md` → leer. Die Ausnahme steht nur in Vorlage und §6, ohne Ort der Grundsatzentscheidung.
- **P2 – Ausnahme kollidiert nicht ausdrücklich mit Regeln, die sie berührt.** `AGENTS.md` §2 Nr. 4 („keine Freigabe der
  eigenen Arbeit“) und `docs/prozess/zusammenarbeit.md` §6 (Überschrift „von Leitstelle oder Nutzer“, Z. 108) nennen die Ausnahme
  nicht; Probe: `grep -n -i "aufnahme" docs/prozess/zusammenarbeit.md` → leer. Der Agent merged seinen eigenen PR ohne
  unabhängiges Review. Das ist vom Nutzer gewollt, aber ein Leser von §2/§6 erfährt es nicht. Vorschlag: ein Halbsatz in §2 Nr. 4
  und §6 („Ausnahme: Daten-PRs der automatischen Aufnahme, siehe `dosbox-aufnahme.md`“). Offen bleibt auch, ob die Merge-Prüfung
  §6 (Nr. 1–8) für diese PRs entfällt; Nr. 5 der Vorlage nennt eigene Bedingungen und die SHA-Bindung, sagt aber nicht „statt §6“.
- **P3 – „Schritt 6“ ist mehrdeutig.** Neue Nr. 5 des Abschnitts „Automatische Aufnahme“ sagt „Issue im Code-Repo nach Schritt 6“.
  Im selben Abschnitt ist Nr. 6 „Grenzen“; der Issue-Schritt ist Nr. 6 „Abschluss“ im Hauptablauf (Z. 34–35). Vorschlag:
  „nach Schritt 6 des Ablaufs oben“. Dieselbe Uneindeutigkeit besteht schon bei „Schritt 4“ (Nr. 3, vorbestehend).
- **P3 – Hauptablauf Nr. 5 sagt weiter „nicht mergen“** (`dosbox-aufnahme.md` Z. 33), ohne Hinweis auf die Ausnahme. Gewollt
  (Auftrag: nicht automatische Aufnahme bleibt), und der Abschnitt „Automatische Aufnahme“ überschreibt per „mit diesen
  Änderungen“; ein Verweis „(bei automatischer Aufnahme siehe unten)“ in Z. 33 würde Fehllesungen vermeiden.
- **P3 – „deren README“ unklar.** Nr. 5 erlaubt Änderungen nur unter `original/spielstaende/`, `bilder/` „und deren README“.
  Der Hauptablauf legt READMEs je Aufnahme an; ob eine Wurzel-README des Referenz-Repos gemeint ist, bleibt offen. Videos
  (`videos/` laut `AGENTS.md` §2 Nr. 1 nur im Code-Repo-Arbeitsverzeichnis relevant) liegen nach dem Text ebenfalls unter `bilder/`; unkritisch.

Geprüft ohne Befund:
- **Eindeutigkeit:** Einleitung (Z. 10) und Nr. 5 benennen „bei der automatischen Aufnahme vom Agenten selbst“; `AGENTS.md` §6 nennt
  dieselbe Ausnahme mit Verweis und Datum. Beide Stellen stimmen überein.
- **Nur Referenz-Repo:** Befehl `PUT repos/kaaasi/bomb-referenz/pulls/<nr>/merge -f sha=<head> -f merge_method=merge` – SHA-gebunden.
  Das Code-Repo bleibt Leitstelle/Nutzer: `CLAUDE.md` Z. 45 („Mergen nur als Leitstelle“) betrifft `bomb-redone` und widerspricht nicht.
- **Bedingungen prüfbar:** (a) Prüfung Schritt 4 (Größe, SHA-256, Format, Maße) – selbstattestiert, aber in der README je Datei
  belegt; (b) nur erlaubte Pfade – per `GET pulls/<nr>/files` prüfbar; (c) `main` unverändert – Vergleich Basis-SHA gegen
  `main`, sonst Rebase. Unsichere Dateien und über 50 MB bleiben draußen. Nachträgliche Stichprobe des Nutzers ist festgehalten.
- **Branch-Regel:** `AGENTS.md` §2 Nr. 2 (nie direkt auf `main`) bleibt gewahrt, der Merge läuft über PR.
- **Umfang:** `gh api repos/kaaasi/bomb-redone/pulls/254/files` → genau 2 Dateien, 9 Zeilen hinzu, 4 entfernt; keine Originaldaten,
  keine Bilder (Originalschutz nicht berührt). Reiner Doku-PR, CI entfällt (kein Code, keine Projektdateien).

## 3. Ausgeführte Prüfungen

- `git diff 403f88a a4fe428` (Diff vollständig gelesen), `git diff --stat` (2 Dateien), `gh api …/pulls/254/files`.
- `grep -n -i "merg"` in `dosbox-aufnahme.md`, `CLAUDE.md`, `entscheidungen.md`, `zusammenarbeit.md` (Widerspruchssuche).
- Head-Stand: `git rev-parse pr254` = `a4fe428`; Base `origin/main` = `403f88a`.
- `tools/pruefen.sh` nicht ausgeführt (kein Code betroffen). Keine `[APPROX]`-Stellen betroffen.
