# Review: Plan Runde 4, Welle 2 (PR #222)

Geprüft: Base `23e2ca4a`, Head `1b771810` (`git rev-parse HEAD` = Head, `git status --porcelain` leer). **Nur Codelesen und
Dokumentenvergleich** (reiner Doku-PR, kein `tools/pruefen.sh`, kein Testnachweis nach `zusammenarbeit.md` §6 Nr. 4 nötig).
Reviewer: Claude (frische Sitzung, geplanter Lauf, ohne Mitarbeit am PR).

## 1. Merge-Empfehlung

**Nein für diesen Head** – zwei P2 in den Dateigrenzen (Befund 1, 2); beide sind mit wenigen Zeilen im Plan zu schließen, danach
Nachprüfung des Deltas. Der Rest (R4-D6, Teile, Abnahme, Abhängigkeit Lob & Shoot, Modell) ist stimmig.

## 2. Befunde

**P2-1 – Zeichnen aus dem Computer ist nicht zugeschnitten; beide Spuren brauchen denselben Weg und niemand besitzt ihn.**
Lobber (Kreis, Kreuze, Wiederherstellen), Windless Wit (Zielkreuz), Rifleman und Wind Master (Sichtlinien) zeichnen im Bild.
`ComputerContext` kennt nur Panzer, Wand, Zufall ([`ComputerContext.cs`](../../src/BombRedone.Core/Computer/ComputerContext.cs)
Z. 17–25), `Core` darf `UI` nicht kennen (`AGENTS.md` §4). Der Plan nennt als Dateigrenze nur `ComputerContext.cs` „lesender Zugriff“
und UI-Helfer `PlayfieldComputerWurf*`/`PlayfieldComputerSicht*`; wie Zeichenbefehle (oder Gelände-/Pufferzugriff für die
Sichtlinien, Wind für Twanger, Schussprotokoll für den Lobber) von der Art in `Core` zum Bild kommen, steht nirgends. Zwei
parallele Spuren würden zwei Mechanismen in dieselbe Datei und denselben `PlayfieldTurnDriver` einführen.
Beleg: `grep -n "ShotLog\|Draw\|Surface" src/BombRedone.Core/Computer/*.cs` → keine Treffer; `ShotLog` liegt in `Core/Round`
(`RoundPlay.cs:63`), `ComputerContext` hat keinen Zugriff.
Vorschlag: Mechanismus (z. B. Zeichenereignisse oder Schnittstelle am Kontext) einer Spur zuweisen – naheliegend `computer-wurf`
als erste in der Integrationsfolge, `computer-sicht` nutzt ihn – und `ComputerContext.cs`/`PlayfieldTurnDriver.cs` entsprechend
als „zuerst `computer-wurf`, `computer-sicht` erweitert nur“ benennen.

**P2-2 – Dateigrenzen lassen betroffene Dateien aus.**
(a) Die Probe `computer.py` ist an Mr. Stupid festgenagelt: `U129_STUPID_PLAN` (`computer.py:45`), `run_plan` ruft ihn (Z. 315),
`PLANS`/`ZUG`/`battles` bauen darauf. Je Art ist mehr nötig als „Registrierung“ (Plan: „`computer.py` (Registrierung)“): Zielmethode
je Art in `run_plan`/`cmd_plan`, `make_computers`, Fallmengen. Beide Spuren ändern dieselben Funktionen.
(b) Die Abnahme „bitgleich zur Probe“ erzeugt Testdaten mit `computer.py csharp`/`csharp-runden` nach
`tests/BombRedone.Core.Tests/Computer/ComputerProbeData.cs` und `ComputerRoundProbeData.cs` (Z. 908–1020 der Probe) – beide Dateien
stehen in keiner Spurgrenze; beide Spuren würden sie neu erzeugen (Konflikt in generierten Dateien).
(c) „Zeichnen und Wiederherstellen pixelgleich zur Probe“ und „Bild … pixelgleich“ gehören nach `tests/BombRedone.UI.Tests/Screens/`
(dort liegen die `Playfield*PictureTests`); die Grenze nennt nur `tests/BombRedone.Core.Tests/Computer/`.
Beleg: `grep -n "STUPID_PLAN" tools/reverse-engineering/computer.py`; `ls tests/BombRedone.UI.Tests/Screens | grep Playfield`;
`git diff --stat origin/main...origin/prozess/runde-4-welle-2` zeigt nur `arbeitspakete.md`, `entscheidungen.md`.
Vorschlag: je Spur eigene Datendatei (`ComputerWurfProbeData.cs`, `ComputerSichtProbeData.cs`; Generator mit Ausgabepfad je Spur),
`computer.py` als gemeinsame Datei benennen mit „allgemeine Hilfe nur `computer-wurf`“, UI-Testdateien mit Präfix je Spur zulassen.

**P3-1 – `PendingIntelligence`-Zeile wird von beiden Spuren geändert.** Die Plan-Aussage „je Spur nur die Zeilen in `Create`“ trifft
nicht zu: `Create` hat einen einzigen Zweig `>= Lobber and <= WindMaster => PendingIntelligence`
([`Intelligence.cs:105`](../../src/BombRedone.Core/Computer/Intelligence.cs)); jede Spur muss ihn zerlegen → sicherer Rebase-Konflikt.
Hinweis in den Plan: `computer-wurf` ersetzt den Bereich durch je eine Zeile je Art und lässt `PendingIntelligence` für den Rest;
`computer-sicht` ergänzt nach dem Rebase. `ComputerKind.cs` ist dagegen unnötig als gemeinsam geführt: der Enum enthält schon alle
sieben Arten (`ComputerKind.cs:14–21`).

**P3-2 – Adressangabe Twanger/Wind Master verwirrend und `computer.md` §8 veraltet.** Plan: „Twanger (C8, Adressen nach `computer.md`
§8 prüfen: `1B60` bzw. `2200`)“. Belegt ist die Korrektur schon: `runde.md` §6.5 Z. ~451 („Twanger `2192`/`2200`, Wind Master
`1B12`/`1B60`, vertauscht“) und `ComputerKind.cs` Z. 11–12. Offen ist nur, ob die **Beschreibungen** C8/C9 der richtigen Methode
folgen (`computer.md` §8 letzter Punkt). Den Plantext so fassen: „Twanger = `2192`/`2200`, Wind Master = `1B12`/`1B60`; Text von
C8/C9 gegen die Disassembly dieser Methoden prüfen“.

**P3-3 – Lob & Shoot ohne Wand 1–3 braucht den Lobber, mit Wand 1–3 nur den Rifleman.** Teil 5 von `computer-sicht` wartet in jedem
Fall auf den Merge von `computer-wurf` (Plan eindeutig, bestätigt). Verbesserung nur optional: Wand-1–3-Teil schon nach Teil 2
möglich. Kein Mangel.

## 3. Geprüft ohne Befund

- `--stat`: 2 Dateien (`docs/arbeitspakete.md` +66/−3, `docs/entscheidungen.md` +1), kein Code, keine Originaldaten; CI entfällt.
- Übernahmefähigkeit nach `zusammenarbeit.md` §2: Ziel, Teile, Branch/Base („von `main` nach Merge dieses Plans“), Abnahme,
  Modell (Opus 5.5, höchstens 3 Fortsetzungen) vorhanden; Dateigrenzen unvollständig (Befund 1–2). Bearbeiter/Draft-PR kommen
  mit dem Spurstart.
- Fundstellen gegen `runde.md` §6.5/§6.6 und `computer.md` §8: C4–C9 (Ziel `+0Ch`, Schussprotokoll `DS:4A80`, `12CE:0AB8`,
  Puffer `DS:E5BC`, Tabelle `0B25:00BD`, 41 Versuche, `0129:2300`–`2D00`, Init `Random(4)`) stimmen mit dem Plan überein; #219
  (Ziel `0129:01A6`) wird dem Lobber zugewiesen und passt zu `computer-grund-nachpruefung` P3-2.
- Überschneidung der Spuren: Arten und Probe-Abschnitte (`computer.md` §9/§10), `computer_wurf.py`/`computer_sicht.py`, Tests je
  Präfix überschneidungsfrei; Überschneidung nur in den benannten gemeinsamen Dateien und zusätzlich in Befund 1–2 und P3-1.
- R4-D6 = A: `entscheidungen.md` Z. 67, Kopf „R4-D1 bis R4-D6“ und Status „R4-D5 = C … R4-D6 = A und Go“ in `arbeitspakete.md`
  stimmig; Zuständigkeit „Welle 2“ und neue Statusabschnitte `computer-wurf`/`computer-sicht` vorhanden. Alter Satz „Vorschlag:
  Wurfbahn/Schussprotokoll gegenüber Sichtlinien“ ist ersetzt.

## 4. Ausgeführte Prüfungen und `[APPROX]`

- `git fetch`, `git diff --stat`/`git diff origin/main...origin/prozess/runde-4-welle-2`, `grep`/`ls` auf `src/BombRedone.Core/Computer/*`,
  `tools/reverse-engineering/computer.py`, `tests/*`, `docs/analyse/*`. Kein Build, kein `tools/pruefen.sh`.
- Akzeptierte `[APPROX]`: keine neuen; die Hilfsobjekt-Kopplung bleibt `[APPROX]` bis `computer-sicht` Teil 5 (Plan).
- Annahmen (nicht geprüft): Machbarkeit der Probe-Erweiterung je Art; Disassembly der Adressen `0129:1B60`/`2200`.
