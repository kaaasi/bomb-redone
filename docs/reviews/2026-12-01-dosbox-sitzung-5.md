# Review PR #246 – Vorlage DOSBox-Aufnahme: Sitzung 5 (Erstreview, reiner Doku-PR)

- **Reviewer:** Claude Sonnet 5.5 (geplanter Lauf, frische Sitzung, keine Mitarbeit am PR)
- **PR:** #246 · **Base:** `775a900eeca08740d0a6294a1720eccaad09272e` · **Head:** `17e1888013ca06fe89bcb18f7ff6f6d797c79fde`
  (`git rev-parse HEAD` = Head, `git status --porcelain` leer; kein SDK nötig, kein Code geändert)
- **Umfang:** `git diff --stat origin/main...HEAD`: 3 Dateien (`AGENTS.md`, `docs/analyse/runde.md`, `docs/vorlagen/dosbox-aufnahme.md`), +49/−6, nur Markdown.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Sitzung 5 deckt Nr. 1–8 und Punkte 6–12 samt Nachträgen ab, #242 und #245 sind erledigt, kein
Widerspruch zu `zusammenarbeit.md`/`anhang.md`. Zwei Unklarheiten in der Ausführbarkeit (P2-1, P2-2) blockieren nicht, sollten aber
vor dem Start der Sitzung per Folge-Commit bzw. durch die Leitstelle im Startaufruf geklärt werden.

## 2. Befunde

**P2-1: Speichername unklar.** [`dosbox-aufnahme.md` Sitzung 5, Nr. 1–7](https://github.com/kaaasi/bomb-redone/blob/17e1888013ca06fe89bcb18f7ff6f6d797c79fde/docs/vorlagen/dosbox-aufnahme.md#L130-L141):
„sichern (`s5-1-grundfall`)“ liest sich als Name im Speichern-Dialog. Das Spiel nimmt Namen bis 10 Zeichen
(`docs/formate/spielstand.md` „Laden“, `…Verhalten`), schlägt `GAMEn` vor; `s5-1-grundfall` hat 14 Zeichen. Unter DOS nicht eingebbar bzw.
würde gekürzt. Beleg: `printf s5-1-grundfall | wc -c` → 14; `s5-2-autosave` 13, `s5-3-computer` 13, `s5-5-einkauf` 12. Vorschlag: im Spiel
`GAMEn` (Name notieren), `s5-<nr>-<zweck>` nur als Name der Ablage im Referenz-Repo; das ist nur in der Einleitung („Speichern … Name je Stand
notieren; `*.TWS` aus dem Spielordner hochladen“) angedeutet, nicht je Stand.

**P2-2: Autosave-Datei unbestimmt.** Nr. 2 verlangt „Autosave-Datei … hochladen“, nennt aber weder Dateinamen (Name steht in `DS:4822`,
Vorschlag unbelegt) noch, dass sie nach jedem Spiel überschrieben wird (`spielstand.md` „Wann gesichert wird“). Der Nutzer muss die Datei
**vor** dem Wertungsdialog bzw. vor Spiel 2 sichern. Ergänzen: „nach Spiel 1, vor dem Weiterspielen, Datei kopieren/hochladen; Name notieren“.

**P3-1: Nr. 8 und Blockauswahl.** Nr. 8 (Laden aller Stände 1–7) liegt in Block B, die Stände 1, 2, 5, 6, 7 in Block A. Wählt der Nutzer B
vor A, fehlen die Stände; Hinweis „B nach A“ oder Nr. 8 je Stand im Block der Aufnahme fehlt. Verdacht ohne Beleg, nur Lesefund.

**P3-2: Zeitschätzung A.** „ca. 45 min“ für fünf Stände, je mit einem vollständigen Spiel 1 (Nr. 2 wiederholt Nr. 1), Fotos, Upload und Prüfung wirkt
knapp. Reine Schätzung, kein Beleg; nur Hinweis.

**P3-3: `spielstand.md` veraltet.** [`docs/formate/spielstand.md` Z. 198](https://github.com/kaaasi/bomb-redone/blob/17e1888013ca06fe89bcb18f7ff6f6d797c79fde/docs/formate/spielstand.md#L198) sagt
„Abgleich mit Sitzung 4 (Runde 3)“; die Aufnahme ist jetzt Sitzung 5 (Runde 4, R4-D2). Nicht Teil des Diffs; beim nächsten Anfassen.

**P3-4 (#242, Wortlaut):** neuer `AGENTS.md` §2.8 nennt „Fortsetzungen“ ohne „freigegebener Spuren“; `zusammenarbeit.md` §1 sagt „einer freigegebenen
Spur“. Der Klammerzusatz „(Spuren: nur nach Go …)“ deckt das; kein Widerspruch, nur eine Lesart mehr.

## 3. Geprüft

- **CI entfällt:** `git diff --stat` = 3 `.md`-Dateien; `.github/workflows/build.yml` hat `paths-ignore: ['docs/**', '**/*.md']` für `push` und
  `pull_request`; `gh api …/commits/<head>/check-runs` → `total_count` 0. `python3 -I .github/scripts/originalschutz_pruefen.py` → „Keine
  Originaldateien eingecheckt.“ `tools/pruefen.sh` nicht ausgeführt (kein Code, kein SDK).
- **Abdeckung `spielstand.md` „Benötigte Originalstände“ Nr. 1–8** (Z. 201–212) gegen PR-Nr. 1–8: 1 Grundfall ✓; 2 Autosave ✓ (Dialog + Autosave);
  3 zehn Spieler = 7 Arten (Tabelle `computer.md` §3, k 0–6) + Random + 2 Menschen ✓; 4 drei Teams ✓; 5 Einkauf mit Waffen, Lenkung, Abwehr ✓;
  6 alle sechs Optionen (Wind Random, Wände Random, Hintergrund Auswahl, Crumble ≠ 10, Inviso, Trail aus) ✓; 7 Boss-Taste F10/ESC/Leertaste, Lage von
  `BOSS.TWS` ✓; 8 Laden je Stand mit erstem Bild ✓.
- **Sitzung 4, offene Punkte 6–12 und Nachträge** (Stand 29.11.2026): 6 Krater, 7 Erdrutsch + Hügel, 8 übrige Waffen, 9 Laser, 10 MIRV → Block C; 11 Lenkung, 12 Tod/Blitz/Wertung → Block D;
  Hintergrund None und Wand NO → Block E; Schummeltaste/NumLock/Ersatz Einkauf, „Winkel/Kraft = nächster Schuss“, Waffe notieren → Einleitung; Punkt 13 = Nr. 2–8 ✓.
  Pflichtteil „Wertung nach Runde mit Toten und Einkauf danach“ steht nur im Block-Titel D als „Tod, Blitz“; Inhalt über Verweis auf Punkte 11–12 ✓.
- **Schritt 3/3a:** `gh api repos/kaaasi/bomb-referenz/contents/bilder/runde-1/dosbox-0.74-3.conf` → vorhanden (251 Zeilen); `[autoexec]` enthält genau
  `MOUNT C C:\DosGames` und `C:` – „unverändert bis auf die Zeile MOUNT“ ist eindeutig, Platzhalter-Pfad `C:\DosGames`. Konfiguration nur gelesen. Auswahl 3a mit Zeitschätzung je Block,
  Empfehlung zuerst: eindeutig. `BOMB PT` belegt (`re-grundlagen.md` Z. 128/161; `PV` steht still).
- **#245:** `runde.md` §6.5 „je Versuch einen plus die Zielwahl“ gegen `computer.md` §9.3 (`Random(90)` je Versuch, Zielwahl `Random(N)`) und §9.7 (Zielwahl plus ein `Random(180)` je Versuch) ✓; `grep "einen bzw. zwei" -r docs` → keine Treffer.
- **#242:** `AGENTS.md` §2.8 ↔ `zusammenarbeit.md` §1 („Fortsetzungen, Fixläufe und Nachprüfungen einer freigegebenen Spur brauchen kein neues Go“) ↔ `anhang.md` F (Reviews, Nachprüfungen, Fortsetzungen, Fixläufe; Spuren nach Go) ohne Widerspruch;
  `leitstelle-start.md` Z. 29/33 passt. Kurzaufruf-Form `Aufnahme: runde-1, Sitzung 5` passt zum Muster der Vorlage (Z. 5).

**Akzeptierte `[APPROX]`:** keine (kein Code). **Annahmen:** Zeitschätzungen (P3-2) und Namenslänge 10 Zeichen aus `spielstand.md` nicht im Original nachgespielt.
