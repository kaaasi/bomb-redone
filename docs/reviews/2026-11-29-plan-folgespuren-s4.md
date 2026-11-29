# Review PR #185 – Plan Runde 3: Folgespuren Sitzung 4 (Punkte 1–5), R3-D3 = B, R3-D4 = A

Geprüft: Base `af4ad17`, Head `14302d643bcaed9214a642fb5c9aa7e4f81d6eff` (`git rev-parse HEAD` = Head, `git status --porcelain` leer).
Reviewer: Claude Sonnet 5.5, frische Sitzung ohne Beteiligung am PR (reine Doku-Prüfung).
Gegenbeispiele erneut ausgeführt: – (keine genannt). Erwartet offen: – (keine genannt).

## 1. Merge-Empfehlung

**Nein** für Head `14302d6`, solange P2-1 offen ist (`zusammenarbeit.md` §6 Nr. 5). Der Rest ist tragfähig: alle Verweise auf
`s4_*` und `bilder/runde-1/README.md` stimmen, R3-D3/R3-D4 sind in Plan und `entscheidungen.md` inhaltlich gleich, die Bereiche
`runde.md` §2/§7 Nr. 1–3 gegenüber §5.3/§5.4/§6/§7 Nr. 4–5 überschneiden sich nicht. P2-1 ist ein Textfix (eine Glob-Ausnahme);
ein Fix, der nur P2/P3 behebt, braucht nur die Delta-Prüfung der Leitstelle.
Kein Testnachweis nach §6 Nr. 4 möglich oder nötig: Diff nur Doku (siehe 3), Empfehlung gilt als „nur Codelesen“.

## 2. Befunde

**P2-1 – Dateigrenzen von `bilder-s4-feld` und `bilder-s4-zug` überschneiden sich bei `feld_schuss.py`.**
`bilder-s4-feld` nimmt `tools/reverse-engineering/{feld*,hintergrund*}` ([Z. 196](https://github.com/kaaasi/bomb-redone/blob/14302d643bcaed9214a642fb5c9aa7e4f81d6eff/docs/arbeitspakete.md#L196)),
`bilder-s4-zug` nimmt `{zug*,feld_schuss*}` ([Z. 211](https://github.com/kaaasi/bomb-redone/blob/14302d643bcaed9214a642fb5c9aa7e4f81d6eff/docs/arbeitspakete.md#L211)).
Die Zuständigkeitsliste ([Z. 256](https://github.com/kaaasi/bomb-redone/blob/14302d643bcaed9214a642fb5c9aa7e4f81d6eff/docs/arbeitspakete.md#L256))
schließt `feld_schuss*` bei `feld` aus – die Dateizeile der Spur selbst nicht.
Beleg: `cd tools/reverse-engineering && ls feld* hintergrund*` → `feld.py feld_cpu.py feld_machine.py feld_schuss.py`
(`hintergrund*` existiert noch nicht); `feld_schuss.py` fällt unter beide Globs. Zwei parallele Spuren dürfen dieselbe Datei nicht
ändern (`AGENTS.md` §2.5, Reviewfrage „überschneidungsfrei“). Vorschlag: in Z. 196 `feld*` → `feld*` (außer `feld_schuss*`) und
klarstellen, ob `feld_cpu.py`/`feld_machine.py` (Probe-Maschine, von beiden Spuren genutzt) nur `feld` ändert.

**P3-1 – Zuordnung ohne Eigner an drei Stellen (Aufrufer-Regel Z. 260 deckt nur Signaturen).**
Beleg per `grep`:
- `src/BombRedone.UI/Screens/PlayfieldScreen.cs` (`feld`, `Playfield*`) zeichnet Wandbeschriftung und `DrawHeader` (Z. 14, 69); die
  Wand-Bildvergleiche `s4_32`–`s4_48` von `zug` enthalten die Beschriftung, ein Fix läge in einer fremden Datei.
- `tests/BombRedone.UI.Tests/Screens/PlayfieldSession.cs` (Testhelfer) nutzen `PlayfieldRoundSessionTests`, `PlayfieldScreenSessionTests`
  (`feld`) und `PlayfieldShotSessionTests` (`zug`); beide Zeilen sagen nur „zugehörige Tests“.
- `Core/Playfield/PlayfieldTank.cs` (`feld`) hält `Stock` (Z. 90, `TakeStock` Z. 98), den die Panzerinfo von `zug` prüft (30 → 27).
Vorschlag: ein Satz in Z. 256: Fix in fremder Datei nur minimal und mit Begründung im PR (`AGENTS.md` §2.5), `PlayfieldSession.cs` einer
Spur zuordnen (z. B. `feld`, `zug` nur lesend).

**P3-2 – R3-D4 Option A verspricht `[ORIGINAL]` für den `PV`-Takt, den die Disassembly nicht enthält.**
Z. 179: „Takt und Schritt je Weg aus der Disassembly (`[ORIGINAL]`)“; Z. 181 räumt ein, bei `PV` sei der Takt „nur aus dem Code
belegt“. `re-grundlagen.md` Z. 103: `0C79` hängt den Handler an INT 0Ah (IRQ2, Rücklauf) oder INT 1Ch (18,2 Hz). Beleg:
`grep -c 'out 0x40\|out 0x43' analyse/re-runde/listings/seg_0C79.asm` (Referenz-Repo) → `0`; das Programm setzt keinen Takt, die
Aufruffrequenz bei `PV` ist die Rücklauffrequenz der Hardware (Modus 13h), im Repo nicht belegt. Belegt sind Handler, Schritt (eine
Farbe), Richtung. Nach `AGENTS.md` §2.7 muss die Frequenz bei `PV` `[APPROX]` (oder mit Quelle belegt) sein. Vorschlag: Plan und
Entscheidung so fassen: Schritt/Richtung `[ORIGINAL]`, Frequenz bei `PV` `[APPROX]` mit Begründung.

**P3-3 – R3-D4: Plan und `entscheidungen.md` weichen im Wortlaut ab, Bildbeleg zu weit gefasst.**
`entscheidungen.md` Z. 56 stellt als Tatsache fest, DOSBox 0.74-3 „löst IRQ2 beim Retrace nicht aus“; der Plan ([Z. 174–175](https://github.com/kaaasi/bomb-redone/blob/14302d643bcaed9214a642fb5c9aa7e4f81d6eff/docs/arbeitspakete.md#L175))
sagt „offenbar nicht“, und `re-grundlagen.md` §8 Nr. 2 bleibt offen. Der Plan zitiert für „`PV` steht still“ die Bilder `s4_05`–`s4_12`:
`s4_05` ist der Optionsdialog, `s4_06`/`s4_07` zeigen laut `bilder/runde-1/README.md` Z. 317–319 zwei verschiedene Hintergründe und
„sind kein Beleg für die Rotation“. Belegt ist nur die Beobachtung des Nutzers. Vorschlag: in beiden Texten „laut Beobachtung des
Nutzers (`s4_05`, `s4_08`–`s4_12` für `PT`)“, „offenbar“ beibehalten.

**P3-4 – PR-Text veraltet.** `gh api repos/kaaasi/bomb-redone/pulls/185` → `head.sha` `14302d6`, `draft:false`, Labels leer; Text nennt
Head `2ea527f`, „R3-D3, R3-D4 offen beim Nutzer“ (im Head entschieden: B/A, 29.11.2026) und führt `docs/entscheidungen.md` nicht unter
„Gemeinsame Dateien“ (Diff: 3 Dateien, siehe 3). §6 Nr. 6 verlangt vollständige Pflichtangaben. Mit dem Fix nachziehen.

**P3-5 – Kleinigkeiten (Verdacht, kein Beleg nötig):** `s4_52`–`s4_54` (Zielen, Spur nach Schuss) und `s4_01`–`s4_03` stehen in keiner
Spur-Inhaltszeile (`TIME` ist im Stand-Absatz, Z. 154, geregelt; `s4_52`–`s4_54` liegen im Bereich `s4_32`–`s4_55` von `zug`).
Satz „`s4_32`–`s4_55` vollständig“ genügt.

## 3. Ausgeführte Prüfungen

| Prüfung | Befehl | Ergebnis |
|---|---|---|
| Head, Arbeitsbaum | `git rev-parse HEAD; git status --porcelain` | `14302d6…`, leer |
| Diff nur Doku | `git diff --name-only af4ad17 HEAD` | `docs/arbeitspakete.md`, `docs/entscheidungen.md`, `docs/vorlagen/dosbox-aufnahme.md` |
| CI entfällt | `.github/workflows/build.yml` Z. 9, 12 `paths-ignore: ['docs/**', '**/*.md']` | „entfällt, nur Doku“ (§6 Nr. 3); `tools/pruefen.sh` nicht ausgeführt (kein `dotnet`, nur Doku) |
| Bilder vorhanden | `ls bilder/runde-1 \| grep -c '^s4_'` im Referenz-Repo (`c7f1d9b`, PR #13 gemergt) | 55; `s4_01`…`s4_55`; alle im Plan genannten Nummern (`04`, `05`, `08`–`12`, `15`–`29`, `30`, `31`, `32`–`55`, `49`–`51`, `55`) vorhanden |
| Bildinhalt gegen README | `grep -n 's4_' bilder/runde-1/README.md` | Zuschnitt stimmt: 4.1 `s4_04`–`s4_12`, 4.2 `s4_13`–`s4_29`, 4.3 `s4_30`/`s4_31` (feld); 4.4 `s4_32`–`s4_48`, 4.5 `s4_49`–`s4_55` (zug); Beobachtungen STICKY/ACCEL/NO, Kopfzeile ≥ 90°, Bestand 30 → 27 wie im Plan |
| Verweise im Repo | `runde.md` §7 Nr. 1–5, `zug.md` §4 Nr. 3, `re-grundlagen.md` §8 Nr. 2, `0C79:0428`, `0431:000C` | alle vorhanden und passend |
| R3-D3/R3-D4 Plan ↔ `entscheidungen.md` | Text verglichen | R3-D3 gleich; R3-D4 gleich in Option und Ergebnis, Wortlaut zu „IRQ2“ abweichend (P3-3) |
| `dosbox-aufnahme.md` | Punkte 6–12 und 13 gegen Plan | Plan („Punkte 6–12“, Stände = 13) und Vorlage stimmen überein |
| Dateigrenzen | `ls`, Globs gegen `src/`, `tests/`, `tools/reverse-engineering/`, `docs/analyse/` | Überschneidung nur `feld_schuss.py` (P2-1); `RoundSequence.cs` bei `feld` ausgenommen; `runde.md`-Abschnitte getrennt |

**Akzeptierte `[APPROX]`:** keine neuen im Plan; die bestehenden (Rotation in `Playfield`/`MenuScreen`, `Backgrounds.cs`) sollen durch
die Spur ersetzt werden. **Annahmen (nicht geprüft):** pixelgenaue Machbarkeit der Wand-Bildvergleiche ohne `TIME` (Startwert per
`SeedSearch` nur bei Static/Stars, sonst Rückfall D) und die Rücklauffrequenz bei `PV` (P3-2).
