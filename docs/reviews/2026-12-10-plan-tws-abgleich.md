# Review: Plan Runde 4, Spur `tws-abgleich` (PR #261)

Geprüft: Base `9a6b826f665c96dbc80825e7e1df4b0f4f8b8d4e`, Head `fbf74fc362726a55bac22180b0cb1b28d390b050` (`git rev-parse` des
PR-Heads stimmt, Base = `origin/main`). Reviewer: Claude (frische Sitzung, nicht am PR beteiligt), geplanter Lauf.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Reiner Doku-PR, die Spur ist übernahmefähig; die Befunde sind P3 und blockieren weder Merge noch Start.

## 2. Befunde

- **P3 – Nr. 8 (Laden) hat keinen Teil und keine Abnahme.** [Ziel](https://github.com/kaaasi/bomb-redone/blob/fbf74fc362726a55bac22180b0cb1b28d390b050/docs/arbeitspakete.md)
  verlangt „Abschnitt … deckt Nr. 1–8 ab“, Inhalt sagt „Bilder Nr. 8 hier nur zuordnen“, aber `Teile` 1–4 und `Abnahme` nennen
  Nr. 8 nicht. Beleg: `git show fbf74fc:docs/arbeitspakete.md | sed -n 190,214p`, Suche nach „Nr. 8“ trifft nur Ziel und
  Inhalt (3). Die Bilder liegen vollständig vor (`s5_04/09/14/15/21/25`, `s6_08`, `s6_21`, README `bilder/runde-1/`). Vorschlag: Nr. 8
  in Teil 4 aufnehmen, Abnahme „je Stand das Ladebild der README zugeordnet“.
- **P3 – Nr. 7 doppelt zugeordnet.** Teil 2 „Werte gegen Bilder (Nr. 1, 2, 5, 6, 7)“, Teil 3 „Computer und Teams (Nr. 3, 4), `BOSS.TWS`“.
  Beide Teile würden `s5-7-boss` anfassen; für Läufe mit Teilen und Fortsetzungen ist die Zuordnung dadurch nicht eindeutig.
- **P3 – Base ohne SHA.** „von `main` nach Merge dieses Plans“ erfüllt `zusammenarbeit.md` §2 („Base-SHA“) erst nach dem Merge; Vorgänger
  (`computer-wurf`, `computer-sicht`, `p3-runde-4a`) haben dieselbe Form, `computer-grund` nannte den SHA. Die Leitstelle trägt ihn im Startaufruf nach.
- **Annahme, kein Befund:** „Go Nutzer 10.12.2026“ steht nur im PR selbst, nicht in `docs/entscheidungen.md`; das Repo kann es nicht belegen.
  `AGENTS.md` §2.8 verlangt das Go vor dem Start, nicht vorab im Plan.

## 3. Ausgeführte Prüfungen

- `git diff --stat origin/main pr261`: **2 Dateien, +33/−2** (`docs/arbeitspakete.md`, `docs/formate/spielstand.md`), identisch zu
  `gh api …/pulls/261/files`; kein Code, keine Tests, keine Binärdaten. CI entfällt damit begründet; `tools/pruefen.sh` nicht
  ausgeführt (kein Code im Diff) – kein Testnachweis nach `zusammenarbeit.md` §6 Nr. 4 beansprucht, Empfehlung stützt sich auf Lesen und die Proben unten.
- `git ls-remote https://github.com/kaaasi/bomb-referenz HEAD` → `1063064c…` (Zugriff vorhanden, Klon gelesen).
- **Stände:** `original/spielstaende/` enthält alle genannten Dateien `s5-1` … `s5-7`, `s6-3-computer`, `s6-4-teams`; `s5-3`/`s5-4` sind in der
  README als „ersetzt durch `s6-3`/`s6-4`“ markiert, wie im Plan. Nr.-Zuordnung (1, 2, 5, 6, 7 aus Sitzung 5; 3, 4 aus Sitzung 6) stimmt mit
  README und `spielstand.md` „Benötigte Originalstände“ überein; alle acht Nummern sind abgedeckt (Nr. 8 siehe P3).
- **Längenformel** `SavedGame.SizeFor` (`src/BombRedone.Formats/SavedGame.cs`: 30 + 41 + 118·n + 7·Computer + 583) gegen die Dateigrößen:
  2/0 → 890 ✓, 2/1 → 897 (`s5-5`) ✓, 6/3 → 1383 (`s6-4`) ✓, 10/8 → 1890 (`s6-3`) ✓. Die Rundreise-Abnahme ist damit rechnerisch erreichbar.
- PR-Verweise `kaaasi/bomb-referenz#16`, `#17`, `#18` existieren und sind gemergt; `bilder/runde-1/README.md` enthält die Nr.-8-Bilder.
- Verweise im Plan existieren: `SavedGame*.cs` (Formats), `SavedGameOriginalTests.cs` (Suchweg `BOMB_SPIELSTAENDE`/`~/referenz`),
  `SavedGameIntelligence`, `Core/Computer/ComputerKind.cs`, Abschnitt „Abgleich mit Originalständen“ in `spielstand.md`, Kandidaten
  `+1Bh`, `+23h`, `DS:47D8`, `DS:47E6/47E8`, `O3:7847` stehen dort (Zeilen 48–56, 131, 151, 188–194).
- **Übernahmefähigkeit** (`zusammenarbeit.md` §2): Ziel ✓, Teile ✓, Branch ✓, Base (nach Merge, s. o.), Dateigrenzen ✓ (Formats, Tests, `spielstand.md`,
  lesend `Core/Computer`), Abnahme ✓ mit Testanforderung `[GameDataFact]`, Modell ✓ (Opus 5.5, 3 Fortsetzungen wie `spur-start.md`).
- **Abgrenzung Speichern-Spur:** eindeutig – Laden (`O3:7847`, Verhalten danach) und Speichern gehören der späteren Spur, hier nur lesen und Bilder zuordnen
  (konsistent mit R4-D1/R4-D2 in `docs/entscheidungen.md`). `spielstand.md` §„Benötigte Originalstände“ verweist jetzt auf die Spur.
- **Offene Nutzerentscheidung:** keine erkennbar; Mehrdeutigkeiten werden nach `AGENTS.md` §2.10 als Beobachtung stehen gelassen.
- Akzeptierte `[APPROX]`: keine (kein Code).
