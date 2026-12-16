# Review PR #386 – Rundenende Runde 6 (Archiv)

Reviewer: Claude (Sonnet 5.5), frische Sitzung ohne Mitarbeit am PR. Head `c4de70cd4064d252538929017a1e15dc8d8cacd8`, Base `84ad1dc45c217fac93dd4a8a157ab4d9a2bc8523`.
Checkout verifiziert (`git rev-parse HEAD` = Head, `git status --porcelain` leer). Der Diff enthält nur Dokumente
(`docs/arbeitspakete.md`, `docs/archiv/runde-6.md`); es ist kein Code betroffen, daher **nur Dokumentprüfung/Codelesen**,
`tools/pruefen.sh` nicht ausgeführt, Originaldaten nicht geprüft.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Kein P0–P2. Der Abschnitt Runde 6 ist vollständig und unverändert archiviert, Ergebnis-Tabelle,
Entscheidungen und „offene Issues: keine“ stimmen. Vier P3 (drei kaputte Links im Archiv, ein veralteter Verweis, Zuordnung in
der Zeile „Leitstelle“, überholter Ausblick auf Runde 7) lassen sich vor oder nach dem Merge beheben.

## 2. Befunde

**P3-1 – Drei relative Links im Archiv zeigen ins Leere.** [`docs/archiv/runde-6.md` Z. 25–27](https://github.com/kaaasi/bomb-redone/blob/c4de70cd4064d252538929017a1e15dc8d8cacd8/docs/archiv/runde-6.md#L25-L27)
übernimmt die Links aus `docs/arbeitspakete.md` unverändert, sie gelten aber ab `docs/`, nicht ab `docs/archiv/`.
Beleg (in `docs/archiv/`): Python-Probe über alle `](…)`-Ziele mit `os.path.exists`:
`runde-6.md 25 archiv/runde-5.md`, `26 analyse/abdeckung-grafik/README.md`, `27 anforderungen/wertung-einkauf.md` → 3 von 3 Links
fehlen; `runde-5.md` hat 0 von 4 kaputt (dort sind die Pfade angepasst). Fix: `runde-5.md`, `../analyse/…`, `../anforderungen/…`.

**P3-2 – Veralteter Verweis auf `arbeitspakete.md`.** [`docs/analyse/bildvergleich-s9.md` Z. 119–121](https://github.com/kaaasi/bomb-redone/blob/c4de70cd4064d252538929017a1e15dc8d8cacd8/docs/analyse/bildvergleich-s9.md#L119-L121):
„die Abnahme in `arbeitspakete.md` sind im Fixlauf … berichtigt“. Die Abnahme von Runde 6 steht nach dem PR nur noch in
`archiv/runde-6.md`; `arbeitspakete.md` hat 13 Zeilen. Beleg: `grep -rn 'arbeitspakete' docs --exclude-dir=archiv --exclude-dir=reviews`
liefert außer diesem Treffer nur allgemeine Verweise (Abschnitt „Aktuelle Runde“, eigener Statusabschnitt), die auf den Kopf
„Aktuelle Runde: keine“ zutreffen, und ältere Altlasten (`computer.md:507,519` Spur `p3-runde-4b`, `analyse/README.md:4` R1-D2),
die schon vor dem PR nicht mehr in `arbeitspakete.md` standen. Fix: „in `archiv/runde-6.md`“.

**P3-3 – Zeile „Leitstelle“ der Ergebnis-Tabelle ungenau.** [`docs/archiv/runde-6.md` Z. 15](https://github.com/kaaasi/bomb-redone/blob/c4de70cd4064d252538929017a1e15dc8d8cacd8/docs/archiv/runde-6.md#L15)
nennt als „Pläne“ #342, #343, #349, #352, #362. Laut `gh api repos/kaaasi/bomb-redone/pulls?state=all` ist #343 ein Review
(„Review: Sitzung 8 Block C (PR #342)“), #342 trägt den Titel „Bomb R6 Sitzung 8: Taste F1, Strg+Q, DEBUG“; der eigentliche
Plan der Runde, #336 („Bomb R6 Plan: Entscheidungen, Welle 1, Sitzung 8, Welle 2“, gemergt) und sein Review #339 fehlen.
Keine falsche Aussage zum Ergebnis, nur Vollständigkeit. Fix: #336 ergänzen, #343 zu den Reviews.

**P3-4 – Ausblick in `arbeitspakete.md` seit #387/#388 überholt.** [`docs/arbeitspakete.md` Z. 12–13](https://github.com/kaaasi/bomb-redone/blob/c4de70cd4064d252538929017a1e15dc8d8cacd8/docs/arbeitspakete.md#L12-L13)
sagt, die nächste Runde lege die Leitstelle „dem Nutzer zur Entscheidung vor“. Auf `main` stehen aber schon R7-D1 bis R7-D4
(`git diff 84ad1dc origin/main -- docs/entscheidungen.md`: 4 neue Zeilen, u. a. „R7-D1 … C: Veröffentlichung als v0.9“). Der PR
ist trotzdem `mergeable: clean` (`gh api repos/kaaasi/bomb-redone/pulls/386`). Fix: Satz auf R7-D1 verweisen lassen.

## 3. Geprüft (Besonders prüfen)

1. **Ergebnis-Tabelle gegen PRs und Reviews:** alle genannten Nummern per `gh api repos/kaaasi/bomb-redone/pulls?state=all` geprüft
   (#340, #341, #350, #351, #356, #361, #362, #369, #371, #373, #375–#378, #380, #381, #383, #385 gemergt; #363 geschlossen,
   nicht gemergt, passt zu „entfallen“). Review-Nummern zu den Spuren stimmen (#344→#340, #345→#341, #354→#350, #358→#356,
   #359→#351, #367→#361, #370→#369, #382→#381). Ergebnisangaben gegen die Review-Dateien: ChatGPT #373 **nein**, Claude #376
   **nein**, Nachprüfung #380 **ja** (`docs/reviews/2026-12-16-abschlusspruefung-*.md`); Abdeckung „rot 0“ im Titel von #383.
   Issues #357, #368, #379 (Aufnahme-Ablagen) und #384 (zu Fix #385) existieren und sind geschlossen;
   `bomb-referenz#25/#26/#27` sind PRs, geschlossen. Die Tabelle nennt bei den Reviews kein „ja/nein“ außer bei der
   Abschlussprüfung; die Einzelergebnisse liegen in den Review-Dateien (z. B. #345 und #359 waren Erstreviews mit „nein“, die
   Spur wurde danach gefixt) und sind keine Fehlaussage.
2. **Entscheidungen** in `docs/entscheidungen.md`: R6-D1..D3 und R6-B1 (14.12.), R6-D4/D5 (15.12.), R6-D6 und E7 „geändert“
   (16.12.) – Kopfzeile des Archivs zitiert die Daten richtig; „bekannte Grenzen“ (R6-B1 `DEBUG`, R6-D6 Befehlszeile) stimmen mit
   den Zeilen 76 und 79 überein. `analyse/restliste-v1-klassen.csv` und `analyse/bildvergleich-s9.md` §8 („Nicht aufgenommen,
   nicht verglichen“) existieren.
3. **„Offene Issues: keine“:** `gh api "repos/kaaasi/bomb-redone/issues?state=open&per_page=100"` → nur #386 (dieser PR, `pull_request`
   gesetzt), kein Issue.
4. **Vollständigkeit des Archivs:** `diff <(sed -n '11,$p' <Base:docs/arbeitspakete.md>) <(sed -n '23,$p' docs/archiv/runde-6.md)`
   → einziger Unterschied Zeile 1: „## Aktuelle Runde: Runde 6 …“ wurde zu „## Runde 6 …“. 240 von 240 Zeilen Abschnitt
   übernommen, nichts verloren. Der Kopf von `arbeitspakete.md` (Z. 1–9) blieb erhalten.
5. **Verweise auf „Runde 6“ außerhalb von `archiv/` und `reviews/`:** `docs/vorlagen/dosbox-aufnahme.md` (Z. 279, 326) und
   `docs/analyse/*`, `tools/reverse-engineering/*`, `docs/entscheidungen.md` nennen „Runde 6“ bzw. R6-IDs nur als Namen, keiner
   verweist auf einen Abschnitt oder Anker in `arbeitspakete.md` (`grep -rn 'arbeitspakete\.md#'` leer). `AGENTS.md` und
   `docs/vorlagen/leitstelle-start.md` verweisen auf „aktuelle Runde“ – passt zu „Aktuelle Runde: keine“. `docs/archiv/README.md`
   beschreibt `runde-<n>.md` allgemein. Einziger echter Treffer: P3-2.

## 4. Ausgeführte Prüfungen und `[APPROX]`

Befehle: `git rev-parse HEAD`, `git status --porcelain`, `git diff --stat 84ad1dc c4de70c` (2 Dateien, nur `docs/`),
`diff` Base-Abschnitt gegen Archiv, `gh api` für Pulls, Issues und Entscheidungen, Python-Linkprobe, `grep -rn`.
`tools/pruefen.sh` nicht ausgeführt (nur Dokumente). Neue `[APPROX]`/`[ORIGINAL]`-Marker: keine, nichts zu akzeptieren.
Annahme: die Aussagen der Archiv-Kopfzeile zu Reviews (z. B. dass #345/#359 Erstreviews waren) habe ich aus den Titeln der
Review-PRs und den Review-Dateien abgeleitet, nicht aus den Merge-Kommentaren.
