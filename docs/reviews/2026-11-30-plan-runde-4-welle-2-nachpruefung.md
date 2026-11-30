# Nachprüfung: Plan Runde 4, Welle 2 (PR #222)

Review: [`2026-11-30-plan-runde-4-welle-2.md`](2026-11-30-plan-runde-4-welle-2.md) (Head `1b771810`). Geprüft: Base `23e2ca4a`, Head
`b681616b` (`git rev-parse HEAD` = Head, `git status --porcelain` leer), Delta `1b771810..b681616b` und die Befunde P2-1, P2-2, P3-1,
P3-2. **Nur Codelesen und Dokumentenvergleich** (reiner Doku-PR, kein `tools/pruefen.sh`, kein Testnachweis nach
`zusammenarbeit.md` §6 Nr. 4 nötig). Reviewer: Claude (frische Sitzung, geplanter Lauf, ohne Mitarbeit am PR).

## 1. Merge-Empfehlung

**Ja für diesen Head** (nur Codelesen). P2-1, P2-2, P3-1, P3-2 sind im Plan geschlossen, keine neuen Befunde. P3-3 bleibt wie
erwartet offen (optional).

## 2. Befunde

| Befund | Stand | Beleg (erneut ausgeführt) |
|---|---|---|
| P2-1 Zeichenweg/Zugang ohne Besitzer | **geschlossen** | `grep -n "ShotLog\|Draw\|Surface" src/BombRedone.Core/Computer/*.cs` → weiter keine Treffer (Problem real); Plan: Absatz „Grundlagen für Welle 2 (nur diese Spur, zuerst in Teil 1/2)“ weist Schussprotokoll (`ShotLog`), Wind, Gelände/Puffer über `ComputerContext` und den Weg der Zeichenbefehle bis `PlayfieldTurnDriver` allein `computer-wurf` zu, `computer-sicht` „nutzt das und erweitert es nur“; Dateiliste: „Zuerst `computer-wurf`, `computer-sicht` erweitert nur“ mit `ComputerContext.cs`, `PlayfieldTurnDriver.cs`, `PlayfieldTurn*`, `Core/Round/*` |
| P2-2 Dateigrenzen unvollständig | **geschlossen** | (a) `grep -n STUPID_PLAN tools/reverse-engineering/computer.py` → Z. 45, 315 (Problem real); Plan: „Zielmethode je Art statt `U129_STUPID_PLAN`, Generator mit Ausgabepfad je Spur“ in den Grundlagen, `computer.py` „allgemeine Hilfen“ nur `computer-wurf`. (b) eigene Testdaten `ComputerWurfProbeData.cs`/`ComputerSichtProbeData.cs`, `ComputerProbeData.cs`/`ComputerRoundProbeData.cs` (beide vorhanden) unverändert, außer `computer-wurf` erzeugt sie wegen der Grundlagen neu. (c) `ls tests/BombRedone.UI.Tests/Screens \| grep Playfield` → `Playfield*PictureTests` dort; Plan nennt `tests/BombRedone.UI.Tests/Screens/` mit Präfixen `PlayfieldComputerWurf*`/`PlayfieldComputerSicht*` |
| P3-1 `PendingIntelligence`-Zeile | **geschlossen** | `Intelligence.cs:105` weiter ein Zweig `>= Lobber and <= WindMaster` (Problem real); Plan: `computer-wurf` ersetzt ihn durch je eine Zeile je eigener Art und lässt `PendingIntelligence` für die übrigen, `computer-sicht` ergänzt nach dem Rebase; `ComputerKind.cs` „bleibt unverändert (alle sieben Arten vorhanden)“, stimmt mit `ComputerKind.cs:14–21` |
| P3-2 Adressen Twanger/Wind Master | **geschlossen** | Plan: „Twanger = `2192`/`2200`, Wind Master = `1B12`/`1B60`, `runde.md` §6.5/`ComputerKind.cs`; Text von C8 gegen die Disassembly von `2200` prüfen“, bei Wind Master „Text von C9 gegen die Disassembly von `1B60` prüfen“; stimmt mit `runde.md:450`, `computer.md:54–57`, `ComputerKind.cs:11–12` |
| P3-3 Lob & Shoot braucht `computer-wurf` | **offen, optional (bestätigt)** | Teil 5 von `computer-sicht` unverändert „erst nach Merge von `computer-wurf` auf `main` rebasen“; Wand-1–3-Teil schon nach Teil 2 wäre möglich, kein Mangel |

Neue Befunde im Delta: keine.

## 3. Geprüft ohne Befund

- `git diff --stat 1b771810 b681616b`: nur `docs/arbeitspakete.md` (+19/−10). Gesamt `origin/main...HEAD`: 2 Dateien
  (`docs/arbeitspakete.md`, `docs/entscheidungen.md`; 75 Einfügungen, 3 Löschungen), kein Code, keine Originaldaten → reiner
  Doku-PR, CI entfällt.
- Zuständigkeit für gemeinsame Dateien eindeutig: Dateiliste „Zuerst `computer-wurf`, `computer-sicht` erweitert nur“ nennt
  `Intelligence.cs`, `ComputerContext.cs`, `PlayfieldTurnDriver.cs`/`PlayfieldTurn*`, `Core/Round/*`, `computer.py` (allgemeine
  Hilfen); „Rebase-Konflikte in diesen Dateien löst `computer-sicht`“; Integrationsfolge `computer-wurf` → `computer-sicht`
  im Abschnitt „Zuständigkeit für gemeinsame Dateien“ (Welle 2) wiederholt, nicht widersprüchlich.
- Keine Überschneidung sonst: Arten, Dateien je Art, Tests je Präfix, Probe-Befehle (`computer_wurf.py`/`computer_sicht.py`),
  Testdaten je Spur und `computer.md` §9/§10 getrennt; `computer.md` §8 „nachziehen“ steht ohne Spurnennung bei den eigenen
  Dateien beider Spuren (§9 `computer-wurf`, §10 `computer-sicht`) – höchstens P3-Nit, kein Mangel: die Spuren ändern verschiedene
  Absätze, Konflikte löst `computer-sicht`. `docs/arbeitspakete.md` je Spur nur der eigene Statusabschnitt (Z. 179–185 vorhanden).
- Delta berührt `docs/entscheidungen.md` nicht; R4-D6 = A weiter stimmig.

## 4. Ausgeführte Prüfungen und `[APPROX]`

- `git fetch`, `git checkout b681616b`, `git diff 1b771810 b681616b` (gelesen), `git diff --stat origin/main...HEAD`; `grep`/`ls` auf
  `src/BombRedone.Core/Computer/*`, `Core/Round/RoundPlay.cs`, `tools/reverse-engineering/computer.py`,
  `tests/BombRedone.{Core,UI}.Tests`, `docs/analyse/{runde,computer}.md`. Kein Build, kein `tools/pruefen.sh`.
- Akzeptierte `[APPROX]`: keine neuen (Hilfsobjekt-Kopplung weiter `[APPROX]` bis `computer-sicht` Teil 5).
- Annahmen (nicht geprüft): Machbarkeit der Probe-Erweiterung je Art; Disassembly der Adressen `0129:1B60`/`2200`.
