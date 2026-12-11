# Review PR #296 – Schutz der Tonaufnahmen (`ton/`, `.wav`), Audio → Core

Reviewer: Claude Sonnet 5.5, frische Sitzung „Bomb R5 Schutz Ton – Review“, ohne Mitarbeit am PR. Base `main` 121f089, Head
`9900bbcd77fc0be370dda9e1dca9f95d974bbe2c` (`git rev-parse HEAD` = Head, `git status --porcelain` leer). Kein C#-Code im Diff.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Keine P0–P2-Befunde; zwei P3-Hinweise. Alle vier Prüfpunkte der Anfrage bestätigt.

## 2. Befunde

| ID | Stufe | Befund und Beleg |
|---|---|---|
| N-1 | **P3** | **Architekturskizze nicht nachgezogen.** `AGENTS.md` §4 Kopfzeile bleibt `Desktop (MonoGame) → UI → Core → Formats`; `Audio` steht nur im Aufzählungstext und in der Regel `Desktop → Audio → Core`. Aufbau und Regel widersprechen sich nicht, die Zeile zeigt Audio aber nicht. Beleg: `grep -n "Desktop (MonoGame)" AGENTS.md`. Vorschlag (nicht blockierend): Zeile um `, Desktop → Audio → Core` ergänzen oder Audio im Text als Seitenzweig nennen. |
| N-2 | **P3** | **Ist-Stand der Projektreferenzen weicht von der neuen Pfeilregel ab, bis Spur `ton` läuft.** `src/BombRedone.Audio/BombRedone.Audio.csproj` verweist heute nur auf `Formats` (Z. 6), nicht auf `Core`; `Desktop.csproj` Z. 13–14 verweist auf `UI` und `Audio`. `Core` hat keinen `Audio`-Bezug (`grep -rn Audio src/BombRedone.Core` leer). Die Regel beschreibt also den Plan (`arbeitspakete.md` Z. 81–84 erlaubt die neue Referenz ausdrücklich), nicht den Ist-Stand. Kein Fehler, nur Hinweis für den Spur-Review: `Audio → Formats` bleibt neben `Audio → Core` zulässig, steht aber nirgends in der Pfeilliste. |

Keine weiteren Funde: Kein Ordner `ton/` und keine `.wav` eingecheckt (`git ls-files | grep -E '^ton/|\.wav$'` leer); kein
zweiter Ort mit Liste der Schutzordner übersehen (`grep -rn` über Repo außer `docs/reviews`, `docs/archiv`: nur `AGENTS.md` und
Selbsttest). `.wav` blockiert künftige eigene Test-WAVs ohne Eintrag in `.github/originalschutz-erlaubt.txt`; das ist gewollte
Regel 2.1, die Spur `ton` soll ohnehin synthetisch (PCM im Speicher) prüfen.

## 3. Ausgeführte Prüfungen

**(1) Schutz.**
- `.gitignore` Z. 13 `/ton/`: `git check-ignore -v ton/x/a.wav ton/a.wav` → beide von `.gitignore:13:/ton/` erfasst; `docs/ton/…`
  bleibt frei (Selbsttest-Fälle „nein“ ok).
- `AGENTS.md` §2.1: `ton/` in der Schutzordnerliste, `.wav` bei den gesperrten Dateitypen. `GUARDED_SUFFIXES` enthält `.wav`
  (`originalschutz_pruefen.py` Z. 39); Vergleich mit `path.suffix.lower()` (Z. 69), also auch `.WAV`.
- `bash tools/originalschutz-selbsttest.sh` → Rückgabe 0, 39 Zeilen `ok`, 0 `FEHLER`; enthält `ton/runde-1/s7_01.wav ignoriert: ja`
  und `ok: Tonaufnahme außerhalb der Schutzordner → abgelehnt`.
- **Gegenprobe:** in temporärer Kopie des Heads `, ".wav"` aus `GUARDED_SUFFIXES` entfernt (1 Zeile Diff) → Selbsttest Rückgabe 1,
  Meldung `FEHLER: Tonaufnahme außerhalb der Schutzordner → bestanden, erwartet abgelehnt`. Der neue Fall prüft die Sperre also
  wirklich; die `ton/`-Gitignore-Zeile bleibt in der Mutation grün (getrennte Mechanismen, wie vorgesehen). Kopie entfernt.
- `python3 .github/scripts/originalschutz_pruefen.py .` → „Keine Originaldateien eingecheckt.“

**(2) `fetch-reference.sh ton`.** `REFERENZ=<neuer Ordner> tools/claude/fetch-reference.sh ton` → sparse-Clone, `sparse-checkout list` = `ton`,
Ausgabe `ton: fehlt im Referenz-Repo (Name prüfen, README dort)`, Rückgabe 1. Erwartetes Verhalten: `gh api repos/kaaasi/bomb-referenz/contents`
listet `analyse bilder original schriften videos`, kein `ton` (bis Sitzung 7). `bash -n` ok. Sonst nur Kommentar geändert.

**(3) Konsistenz.** `AGENTS.md` §4 „`Desktop → Audio → Core`; `Core` und `UI` kennen `Audio` nicht; R5-D2, 11.12.2026“ passt zu
`arbeitspakete.md` Spur `ton` Z. 81–84 (Core definiert Befehlstyp in `Core/Sound/*`, `Audio` → `Core` neu erlaubt, nur Desktop kennt
`Audio`, „Pfeilliste in `AGENTS.md` §4 ergänzt die Leitstelle mit dem Merge“) und zu `entscheidungen.md` Z. 70 (R5-D2 = B:
Probe bitgleich, Rechteckwelle `[APPROX]`, Aufnahme Sitzung 7). `dosbox-aufnahme.md` Sitzung 7 legt WAV nach `ton/runde-1/` und
nennt den Leitstellen-PR als Voraussetzung; passt zu `ton/` und `docs/originaldateien.md`. Zuständigkeit Leitstelle um
`docs/originaldateien.md` und `tools/claude/*` erweitert; beide Dateien liegen im Diff, Spur `ton` darf sie nicht anfassen (Z. 96 listet sie nicht).

**(4) CI.** Check-Run `build` = success, `publish` = skipped (Workflow „Build“, Event `pull_request`, Head 9900bbc). Kein offener Check.

`tools/pruefen.sh` nicht ausgeführt: kein C#-Code, `tests/**/Support/`, Testprojekte, `tools/pruefen.sh` unberührt; berührt sind nur
`.github/scripts/originalschutz_pruefen.py` und `tools/originalschutz-selbsttest.sh`, beide oben ausgeführt (SDK in dieser
Umgebung nicht eingerichtet, für den Diff nicht nötig). Originaldaten nicht geprüft. Akzeptierte `[APPROX]`: keine neuen im Diff.
