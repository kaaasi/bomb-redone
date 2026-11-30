# Nachprüfung PR #227 – R4-D7 = A eintragen (Twanger/Wind Master tauschen)

- **Reviewer:** Claude Sonnet 5.5 (geplanter Lauf, frische Sitzung, keine Mitarbeit am PR)
- **Nachprüfung von:** `docs/reviews/2026-11-30-r4-d7.md` (Branch `review/r4-d7`), bisher geprüfter Head `3583b2f894ac50dacf939885c537a6db87df12f8`
- **PR:** #227 · **Base:** `63b059901e40aa5cce79f679237f9b9004ec9077` · **Head:** `d56af1078984e395427fa537504a49fe1f1da18a`
  (per API bestätigt; `git checkout d56af10`, `git rev-parse HEAD` = Head-SHA, `git status --porcelain` leer)
- **Art:** reiner Doku-PR. `git diff --stat 63b0599 d56af10`: `docs/arbeitspakete.md` (+19/−13), `docs/entscheidungen.md` (+1);
  Delta `3583b2f..d56af10`: nur `docs/arbeitspakete.md` (+13/−14). CI entfällt: `build.yml` hat `paths-ignore: ['docs/**', '**/*.md']`,
  `check-runs` am Head: 0.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. P2-1 und P3-1 sind behoben, das Delta führt keinen neuen Befund ein. Die Empfehlung beruht auf Lesen von
Diff und Gegenstellen (reiner Doku-PR, `tools/pruefen.sh` nicht ausgeführt, kein Testnachweis nach `zusammenarbeit.md` §6 Nr. 4 nötig).

## 2. Befunde

**P2-1 – behoben.** Gegenbeispiel erneut ausgeführt: `git show d56af10:docs/arbeitspakete.md | sed -n 100,165p` – jede Art steht genau in einer Spur:

| Stelle (Zeile im Ausschnitt) | Inhalt am Head |
|---|---|
| 6 (Einleitung Welle 2) | „Twanger (`0129:2200`) ohne Wand 1–3 mit Hilfsobjekt Rifleman (nach R4-D7)“ |
| 25 Überschrift / 29 Inhalt `computer-wurf` | Wind Master `1B12`/`1B60`, Text C8 (Winkel `Random(180)`, halbe Schwerkraft und halber Wind, ±32767) |
| 36 Teile `computer-wurf` | „3. Windless Wit, Wind Master“ |
| 42 Überschrift / 45 Inhalt `computer-sicht` | Twanger `2192`/`2200`, Text C9 (Sichtlinien, Spiegelung `2300`–`2D00`, Hilfsobjekt Rifleman) |
| 48 Teile, 52 Abnahme `computer-sicht` | „3. Twanger“, Hilfsobjekt „für Lob & Shoot und Twanger“ |
| 57–58 Dateien | `computer-wurf`: `Lobber.cs`, `WindlessWit.cs`, `WindMaster.cs`; `computer-sicht`: `Rifleman.cs`, `Twanger.cs`, `LobAndShoot.cs` |

Der Sammelsatz „Inhalte gelten mit getauschter Art“ ist durch „in den Spurabschnitten unten eingearbeitet“ ersetzt (Z. 21–23).
Die Prüfung der Texte gegen `runde.md` §6.5 auf `main`: der Text der Wurfgleichung (dort noch unter „Twanger (C8)“) steht jetzt bei Wind Master,
der Sichtlinien-Text (dort unter „Wind Master (C9)“) bei Twanger; die Verweise „Text C8“/„Text C9“ stimmen mit den Textblöcken überein.
Die Adressen `2192/2200` und `1B12/1B60` stimmen mit `runde.md` Zeile 450 (Korrektur) überein. Die Nennung „Text von C8/C9 gegen die
Disassembly prüfen“ (Auftrag aus der alten Fassung) entfiel; die Fundstelle `computer.md` §9.4/§10.4/§10.5 ersetzt sie – vertretbar,
weil die Probe beider Spuren beide Routinen schon belegt.

Reste der alten Zuordnung stehen nur noch in Historie: Z. 60/61 (R4-D3/R4-D4) und die Optionstabelle von R4-D6 (Z. 112/114). Das sind
entschiedene Optionstexte mit dem damaligen Wortlaut; sie steuern keine Spur. Kein Befund.

**P3-1 – behoben.** Z. 121 verweist jetzt neutral „Optionen in `computer.md` §9.4/§10.5“ statt eigene Buchstaben B–D zu nennen;
der Eintrag in `docs/entscheidungen.md` (Z. 68, unverändert im Delta) nennt nur A.

**P3-2 – erwartet offen, bestätigt.** `runde.md` §6.5 auf `main` (Z. 488/491) trägt weiter „Twanger (C8)“ mit der Wurfgleichung und
„Wind Master (C9)“ mit den Sichtlinien; Z. 450 hat die Korrektur-Klammer. Nachziehen ist als #229 offen (`state: open`), nicht Teil dieses PR.

**Neue Befunde:** keine. Delta enthält nur Umbenennungen und Neuzuordnung in Doku; kein Code, keine Originaldaten, kein Bild.

## 3. Ausgeführte Prüfungen und Annahmen

- Ausgeführt: `git diff --stat` (Base..Head und Delta), `git show d56af10:docs/arbeitspakete.md | sed -n 100,165p` mit
  `grep -n -i "twanger\|wind master"`, API-Dateiliste und `check-runs` des Heads, Abgleich mit `runde.md` auf `main`, Stand von #229.
- Nicht ausgeführt: `tools/pruefen.sh` (nichts Ausführbares geändert; CI läuft für Doku-Pfade nicht).
- Akzeptierte `[APPROX]`: keine betroffen.
- Annahme: Die laufenden Spuren lesen `arbeitspakete.md` erst nach Merge dieses PR.
