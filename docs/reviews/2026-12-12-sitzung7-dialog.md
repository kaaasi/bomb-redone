# Review PR #315 – Sitzung 7, Dialog „SAVE GAME“ (N-1)

Reviewer: Claude Code (geplanter Lauf „Bomb R5 Sitzung 7 Dialog – Review“, Claude Sonnet 5.5), frische Sitzung ohne Implementierungskontext.
Geprüft: PR #315 (`prozess/sitzung7-dialog`), Base `eccea8ecdf0ab9e7d584c28416eb7423cb70d0b2`, Head `6e35772968d64415634095b16bbc50dcbea2629a`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer; Merge-Base = Base). Diff: 1 Datei (`docs/vorlagen/dosbox-aufnahme.md`), 5 Zeilen, nur Doku.

## 1. Merge-Empfehlung

**Nein** für Head `6e35772` (Label `review-nein`). N-1 ist inhaltlich behoben (Dialog nur nach S, nach dem Laden kein S). Die neu
eingefügte Tastenfolge liefert aber nicht den Namen, den die Vorlage verspricht (P2-1): Nach **N** steht der Vorschlag `GAME1` im Feld und
Tippen hängt an. Ein Zeilenfix genügt; danach Nachprüfung nur des Deltas.

## 2. Befunde

**N-1 aus `2026-12-11-r5-d4-sitzung7.md` – behoben.**
- Vorlage Z. 222–223: „Dialog ‚SAVE GAME‘ nur, wenn in der Wertung S gedrückt wird“ ↔ `runde.md` §1 Nr. 2 (Dialog bei `DS:4816`) und `speichern.md` SP7
  (S in der Wertung setzt `DS:4816`, `O3:624A`) ✓. Nach dem Laden kein Dialog: `DS:4816` steht nicht im Feldverzeichnis (`spielstand.md`), Laden setzt es nicht ✓.
- Schritt 2 (Z. 233–234): „Wertung und Einkauf nach dem Laden je als Bild; in der Wertung **kein** S“ ✓ (SP4, SP9: S würde unter dem geladenen Namen neu sichern).
- Weitere Stellen mit „Dialog“ in der Vorlage (Z. 134, 165, 168, 177) betreffen andere Abläufe und bleiben richtig. Team Play: S in der Einzelwertung genügt, ein zweiter Dialog nach der Teamwertung braucht erneutes S (SP7) – hier unkritisch.
- Tastenfolge **S → N → … → Enter → S** (Z. 229) stimmt in der Reihenfolge mit SP6 überein (S der Wertung öffnet den Dialog, **N** öffnet die Namenseingabe `O3:37FF` und bleibt im Dialog, Enter übernimmt, **S** sichert und schließt) – **bis auf P2-1**.

**P2-1 – „Namen eingeben“ ergibt nicht `VORB`, sondern `GAME1VOR`.**
Datei [`docs/vorlagen/dosbox-aufnahme.md` Z. 229](https://github.com/kaaasi/bomb-redone/blob/6e35772968d64415634095b16bbc50dcbea2629a/docs/vorlagen/dosbox-aufnahme.md?plain=1#L229):
„im Dialog ‚SAVE GAME‘ **N** (neuer Name), Namen eingeben, Enter, dann **S** … kurzer Name (… höchstens 8 Zeichen, z. B. `VORB`)“.
Beleg (Original): `speichern.md` SP5: Steht `DS:4822` auf `QWERTYUI` (Programmstart), setzt der Dialog beim Öffnen den ersten freien `GAMEn` ein – ein neuer Spielstart hat im Dialog also immer `GAME1` (o. ä.).
Teil 5 „Namenseingabe“ und Bild `s3_14_save-dateiname-game1.png`: **N öffnet das Feld mit dem Vorschlag und dem Cursor dahinter**; Tippen hängt an, höchstens 8 Zeichen.
Beleg (Probe, Quelltext/Test): `SaveDialog.OpenName()` (`src/BombRedone.UI/Screens/SaveDialog.cs` Z. 305–328) kopiert den Namen ins Feld, `_cursor = _length + 1`; Test
`SaveDialogPictureTests.Name_editor_is_pixel_equal_to_the_pictures_of_session_3` (Z. 77–94, Bilder `s3_14`–`s3_16`) und `SaveDialogTests.Del_and_Home_leave_blanks_and_Esc_finishes_like_Enter`
(Z. 142–150: `N`, Pos1 (`0x4700`), `B`, Enter → Name `"B"`). Rechnung: `GAME1` (5) + `V`,`O`,`R` = 8 Zeichen, `B` entfällt → Datei `GAME1VOR.TWS`.
Folge: Ein unbeaufsichtigter Agent befolgt die Anleitung wörtlich, die Datei heißt nicht `VORB.TWS`; beim Laden wählt er in der alphabetisch sortierten Ladeauswahl (SP8) einen anderen Eintrag als erwartet; die Ablage-Namen (`s7-<nr>-<zweck>-vorlauf.TWS`) stimmen nicht mit dem Spielordner überein.
(Daten bleiben unberührt, daher kein P1.) Fix: nach **N** zuerst **Pos1** (löscht das Feld, `O3:3A04`–`3A48`; Test s. o.) oder Rücktaste je Zeichen, dann Namen tippen; alternativ ganz ohne N den Vorschlag `GAMEn` behalten und den
tatsächlichen Namen aus dem Dialogbild notieren. Ich habe die Probe nicht im Original (DOSBox) ausgeführt; Beleg sind Bild `s3_14` laut Testkommentar, Quelltext und Test (kein `dotnet` in dieser Sitzung, Tests nicht ausgeführt).

**P3-1 – Zeilenlänge/Lesbarkeit (Hinweis).** Z. 222–223, 229, 233–234 sind sehr lange Zeilen; die Vorlage bricht sonst bei ≈ 150 Zeichen um. Nur Form.

**Offen aus früheren Reviews (nur bestätigt, nicht erneut geprüft):** P3-3 (Go-Uhrzeit „11.12.2026 22:28“, Quelle durch die Leitstelle zu bestätigen); N-2 (90 min knapp für Block B, Verdacht).

## 3. Ausgeführte Prüfungen

- `git rev-parse HEAD`, `git status --porcelain` (leer), `git diff origin/main...origin/prozess/sitzung7-dialog` (+ `--stat`).
- Lesen gegen `docs/analyse/speichern.md` SP4–SP9, Teil 5, `docs/analyse/runde.md` §1, `docs/formate/spielstand.md`, `SaveDialog.cs`, `SaveDialogTests.cs`, `SaveDialogPictureTests.cs`.
- `python3 -I .github/scripts/originalschutz_pruefen.py`: „Keine Originaldateien eingecheckt“.
- `tools/pruefen.sh`: **nicht ausgeführt** – kein `dotnet`, Netz gesperrt (`docs/prozess/umgebung.md`); für reine Doku nicht nötig, kein Testnachweis nach `zusammenarbeit.md` §6 Nr. 4 (nur Codelesen).
- Keine `[APPROX]` betroffen. Annahme: Bild `s3_14` zeigt `GAME1` mit Cursor dahinter (laut Testkommentar; Bild selbst nicht geöffnet).

---

## Nachprüfung (Delta `6e35772..8349c09`)

Reviewer: Claude Code (geplanter Lauf „Bomb R5 Sitzung 7 Dialog – Nachprüfung“, Claude Sonnet 5.5), frische Sitzung ohne Implementierungskontext.
Geprüft: PR #315, bisher geprüfter Head `6e35772`, neuer Head `8349c099bacc9bf639da6daf8b7de6edf79a0666` (`git rev-parse origin/prozess/sitzung7-dialog` = Head).
Delta: 1 Datei, `docs/vorlagen/dosbox-aufnahme.md`, +3/−2 Zeilen, nur Doku.

### Merge-Empfehlung

**Ja** für Head `8349c09` (Label `review-ja`). P2-1 ist behoben; es bleiben nur P3-Hinweise ohne Einfluss auf die Aufnahme.

### Befund P2-1 – behoben

Neuer Text (Z. 229–231): in der Wertung **S**; im Dialog „SAVE GAME“ den vorgeschlagenen Namen (`GAMEn`, SP5) **nicht** ändern, aus dem
Dialogbild notieren, mit **S** sichern (SP6). Das „N, Namen eingeben“ und das Beispiel `VORB` sind weg (`grep VORB` im neuen Stand: kein Treffer).
- **SP5:** Der Vorschlag `GAMEn` erscheint nur bei Name `QWERTYUI`. Der Vorlauf beginnt mit einem neuen Spielstart (`standard.CFG`), der Name steht also
  auf `QWERTYUI`; der Dialog setzt den ersten freien `GAMEn`. Liegt `GAME1.TWS` schon im Spielordner (Block A vor Block B, Abbruch ohne reguläres Ende, SP11),
  kommt `GAME2` o. ä. – „aus dem Dialogbild notieren“ fängt das richtig ab, die Vorlage unterstellt kein festes `GAME1`.
- **SP6:** **S** sichert unter dem Namen und schließt; ohne **N** bleibt die Namenseingabe (und damit das Anhängen an den Vorschlag) aus. Die Tastenfolge ist nur
  noch **S** (Wertung) → **S** (Dialog) und stimmt mit SP6/SP7 überein (Dialog folgt nach der Einzelwertung; Team Play: zweiter Dialog nur bei erneutem S, SP7 – unkritisch).
- **SP11:** „sofort kopieren, das Spiel löscht sie am regulären Ende“ bleibt richtig, auch für `GAMEn` (Name ≠ `QWERTYUI`).
- **SP8 (Ladeauswahl):** alphabetisch sortiert, ohne Endung. Mit `GAMEn` statt `VORB` ändert sich die Position im Verzeichnis, nicht die Auswahlregel; wer den notierten
  Namen kennt, findet den Eintrag. Die Vorlage (Schritt 2, Z. 234) sagt nur „den Stand laden“ → P3-2.
- Schreibweise der Ablage (`s7-<nr>-<zweck>-vorlauf.TWS`) unverändert, der Spielordnername ist nur noch der notierte `GAMEn`. Der Umbenennungshinweis steht bereits in Z. 160–161.

Die Probe im Original (DOSBox) habe ich nicht ausgeführt; Beleg ist `docs/analyse/speichern.md` SP5/SP6/SP8 (Disassembly `O3:46DE`/`O3:4AAB`/`O3:4D97`) auf dem PR-Head.

### Neue Hinweise (alle P3, nicht blockierend)

- **P3-2 – Ladeschritt nennt den Namen nicht.** Z. 234: „den Stand laden“. Besser: „den notierten Namen in der Ladeauswahl wählen (alphabetisch sortiert, SP8; liegen weitere `*.TWS` im Ordner, steht er nicht zwingend am Anfang)“. Sonst lädt ein unbeaufsichtigter Agent womöglich den ersten Eintrag.
- **P3-3 – Gleiche Fehlerklasse an Stellen außerhalb des Deltas (Verdacht, nicht in dieser Nachprüfung geändert).** Z. 160 „bzw. einen kurzen Namen (höchstens 8 Zeichen) verwenden“ und Z. 197/200 „sichern als `GAME5`/`GAME6`“ setzen eine Namenseingabe voraus; nach SP5/Teil 5 hängt Tippen nach **N** an den Vorschlag an (Pos1 oder Rücktaste zuerst nötig). Bei Z. 197/200 ist es der alte Block der Runde 4 (`s6-`), vermutlich erledigt; für künftige Blöcke einen Satz „nach **N** zuerst Pos1“ in Z. 160 ergänzen oder bei `GAMEn` bleiben.
- Offen aus früheren Reviews, nur bestätigt: P3-3 alt (Go-Uhrzeit, Leitstelle), N-2 (90 min knapp, Verdacht). Zur Unterscheidung: die neue P3-3 oben ist die Namenseingabe.

### Ausgeführte Prüfungen

- `git fetch`, `git rev-parse origin/prozess/sitzung7-dialog` = `8349c09`; `git diff --stat 6e35772 8349c09` und voller Diff (3 Zeilen); Gegenlesen gegen `docs/analyse/speichern.md` SP5–SP8, SP11 und `dosbox-aufnahme.md` Z. 157–240 im neuen Stand.
- `tools/pruefen.sh --schnell`: **nicht ausgeführt** – reine Doku, Delta berührt keinen Code; in dieser Sitzung kein Testnachweis nach `zusammenarbeit.md` §6 Nr. 4 (nur Codelesen).
- Keine `[APPROX]` betroffen.
