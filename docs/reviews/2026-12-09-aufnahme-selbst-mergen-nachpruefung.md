# Nachprüfung PR #254 – Aufnahme-Agent merged Daten-PR selbst

Nachprüfung von `docs/reviews/2026-12-09-aufnahme-selbst-mergen.md` (bisher geprüfter Head `a4fe428`). Geprüft: Base `403f88a`,
Head `e9bf65a`, Delta `a4fe428..e9bf65a`. Reviewer: Claude Sonnet 5.5 (frische Sitzung, keine Mitarbeit am PR).
Nur Codelesen: reiner Doku-PR, kein Build, kein `tools/pruefen.sh`.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head `e9bf65a`. Beide P2 und alle drei P3 des Erstreviews sind behoben, die vier Stellen
(`AGENTS.md` §2 Nr. 4 und §6, `zusammenarbeit.md` §6, `entscheidungen.md` P-0912) stimmen überein. Kein P0–P2 offen.
Nur Codelesen: CI entfällt (siehe unten), Originaldaten-Nachweis ist bei reiner Doku nicht nötig.

## 2. Gegenbeispiele erneut ausgeführt (Head `e9bf65a`)

| Befund | Probe | Ergebnis |
|---|---|---|
| P2 Entscheidung fehlt | `grep -n "P-0912" docs/entscheidungen.md` | Z. 69: Tabellenzeile mit Datum 09.12.2026 – **behoben** |
| P2 Ausnahme in §2 Nr. 4 / §6 | `grep -n "P-0912\|09.12" AGENTS.md docs/prozess/zusammenarbeit.md` | `AGENTS.md` Z. 30 und 114, `zusammenarbeit.md` Z. 110–111 – **behoben**; „statt der Merge-Prüfung“ nun ausdrücklich (Z. 111, `dosbox-aufnahme.md` Z. 62, P-0912) |
| P3 „Schritt 6“ | `grep -n "Schritt 6" docs/vorlagen/dosbox-aufnahme.md` | Z. 62 „nach Schritt 6 des Ablaufs oben“ – **behoben** |
| P3 „nicht mergen“ | `grep -n "nicht mergen" docs/vorlagen/dosbox-aufnahme.md` | Z. 33 „(Ausnahme automatische Aufnahme: unten Nr. 5)“ – **behoben** |
| P3 „deren README“ | `grep -n "README der Aufnahme" docs/vorlagen/dosbox-aufnahme.md` | Z. 60–61 nennt `original/spielstaende/README.md` und `bilder/<aufnahme>/README.md` – **behoben** |

## 3. Befunde (neu, nur P3)

- **P3 – „Schritt 4“ in Nr. 5 mehrdeutig** (`docs/vorlagen/dosbox-aufnahme.md` Z. 60). „Prüfung aus Schritt 4“ meint
  den Hauptablauf (Größe, SHA-256, Format, Maße); im Abschnitt „Automatische Aufnahme“ ist Nr. 4 „Nichts erfinden“. Nr. 3 desselben
  Abschnitts sagt „wie in Schritt 4“ – vorbestehend, im Erstreview schon vermerkt. Vorschlag: „aus Schritt 4 des Ablaufs oben“.
  Probe: `sed -n 40,62p docs/vorlagen/dosbox-aufnahme.md`.
- **P3 – Nachbarstellen nicht angepasst, ohne Widerspruch im Sinne der Ausnahme.** `AGENTS.md` Z. 55 („ablegen nur Leitstelle und
  Nutzer per PR“) und `dosbox-aufnahme.md` Z. 9 regeln das Ablegen, nicht das Mergen; `CLAUDE.md` Z. 45 („Mergen nur als Leitstelle“)
  betrifft `bomb-redone`, und `CLAUDE.md` weicht bei Widerspruch `AGENTS.md`. `video-bilder.md` Z. 13 „gemergt wird vom Nutzer“ gilt für
  die nicht automatische Videobild-Ablage, die nicht unter P-0912 fällt (die Ausnahme nennt ausdrücklich „automatische DOSBox-Aufnahme“).
  Kein Handlungsbedarf; ein Halbsatz in `CLAUDE.md` Z. 45 („in `bomb-redone`“) würde Fehllesungen vermeiden.
- **P3 – Form.** Z. 61–62 von `dosbox-aufnahme.md` sind 222 bzw. 199 Zeichen lang (Umbruch der Umgebung ~130); `git diff --check`
  meldet nichts. Nur Lesbarkeit.

## 4. Besonders geprüft

- **Reiner Doku-PR, CI entfällt:** `git diff --stat 403f88a e9bf65a` → 4 Dateien (`AGENTS.md`, `docs/entscheidungen.md`,
  `docs/prozess/zusammenarbeit.md`, `docs/vorlagen/dosbox-aufnahme.md`), 15 Einfügungen, 6 Löschungen. `gh api …/pulls/254/files`
  nennt dieselben vier Pfade. `build.yml` Z. 9 und 12: `paths-ignore: ['docs/**', '**/*.md']` – alle vier Pfade ausgenommen;
  `gh api …/commits/e9bf65a…/check-runs --jq .total_count` → 0. „CI entfällt, nur Doku“ bestätigt (`zusammenarbeit.md` §6 Nr. 3).
  Keine Originaldaten, Bilder oder gesperrten Dateitypen im Diff.
- **Widerspruchsfreiheit:** Alle vier Stellen nennen dieselbe Ausnahme, denselben Geltungsbereich (Daten-PRs der automatischen
  DOSBox-Aufnahme, Referenz-Repo), dasselbe Datum (09.12.2026) und verweisen auf `dosbox-aufnahme.md` Nr. 5 bzw. P-0912.
  `AGENTS.md` §2 Nr. 4 → §6 → `entscheidungen.md` P-0912 → Vorlage Nr. 5 ist zyklenfrei; `zusammenarbeit.md` §6 verweist zurück
  auf Vorlage und P-0912. Die Regeln 2 (nie direkt auf `main`) und 3 (ein Branch – ein Agent) bleiben unberührt.
- **Delta nur zum Erstreview:** `git diff --stat a4fe428 e9bf65a` → 4 Dateien (+8/−4); `AGENTS.md` (§2 Nr. 4 neu), `entscheidungen.md`
  (neu), `zusammenarbeit.md` (neu), Vorlage (Verweise, README-Pfade, Schritt-Bezug, „statt der Merge-Prüfung“). Keine Änderung
  der Bedingungen in Nr. 5 außer der Präzisierung; SHA-Bindung des Merge-Befehls unverändert.

## 5. Ausgeführte Prüfungen

- `git rev-parse HEAD` auf `refs/pull/254/head` = `e9bf65ae101292d5b89e92a4cb16a2d3284dc18c`; `git status --porcelain` leer;
  `gh api …/pulls/254` → Head/Base wie genannt, kein Draft, keine Labels.
- `git diff 403f88a e9bf65a` vollständig gelesen; `git diff --check` leer; Greps der Tabelle in Abschnitt 2.
- `tools/pruefen.sh` nicht ausgeführt (kein Code betroffen). Keine `[APPROX]`-Stellen betroffen.
