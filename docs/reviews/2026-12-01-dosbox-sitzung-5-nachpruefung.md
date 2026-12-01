# Nachprüfung PR #246 – Vorlage DOSBox-Aufnahme: Sitzung 5 (reiner Doku-PR)

- **Reviewer:** Claude Sonnet 5.5 (geplanter Lauf, frische Sitzung, keine Mitarbeit am PR)
- **Prüfgegenstand:** Review `docs/reviews/2026-12-01-dosbox-sitzung-5.md`; bisher geprüfter Head `17e1888013ca06fe89bcb18f7ff6f6d797c79fde`
- **PR:** #246 · **Base:** `775a900eeca08740d0a6294a1720eccaad09272e` · **Head:** `bad7a6a392f670d04c3bbef850718005948cfa56`
  (`git rev-parse HEAD` = Head, `git status --porcelain` leer; kein SDK nötig, kein Code geändert)
- **Delta:** `git diff --stat 17e1888..bad7a6a`: 2 Dateien (`docs/formate/spielstand.md`, `docs/vorlagen/dosbox-aufnahme.md`), +14/−9, nur Markdown.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. P2-1, P2-2, P3-1, P3-2, P3-3 sind behoben, das Delta führt keinen Widerspruch ein. P3-4 bleibt wie erwartet
offen (Wortlaut, kein Widerspruch). Nur Codelesen/Doku-Prüfung, kein Testnachweis nötig (kein Code).

## 2. Befunde

**Behoben**

- **P2-1 (Speichername):** [`dosbox-aufnahme.md` Z. 127–131](https://github.com/kaaasi/bomb-redone/blob/bad7a6a392f670d04c3bbef850718005948cfa56/docs/vorlagen/dosbox-aufnahme.md#L127-L131)
  trennt jetzt: im Spiel `GAMEn` bzw. kurzer Name (höchstens 8 Zeichen, DOS-Dateiname), `s5-<nr>-<zweck>` nur als Ablagename im Referenz-Repo.
  Gegenprobe: `printf %s s5-1-grundfall | wc -c` → 14 (zu lang, aber nicht mehr Spielname); `GAMEn` = 5 Zeichen, vgl. `spielstand.md` Z. 146
  („Vorschlag `GAMEn` mit dem ersten n ohne Datei“) und Z. 149–150 („Namen bis 10 Zeichen“): 8 ist strenger als 10, kein Widerspruch.
- **P2-2 (Autosave):** Nr. 2 verlangt jetzt: Datei wird nach **jedem** Spiel überschrieben, nach Spiel 1 **vor** dem Weiterspielen die neue/geänderte `*.TWS`
  suchen, Name und Uhrzeit notieren, kopieren, hochladen; dann Dialog-Stand. Passt zu `spielstand.md` Z. 143–144 (Autosave nach jedem Spiel unter `DS:4822`, danach Wertung).
- **P3-1 (Block-Reihenfolge):** Nr. 8 steht je Stand in Block A (Nr. 1–2, 5–7) und B (Nr. 3–4); `grep -n "Nr\. 8" docs/vorlagen/dosbox-aufnahme.md` → Z. 104 (Sitzung 4, alt), 119/120 (Blöcke).
  Nr. 8 selbst lautet „im Block des jeweiligen Stands, direkt nach dem Hochladen“; B vor A ist damit unkritisch.
- **P3-2 (Zeit A):** 45 → 75 min (A), B bleibt 50 min. Reine Schätzung, plausibel.
- **P3-3 (`spielstand.md`):** Z. 198 lautet jetzt „Aufnahme in Sitzung 5 (Runde 4, R4-D2; `vorlagen/dosbox-aufnahme.md`)“; `grep -n "R4-D2" docs/entscheidungen.md` → Z. 63 vorhanden.

**Offen (nur bestätigt)**

- **P3-4 (#242, Wortlaut):** `AGENTS.md` §2.8 unverändert im Delta (Z. 38–41: „Reviews, Nachprüfungen, Fortsetzungen und Fixläufe … (Spuren: nur nach Go …)“);
  `zusammenarbeit.md` Z. 21 sagt „einer freigegebenen Spur“. Kein Widerspruch, eine Lesart mehr.

**Neu (P3, Hinweis, nicht blockierend)**

- **P3-5: Nr. 2 und Nr. 8.** Nr. 2 erzeugt zwei Stände (`s5-2-autosave`, `s5-2-dialog`); „je Stand gleich Nr. 8“ und der Bildname `s5_<nn>_laden-<nr>` sagen nicht,
  ob beide geladen werden und wie sie unterschieden werden. Lesefund, kein Beleg. Vorschlag: beide laden, `laden-2a`/`laden-2d`.
- **P3-6: Nr. 7 und Neustart.** Die Boss-Taste beendet das Spiel (`Halt(0)`, `spielstand.md` Z. 146); „Spiel neu starten“ in Nr. 8 trifft dort zu, bei den übrigen
  Ständen ist der Neustart ebenfalls nötig (Laden nur über Hauptmenü, Z. 149) – der Text deckt beides. Kein Befund, nur bestätigt.

## 3. Geprüft

- **Reiner Doku-PR / CI entfällt:** `git diff --stat 775a900...bad7a6a` → 4 `.md`-Dateien (`AGENTS.md`, `docs/analyse/runde.md`, `docs/formate/spielstand.md`,
  `docs/vorlagen/dosbox-aufnahme.md`), +56/−8, `gh api repos/kaaasi/bomb-redone/pulls/246 --jq .changed_files` → 4. `.github/workflows/build.yml` Z. 9/12:
  `paths-ignore: ['docs/**', '**/*.md']`; `gh api …/commits/bad7a6a…/check-runs --jq .total_count` → 0.
  `python3 -I .github/scripts/originalschutz_pruefen.py` → „Keine Originaldateien eingecheckt.“ `tools/pruefen.sh` nicht ausgeführt (kein Code, kein SDK).
- **Gegenbeispiele aus dem Erstreview** (je eine Zeile): P2-1 Namenslängen per `wc -c` neu gezählt (14/13/11/13/10/12/13/9) und gegen den Text Z. 127–131 gelesen ✓;
  P2-2 Nr. 2 gegen `spielstand.md` Z. 143–144 gelesen ✓; P3-1 `grep "Nr\. 8"` ✓; P3-2 Tabelle Z. 119–120 ✓; P3-3 `sed -n 196,200p docs/formate/spielstand.md` ✓.
- **Delta-Rest:** keine weiteren Änderungen außerhalb der genannten Stellen; Bildnamen `s5_<nn>_…` und Ablagenamen `s5-<nr>-…` bleiben wie im Erstreview.

**Akzeptierte `[APPROX]`:** keine (kein Code). **Annahmen:** Zeitschätzung (75/50 min) und 8-Zeichen-Grenze nicht im Original nachgespielt.
