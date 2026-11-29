# Nachprüfung PR #185 – Plan Runde 3: Folgespuren Sitzung 4 (Punkte 1–5), R3-D3 = B, R3-D4 = A

Nachprüfung des Reviews `docs/reviews/2026-11-29-plan-folgespuren-s4.md` (Empfehlung nein an `14302d6`). Geprüft: nur Delta
`14302d6..2ed7ff9` und die genannten Befunde. Base `af4ad17`, Head `2ed7ff90e3f3038f761c5a611d275547625c3c54`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer).
Reviewer: Claude Sonnet 5.5, frische Sitzung ohne Beteiligung am PR (reine Doku-Prüfung).
Gegenbeispiele erneut ausgeführt: P2-1 (siehe 2). Erwartet offen: – (keine genannt).

## 1. Merge-Empfehlung

**Ja** für Head `2ed7ff9`, **nur Codelesen** (Delta ist reine Doku, kein `dotnet` in der Sitzung; Testnachweis nach
`zusammenarbeit.md` §6 Nr. 4 entfällt mit dem Delta, CI entfällt per `paths-ignore`). P2-1 und P3-1 bis P3-5 sind behoben, R3-D4
ist in Plan und `docs/entscheidungen.md` gleich gefasst. Offen bleiben zwei P3 (Fundstelle und Kennzeichnung der Taktangabe), beide
im Plan der Spur nachziehbar; sie verhindern den Merge nicht. `main` ist seit dem Review nur um den Review-PR #186 (nur
`docs/reviews/…`) gewachsen; GitHub meldet für #185 `mergeable: true`, `mergeable_state: clean`.

## 2. Befunde

**P2-1 – behoben.** Gegenbeispiel erneut: `cd tools/reverse-engineering && ls feld* hintergrund*` → `feld.py feld_cpu.py
feld_machine.py feld_schuss.py` (`hintergrund*` gibt es noch nicht). Zeile von `bilder-s4-feld`
([Z. 196](https://github.com/kaaasi/bomb-redone/blob/2ed7ff90e3f3038f761c5a611d275547625c3c54/docs/arbeitspakete.md#L196)):
`{feld*,hintergrund*}` „(außer `feld_schuss*`)“; `bilder-s4-zug` ([Z. 210](https://github.com/kaaasi/bomb-redone/blob/2ed7ff90e3f3038f761c5a611d275547625c3c54/docs/arbeitspakete.md#L210)):
`{zug*,feld_schuss*}`; Zuständigkeitsliste ([Z. 256–258](https://github.com/kaaasi/bomb-redone/blob/2ed7ff90e3f3038f761c5a611d275547625c3c54/docs/arbeitspakete.md#L256)) nennt `feld_cpu.py`, `feld_machine.py` ausdrücklich bei `bilder-s4-feld`.
Alle vier Dateien gehören jetzt genau einer Spur (`feld.py`, `feld_cpu.py`, `feld_machine.py` → feld; `feld_schuss.py` → zug). Weitere
Globs der beiden Zeilen (`Core/{Playfield,Graphics}` ↔ `Core/{Shot,Turn}`, `Screens/Playfield*` außer `PlayfieldShot*`/`PlayfieldTurn*`
↔ `PlayfieldShot*`, `PlayfieldTurn*`, `TankInfoWindow*`, `StatusWindow*`) bleiben überschneidungsfrei (`ls` gegen
`src/BombRedone.UI/Screens`: `TankInfoWindow.cs`, `StatusWindow.cs` vorhanden).

**P3-1 – behoben.** Z. 256–260 ordnen `PlayfieldScreen.cs` (Kopfzeile, Wandbeschriftung), `Core/Playfield/PlayfieldTank.cs` (Bestand)
und den Testhelfer `tests/BombRedone.UI.Tests/Screens/PlayfieldSession*` der Spur `feld` zu; `zug` liest, legt eigene Helfer an und
ändert höchstens minimal mit Begründung im PR (`AGENTS.md` §2.5). Alle drei Pfade existieren; `PlayfieldSession*` trifft nur
`PlayfieldSession.cs`, nicht `PlayfieldShotSessionTests.cs` (zug).

**P3-2 – im Kern behoben, Rest siehe N-1/N-2.** R3-D4 Option A ([Z. 179](https://github.com/kaaasi/bomb-redone/blob/2ed7ff90e3f3038f761c5a611d275547625c3c54/docs/arbeitspakete.md#L179))
trennt jetzt: Handler, Schritt, Richtung `[ORIGINAL]`; Frequenz bei `PV` (Rücklauffrequenz, Modus 13h) `[APPROX]`, Nachteil
„setzt keinen Takt“. Beleg im Referenz-Repo (`c7f1d9b`): `grep -nE 'out +0x(40|42|43)\b|mov d[lx],0x(40|41|42|43)\b'
analyse/re-runde/listings/*.asm analyse/re-grundlagen/listings/*.asm` → nur `seg_11F8.asm:301–305` (`out 0x43,al` mit `0xB6`,
`out 0x42,al`: Kanal 2, Lautsprecher) und `:73`/`seg_12CE:1909` (`0x40` als BIOS-Datensegment bzw. Zeichen); kein Zugriff auf Kanal 0.
Das Programm setzt also weder bei `PV` noch bei `PT` einen Takt – Aussage des Plans „setzt keinen Takt“ stimmt.

**P3-3 – behoben.** Plan ([Z. 173–175](https://github.com/kaaasi/bomb-redone/blob/2ed7ff90e3f3038f761c5a611d275547625c3c54/docs/arbeitspakete.md#L173))
und `entscheidungen.md` Z. 56 sagen beide „laut Beobachtung des Nutzers“ und „offenbar“; der Plan nennt `s4_05` (Einstellung),
`s4_08`–`s4_12` (`PT`) und `s4_06`/`s4_07` als „kein Beleg“. Gegenprobe `bilder/runde-1/README.md` Z. 204, 207–211, 317–319: stimmt
(`s4_05` = `BOMBCFG` Palette Options `PV`; `s4_08`–`s4_12` = `PT`; `s4_06`/`s4_07` laut Z. 318 „kein Beleg“). Restunterschied nur
„(Modus 13h)“ in der Planzeile gegenüber `entscheidungen.md`: inhaltsgleich.

**P3-4 – behoben.** `gh api repos/kaaasi/bomb-redone/pulls/185 --jq .body`: Head `2ed7ff9`, Review #186 mit Ergebnis genannt,
R3-D3 = B/R3-D4 = A, `docs/entscheidungen.md` unter „Gemeinsame Dateien“, `[APPROX]` der `PV`-Frequenz unter Restlücken; `draft: false`.
Label fehlt noch (setzt dieses Review).

**P3-5 – behoben.** [Z. 204](https://github.com/kaaasi/bomb-redone/blob/2ed7ff90e3f3038f761c5a611d275547625c3c54/docs/arbeitspakete.md#L204):
„`s4_32`–`s4_55` vollständig (auch Zielen und Spur `s4_52`–`s4_54`)“.

**Neu, aus dem Delta und seiner Umgebung (beide P3, Beleg als Codesuche/Lesen):**

- **N-1 – falsche Fundstelle in der Spurzeile.** [Z. 188–190](https://github.com/kaaasi/bomb-redone/blob/2ed7ff90e3f3038f761c5a611d275547625c3c54/docs/arbeitspakete.md#L188):
  „Palettenrotation nach R3-D4 … (Takt, Schritt, Richtung `0C79:0428`; `MenuScreen` und `Playfield` statt `[APPROX]`)“. `0C79:0428`
  ist die Einbauroutine, die nur die Vektoren setzt (`seg_0C79.asm` Z. 434–490: `mov [es:0x28],0xe3` = INT 0Ah, `[es:0x70]` = INT 1Ch);
  Tick, Schritt und Richtung stehen im Handler `0C79:00E3` (`re-grundlagen.md` Z. 103–106, `menue.md` Z. 31–33). „Takt“ in dieser
  Klammer widerspricht zudem R3-D4 (Frequenz `[APPROX]`). Vorschlag: „Handler `0C79:00E3`, Einbau `0C79:0428`; Schritt und Richtung
  `[ORIGINAL]`, Takt `[APPROX]` (R3-D4)“. Vor Start der Spur ändern, damit die Spur keinen Takt als `[ORIGINAL]` einträgt.
- **N-2 – `PT`-Frequenz nicht als `[APPROX]` gekennzeichnet.** Plan Z. 179 und `entscheidungen.md` Z. 56 nennen „Frequenz bei `PT`
  18,2 Hz (INT 1Ch)“ vor dem `[APPROX]`, das nach Satzbau nur die `PV`-Rücklauffrequenz trägt. Das Repo führt die `PT`-Tickdauer bisher
  als `[APPROX]` (`MenuScreen.cs` Z. 105 „PC hardware, not from the files“; `menue.md` Z. 33). Die Disassembly stützt das: kein Zugriff
  auf Kanal 0 des Zeitgebers (siehe P3-2), 18,2 Hz ist die Voreinstellung des BIOS, nicht Wert des Programms. Vorschlag: „Frequenz bei
  `PT` (18,2 Hz, BIOS-Voreinstellung) und bei `PV` (Rücklauf, Modus 13h) `[APPROX]`“.

## 3. Ausgeführte Prüfungen

| Prüfung | Befehl | Ergebnis |
|---|---|---|
| Head, Arbeitsbaum | `git fetch origin pull/185/head:pr185; git rev-parse HEAD; git status --porcelain` | `2ed7ff9…`, leer |
| Delta | `git diff --stat 14302d6 2ed7ff9` | 2 Dateien (`docs/arbeitspakete.md`, `docs/entscheidungen.md`), 10 +/7 − |
| PR gesamt nur Doku | `git diff --name-only af4ad17 HEAD` | `docs/arbeitspakete.md`, `docs/entscheidungen.md`, `docs/vorlagen/dosbox-aufnahme.md` |
| Mergefähigkeit | `gh api repos/kaaasi/bomb-redone/pulls/185 --jq '{mergeable,mergeable_state,draft}'` | `true`, `clean`, `false` (lokal im flachen Klon nicht prüfbar: „unrelated histories“) |
| CI | `.github/workflows/build.yml` `paths-ignore: ['docs/**', '**/*.md']` | „entfällt, nur Doku“ (§6 Nr. 3) |
| `tools/pruefen.sh --schnell` | `which dotnet` | kein `dotnet`, nicht ausgeführt (nur Doku, kein Code im Delta) |
| P2-1 | `ls feld* hintergrund*`, Globs aus Z. 196/210/256–260 | je Datei genau eine Spur |
| Taktzugriffe | `grep` auf Ports 0x40/0x42/0x43 in allen Listings (Referenz-Repo `c7f1d9b`) | nur Kanal 2 (`seg_11F8`), kein Kanal 0 |
| Bildzuordnung | `bilder/runde-1/README.md` Z. 204–211, 317–319 | wie im Plan |
| R3-D4 Plan ↔ `entscheidungen.md` | Text verglichen | gleich in Option, Beobachtungswortlaut, `[APPROX]`; N-2 betrifft beide |

**Akzeptierte `[APPROX]`:** Rücklauffrequenz bei `PV` (R3-D4, Spur setzt `[APPROX]`). **Annahmen (nicht geprüft):** 70 Hz als
Rücklauffrequenz von Modus 13h (Hardwarewert, in DOSBox nicht gemessen); Machbarkeit der Wand-Bildvergleiche ohne `TIME`
(Rückfall D); Originaldaten-Lauf nicht nötig, da keine Codeänderung. Hinweis außerhalb des PR: `bilder/runde-1/README.md` Z. 206
nennt `s4_07` „steht still“, Z. 318 nennt es „kein Beleg für die Rotation“ – im Referenz-Repo angleichen.
