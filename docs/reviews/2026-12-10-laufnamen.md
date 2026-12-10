# Review PR #257 – Namensregel für Läufe und Sitzungen

- Geprüft: PR #257, Base `fa2440dc885871c47a32d49d5b9a9d1d21aae1bd`, Head `34e2d190dfede2a5399cd4ff4082b91064c18566`
- Reviewer: Claude (Sonnet 5.5), frische Sitzung, keine Mitarbeit am PR. Geplanter Lauf, unbeaufsichtigt.
- Checkout nachgewiesen: `git rev-parse HEAD` = Head-SHA, `git status --porcelain` leer.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Reiner Doku-PR (3 Dateien, +7/−1), Regel des Nutzers vom 10.12.2026 steht eindeutig in
`AGENTS.md` §6, `CLAUDE.md` und `docs/prozess/anhang.md` F; kein Widerspruch zu bestehenden Namensangaben. Offen sind nur P3-Nits.

## 2. Befunde

Kein P0–P2.

- **P3 – `CLAUDE.md` Z. 53: Absatz falsch einsortiert.** „Name der Sitzung“ steht unter „GitHub aus der Sitzung“; eine Leerzeile
  trennt ihn von der Liste darüber (Aufzählung zerfällt in zwei Listen). Beleg: `git diff fa2440d..34e2d19 -- CLAUDE.md`
  (Hunk zeigt `+` Leerzeile vor `+- **Name der Sitzung:**`). Besser: Leerzeile entfernen, Punkt unter „Umgebung einrichten“ oder
  „Rolle in diesem Projekt“ setzen.
- **P3 – Beispiele nicht ganz einheitlich.** `AGENTS.md` Z. 111: `Bomb R4 DOSBox Sitzung 5` hat kein „ – <Art>“, `anhang.md` F
  schreibt `Bomb R<runde> <spur> – <Art>` für geplante Aufgaben vor, `spur-start.md` Z. 73
  `Bomb R<runde> <spur> – Fortsetzung <n+1>`. Das ist kein Widerspruch (`<name>` ist die allgemeine Form, F die engere), aber
  `<name>` ist nirgends definiert; ein Satz „Spur/Aufgabe: `<spur> – <Art>` nach `anhang.md` F“ in `AGENTS.md` würde es klären.
- **P3 – Kurzaufrufe nennen den Namen nicht.** `docs/vorlagen/review-anfrage.md`, `leitstelle-start.md`, `dosbox-aufnahme.md`
  enthalten keine Namensangabe (Beleg: `grep -rn "Bomb R" docs/vorlagen` → nur `spur-start.md` Z. 73). Die Regel greift also
  nur über das Lesen von `AGENTS.md`; für Reviews durch ChatGPT im neuen Chat (Kurzaufruf, kein Pflichtschritt „Name nennen“) ist
  das schwach. Kein Fehler dieses PR, ggf. Folge-PR.
- **P3 – Eigener Fall „außerhalb einer Runde“ offen.** Prozess-PRs wie dieser haben keine eindeutige `<runde>`; die Regel sagt
  nicht, was dann gilt. Verdacht, kein Beleg.

## 3. Ausgeführte Prüfungen

- `git diff --stat fa2440d..HEAD`: `AGENTS.md` 3+, `CLAUDE.md` 3+, `docs/prozess/anhang.md` 1+/1−. Keine Code-, Test-, Workflow-
  oder Originaldateien. `gh api …/pulls/257/files` bestätigt dieselben drei Dateien. CI entfällt damit sachlich (kein C#, keine
  Skripte); `tools/pruefen.sh` nicht ausgeführt, weil nichts Prüfbares geändert ist.
- Verweise: `AGENTS.md` §6 ist „Git und Pull Requests“ – Verweis aus `CLAUDE.md` und `anhang.md` korrekt.
- Konsistenz: `grep -rnE "Bomb R|rename_conversation|Namen geplanter"` über `*.md` (ohne `docs/archiv`, `docs/reviews`):
  `anhang.md` F, `spur-start.md` Z. 73, `AGENTS.md`, `CLAUDE.md` – alle vereinbar mit `Bomb R<runde> <name>`.
- Regel „auch lokal“: `AGENTS.md` nennt „geplant, lokal oder im Chat; auch Reviews, Fortsetzungen, Aufnahmen“ – abgedeckt.
- `CLAUDE.md` vs. `AGENTS.md`: `CLAUDE.md` verweist auf §6, widerspricht nicht („Bei Widerspruch gilt AGENTS.md“).
- Akzeptierte `[APPROX]`: keine (Doku-PR). Annahme: das Werkzeug `rename_conversation` existiert nicht in jeder Umgebung; die
  Formulierung „z. B.“ und der Rückfall „in der ersten Antwort nennen“ decken das ab (nicht geprüft).
