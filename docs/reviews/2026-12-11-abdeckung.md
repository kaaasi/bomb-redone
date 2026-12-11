# Review: Spur `abdeckung` Teile 1–3 (PR #309) – Erstreview

- Prüfer: Claude Opus 5.5, geplanter Lauf „Bomb R5 abdeckung – Erstreview“, frische Sitzung ohne Anteil an #309 oder #183.
- Geprüft: PR #309 Head `3379381eb3d73c56f167730c0cab81ee96c9b5bc` (= Head laut Auftrag), Base `main` `b8628b2`; Checkout
  `git rev-parse HEAD` = Head, `git status --porcelain` leer. Originaldaten aus `kaaasi/bomb-referenz` (Prüfsummen stimmen).
- Diff: 12 Dateien, +2458, kein C#-Code.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head (Label `review-ja`). Abnahme 1–5 laut Plan erfüllt und selbst nachgerechnet: Werkzeuge
deterministisch und byte-gleich mit den eingecheckten Ergebnissen, Summe der Farben = Summe der Funktionsgrößen, nicht erfasste
Bytes exakt benannt, keine Texte aus dem Original in Ergebnisdateien (eigene, strengere Suche bestätigt das), Originalschutz und
`tools/pruefen.sh` grün. Übernahme von #183 und Dateigrenzen planmäßig. Nur P3-Befunde, keiner blockiert.
**Erwartet offen (bestätigt):** Teil 4 (Schlusslauf, Branch `paket/abdeckung-schluss`) nach Merge von `abgleich-s7`; Status in
`docs/arbeitspakete.md` nennt das so.

## 2. Befunde

### P3 – Trennzeichen der Textprobe enger als eine strenge Auslegung von Abnahme 4

- [`abdeckung_grafik.py` Z. 217](https://github.com/kaaasi/bomb-redone/blob/3379381eb3d73c56f167730c0cab81ee96c9b5bc/tools/reverse-engineering/abdeckung_grafik.py#L217):
  `TEXT_SEP` trennt an Nicht-ASCII, `, \t ; | " ' \` < >`, nicht an Klammern, `[ ]`, `=`.
- Beleg: eigene Suche (Skript unten), zusätzlich an `( ) [ ] { } = \n` getrennt → weitere Läufe ≥ 8 Zeichen mit Treffer, die nicht in
  `TEXT_OK` stehen: `Interrupt`, `Rotation` (BOMB.OVR; `restliste-v1.md`, `restliste-v1-klassen.csv`), `hardware` (BOMB.EXE;
  `restliste-v1.md`), `continue` auch in `abdeckung.html` (TEXT_OK nennt nur die Restliste).
- Bewertung: alles gewöhnliche Einzelwörter aus eigenen Sätzen bzw. Quelltextkommentaren, kein Originaltext. Kein Verstoß gegen
  §2.1. Vorschlag (Schlusslauf): Klammern/Klammern-eckig in `TEXT_SEP` aufnehmen und die Wörter mit Begründung in `TEXT_OK`.

### P3 – Stichprobe je Farbe im Bericht nur zusammengefasst

- [`abdeckung-grafik/README.md` Z. 71](https://github.com/kaaasi/bomb-redone/blob/3379381eb3d73c56f167730c0cab81ee96c9b5bc/docs/analyse/abdeckung-grafik/README.md?plain=1#L71):
  „je 10 grün, blau, grau, rot und alle 3 gelb“ geprüft, die Funktionen selbst stehen nicht im Bericht. Plan Abnahme 3 verlangt die
  Stichprobe „im Bericht“. Sie ist reproduzierbar (fester Zufall, Ausgabe von `abdeckung_grafik.py`); eigene Nachprüfung unten.
  Vorschlag (Schlusslauf): Adressen der Stichprobe je Farbe in einer Zeile nennen.

## 3. Ausgeführte Prüfungen

**Gegenbeispiele / Abnahme 1 (deterministisch):**
`abdeckung_grafik.py gamedata --out <tmp>/runN --stand origin/main` zweimal → `diff -r run1 run2` leer, stdout gleich;
`cmp` mit `docs/analyse/abdeckung-grafik/{abdeckung.html,farben.csv}` gleich. `markerliste.py --write` zweimal in einem
Worktree des Heads → `restliste-v1.md` beide Male gleich, `git status --porcelain` leer (= eingecheckter Stand);
`markerliste.py` Rückgabe 0. Kopf der Seite: `b8628b2 vom 2026-12-11` (aus `--stand`).

**Abnahme 2 (Summen):** Ausgabe „Probe: Bytes True Anzahl True“. Unabhängig aus `farben.csv`: 514 Zeilen; grün 138.309 (196),
gelb 973 (3), blau 29.520 (15), grau 25.539 (256), rot 10.314 (44), Summe 204.655 = Summe `groesse` – wie im README.
Intervalle je Datei aus `farben.csv`: keine Überlappung; `BOMB.EXE` 425 Einträge, 84.688 Byte, Lücken 0x00000 (5.792),
0x01BE0 (80), 0x0C6C0 (560), Ende 0x163F0 + Rest 15.072 = 106.192; `BOMB.OVR` 89 Einträge, 119.967 Byte, Lücken 8 + 9 × Fixups
(7.968), Ende 0x1F3C7 + 8 = 127.951. Deckt sich mit „Nicht erfasste Bytes“ im README.

**Abnahme 3 (Stichprobe, eigene):** je Farbe Ausgabe des Skripts gelesen; Prolog an Dateioffset geprüft (`55 89 E5` bzw. RTL
`55 8B EC`) für `BOMB.EXE` 0x07413, 0x05BF1, 0x0383A, 0x15F5E, 0x0F878 und `BOMB.OVR` 0x0AF94, 0x00AB8, 0x098AB, 0x0D823.
Gelb `12CE:1BDE` ↔ `ScoreTeamScreen.cs:237` ([APPROX] A068, K), `O2:04D0` ↔ `PlayerSelectScreen.cs:621` (A054, K),
`0E26:217D` ↔ `GraphText.cs:171` (A081, K) – Farbregel stimmt. Rot ohne Fundstelle bestätigt: `grep` nach `0431:1A63`,
`0x07413`, `0431:0241`, `0431:0C38`, `0CC8:0C6E`, `O2:05D8` in `src/`, `docs/analyse`, `docs/formate`, `docs/anforderungen`
(ohne Abdeckungsdateien) leer; `O3:2C8B` nur als „not part of this package“ (`ScoreTeamScreen.cs:52`, `ScoreBattleFlow.cs`).

**Abnahme 4 (Originaltexte):**
- Werkzeug: `abdeckung_grafik.py gamedata --textprobe docs/analyse/abdeckung-grafik docs/analyse/restliste-v1.md
  docs/analyse/restliste-v1-klassen.csv` → „5 Dateien, 7376 Läufe ab 8 Zeichen, 352 Pascal-Texte ab 8 Zeichen, 0 Treffer ohne
  Begründung“, Rückgabe 0; begründet: `BOMB.OVR`, `BOMB.CFG`, `Computer`, `Rifleman`, `Randomize`, `continue`, `Vertical`.
- Eigene Suche (Skript außerhalb des Repos): (a) Läufe ≥ 8 Zeichen, getrennt an `, \t \n < > | " \` ; = ( ) [ ] { }`, in
  `BOMB.EXE`/`BOMB.OVR` (cp437) – 14.085 Läufe, Treffer nur Einzelwörter (`BOMB.OVR`, `Computer`, `Interrupt`, `Randomize`,
  `Rotation`, `continue`, `hardware`; s. P3). (b) **jedes** 8-Gramm der fünf Dateien gegen alle 8-Gramme der Originale, zu maximalen
  Spannen verbunden: längste Spanne case-sensitiv 13 Zeichen (`onfiguration.` aus dem Pfad `docs/formate/konfiguration.md`),
  danach `er Interrupt` („Palettenrotation per Interrupt“), `t directory`, `there is no` (eigene englische Markerzeilen),
  ` Copyright` (`Copyright-Vermerk`), CSS `background:`; case-insensitiv längste 18 (` palette rotation ` aus Markerzeile).
  Keine zusammenhängende Wortfolge aus dem Original. Die im Plan-Review genannten Texte (`Critical Overlay`, `All Rights Reserved`,
  `TANK WARS Copyright`, `Memory Usage Summ…`) stehen nur noch in `docs/reviews/2026-12-11-plan-abdeckung.md` (vor diesem PR);
  `abdeckung.html` enthält „…“ nur in der Legende (Statusnamen). Gleiche 8-Gramm-Suche über die drei Skripte und
  `docs/vorlagen/abdeckung-grafik.md`: nur Einzelwörter, Leerraum, Spielname `Tank Wars`.

**Abnahme 5 / Originalschutz:** `python3 .github/scripts/originalschutz_pruefen.py` → „Keine Originaldateien eingecheckt.“;
CI am Head: `build` success.

**Übernahme #183 / Dateigrenzen:** #183 Head = `aa1341b06c01e605262d58ba5a62891d4058e83b`. Commit `f012d1d`: alle 10
übernommenen Dateien inhaltsgleich mit `aa1341b` (`git diff --quiet aa1341b f012d1d -- <datei>`), `docs/analyse/README.md` nur
eine neue Zeile, `tools/reverse-engineering/README.md` nur der angehängte Abschnitt; kein Rebase des alten Branches. Weitere
Commits ändern nur die Dateien der Spur und den Abschnitt „Status abdeckung“ in `docs/arbeitspakete.md`. Kein C#, keine
Vorlage außer `abdeckung-grafik.md`.

**`tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, Commit 3379381):**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3043 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2640 | 0 | 158 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2640 | 403 | 0 |

Ergebnis: bestanden. (Ein erster Lauf ohne Referenzbilder ergab 114 UI-Fehler; nach `fetch-reference.sh bilder` grün –
Umgebung, nicht der PR.)

**Akzeptierte `[APPROX]`:** keine neuen (kein Code). **Annahmen:** Abweichungen von der Vorlage (README Punkt 1–10) und die
Zuordnung der roten Bereiche (Entscheidungen Nutzer/Leitstelle, P3-Lauf) nur auf Plausibilität gelesen, nicht entschieden.
