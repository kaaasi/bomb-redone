# Review: Spur computer-wurf (PR #225)

Geprüft: Head `559d4c7df59376db592b18d407ac4b6c7b39fde8`, Base `58b3bdd6` (`git rev-parse HEAD` = Head, `git status --porcelain`
leer; Base = aktueller `main`, im Branch per Merge-Commit `18b2ed8` übernommen). Reviewer: Claude Opus 5.5, frische Sitzung,
geplanter Lauf, Erstreview. Head-Links: `https://github.com/kaaasi/bomb-redone/blob/559d4c7/<pfad>#L<z>`.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle drei Läufe von `tools/pruefen.sh` grün. Die Probe `tools/reverse-engineering/computer_wurf.py`
lief vollständig neu (`befunde` 7/7, `plan`, `zug`, `runde`, `folge`); `csharp` und `csharp-runden` erzeugen **bytegleich** die
eingecheckten `ComputerWurfProbeData.cs` (106 Z.) und `ComputerWurfRoundProbeData.cs` (1081 Z.). Die Tests prüfen je Planung
Befehl, Objekt, Satz samt +5Eh, `RandSeed` samt Zahl der Zufallsaufrufe, jeden Zeichenaufruf mit dem Bild davor sowie Bild und
Puffer danach; Züge, Runden und Folgen an allen Messpunkten. 15 von 22 Mutationen werden rot; die grünen sind Grenzfälle exakter
Real-Gleichheit oder gleichwertig, drei sind Testlücken (P3). Lobber (`mod 32767`) und Wind-Master-Konstanten stimmen mit
`BOMB.EXE` überein. Abnahme erfüllt, #219 abgedeckt. Keine P0–P2.

## 2. Befunde

Keine P0–P2.

- **P3-1 Testlücke Wind Master/Windless Wit – Abbruchbedingungen der Versuche.**
  `src/BombRedone.Core/Computer/WindMaster.cs#L117` (`PlanPower < 0` → verworfen): Zeilen entfernen (M12) bleibt grün;
  `WindMaster.cs#L119` und `WindlessWit.cs#L75` (`10 · Energie`): Faktor 10 → 11 (M9, Windless Wit) bleibt grün. Negative Kraft
  ist erreichbar (Winkel > 90 bei Ziel rechts bzw. t² > 0 mit C < 0, `computer.md` §9.7), kommt in den 21 `plan`-Fällen aber nicht
  vor; die Energiegrenze wird nie knapp getroffen. Vorschlag: je ein `plan`-Fall mit verworfener negativer Kraft und mit Kraft
  genau 10 · Energie bzw. knapp darüber.
- **P3-2 Testlücke Zeichenweg `TurnSession` → Ansicht.** `src/BombRedone.Core/Turn/TurnSession.cs#L566`
  (`_view.ComputerDrew(...)`): Aufruf entfernen (M20) lässt alle 198 `Playfield*`-Tests der UI grün.
  `PlayfieldComputerWurfViewTests` ruft `PlayfieldTurnView.ComputerDrew` nur direkt auf (M21 dort rot). Vorschlag: ein Zug mit
  Wind Master über `TurnSession` mit `PlayfieldTurnView`, der die stehenbleibenden Punkte (Ziel am unteren Rand) im Bild erwartet.
- **P3-3 Hinweis (kein Fehler) Reichweite der Wind-Master-Reste.** Die Reste (`computer.md` §9.7) gehen nur auf den Schirm der
  Ansicht, nicht in `Playfield.Screen` (Modell von A000h, das Schuss und `ShownPixel` lesen). Im Spiel heute folgenlos: Panzer
  stehen bei x = 16..305 (`Playfield.cs#L265-L266`), Reste fallen also nur in Spalte 0 bzw. über 16 Bit in die Zeilen 0..5 –
  beides außerhalb des Feldes (`FieldLeft` 8, `FieldTop` 28), wo `ShownPixel` ohnehin den Schirm der Ansicht liest. Sollten
  Panzer später waagrecht ziehen können, gehören die Zeichenbefehle nach `Playfield.Screen`. Der PR nennt die Grenze in
  „Restlücken“; das `[APPROX]` in `PlayfieldTurnView.cs#L52-L60` erwähnt sie nicht – beim nächsten Lauf eine Zeile ergänzen.

**Erwartet offen – bestätigt:**

- **Twanger-Fälle nur als Beleg für `computer-sicht` (R4-D7 = A):** `plan` 63–66, `zug` 8–9 und `runde` 8 laufen in der Probe
  `ok` und stehen in den Testdaten, werden aber nicht geprüft (`ComputerWurfRoundProbeTests.cs#L13-L15` filtert Namensindex 5 der Probe,
  `ComputerWurfProbeTests.Cases` nur Arten 2/5/7); Twanger bleibt `PendingIntelligence` (`IntelligenceTests`).
- **P3 #229** (`runde.md` §6.5 C8/C9): offen, im PR nicht angefasst; `computer.md` §8 nennt die richtige Zuordnung.

## 3. Ausgeführte Prüfungen

**Prüfung** (`source ~/claude-tools/env.sh; tools/pruefen.sh`, alle drei Läufe, SDK 10.0.402, Originaldaten und Referenzbilder
per `tools/claude/fetch-reference.sh` und `… bilder`; ein erster Lauf ohne `bilder/` hatte 51 rote Bildtests – Umgebung):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2684 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2441 | 0 | 92 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2441 | 243 | 0 |

CI auf dem Head: `build` success. `python3 -I .github/scripts/originalschutz_pruefen.py`: „Keine Originaldateien eingecheckt.“

**Probe:** `python3 -I tools/reverse-engineering/computer_wurf.py --root-out <scratch> plan|zug|runde|folge`, dann `csharp` und
`csharp-runden` → `diff` gegen die Testdaten: keine Unterschiede. `plan` 88 Fälle (Lobber 45, Windless Wit 18, Wind Master 21,
Twanger 4); `runde` 12 Fälle alle `ok` (z. B. Runde 5: 118 Züge, Ende `B9C390A5`; Runde 11 mit Herb: 5 Züge, `937EF18C`),
`folge` 3 Fälle `ok` (Lobber über zwei Spiele; Wind Master und Windless Wit). Wände 0–3 in `runde`, Wind ≠ 0 in `plan`/`runde`.

**Disassembly** (`ndisasm` auf `BOMB.EXE`, Ladebild ab Dateioffset 0x16A0):
- `12CE:0AB8` (`BOMB.EXE 0x15238`): vorzeichenbehaftete LongInt-Division, Quotient DX:AX, Rest BX:CX mit Vorzeichen des Dividenden,
  Teiler 0 → Laufzeitfehler 200. Aufruf im Lobber `0129:0CF0–0D01`: `mov cx,7FFFh; xor bx,bx; call 12CE:0AB8; mov ax,cx;
  mov dx,bx` – gelesen wird der **Rest**, also `mod 32767` wie `Lobber.cs#L149` (M1 rot, 3 Fälle).
- Wind Master `0129:1B60`: Ziel `push [47DAh]; call 12CE:1675 (Random); inc ax` (`1B98`); Konstanten `1D3A` 8A/0000/7A00 = 1000,
  `1E18` 7C/CDCC/CCCC = −0,05, Wind `mov ax,[E8A2h]` (`1E77`), `1E80` 0,5, `1E8C` 8D/0000/1C40 = 5000, `2052`/`2079`
  8F/0000/7FFE bzw. FFFE = ±32767 – wie `WindMaster.cs#L14-L28`. Regionen-SHA (`befunde`) aller drei Arten 7/7 ok.

**Zeichenweg / Architektur:** `ComputerContext.Drawings` (Core) → `TurnSession` ruft `ITurnView.ComputerDrew` (Standard leer) →
`PlayfieldTurnView` spielt mit `ComputerCanvas` (Core, nutzt nur `Core.Graphics`) auf den Schirm. `Core` referenziert weder `UI`
noch MonoGame (Suche leer). Zufall nur über `context.Random`.

**Gemeinsame Dateien:** `Intelligence.cs` +3 Zeilen (Lobber, Windless Wit, Wind Master), `ComputerRoundProbeTests.cs` nur
`CheckTurn`/`CheckRound`/`CheckBattle` geöffnet plus Wind und leeres Schussprotokoll im Zug (bestehende Tests weiter grün),
`TurnHarness` +2 Fälle (`guidance`, `shots`); `TurnSession.cs`/`TurnTypes.cs` stehen nicht im Plan, sind aber minimal (+23/−2) und im
PR begründet. Merge-Commit `18b2ed8`: Eltern `a29687e` und `58b3bdd` (= Base), `git show --remerge-diff` leer (keine
Konfliktauflösung); `git diff 58b3bdd...HEAD` = `git diff 58b3bdd HEAD` (22 Dateien).

**Mutationen** (Kopie des Heads, je eine Änderung, `dotnet test` mit `BOMB_REQUIRE_GAMEDATA=1`, Filter `ComputerWurf*` bzw.
`Playfield*`; Zahl roter Tests): M1 Lobber ohne `% 32767` (3) · M2 Lobber Schleifenende `i >= top + 1` (28) · M3 `<= 0,5` → `<`
(grün, exakt 0,5) · M4 negative Kraft ohne `· 2` (2) · M5 `abs > 15` → `>=` (grün, Fehlweite genau 15) · M6 ohne Rücksetzen +5Eh (4)
· M7 Windless Wit `tries <= 40` → `<` (2) · M8 Rohrversatz ohne Richtung (3) · M9 Windless Wit `10 ·` → `11 ·` Energie (**grün**,
P3-1) · M10 Wind Master ohne halben Wind (10) · M11 ohne Untergrenze −32767 (grün, gleichwertig: Kraft wird dann ohnehin
verworfen) · M12 ohne `Kraft < 0` (**grün**, P3-1) · M13 Wind Master mit `RestoreScreen` (20) · M14 `t² <= 0` → `< 0` (grün, exakt
0) · M15 Ellipse mit Clip (4) · M16 Waffe: niedrigste statt höchste (2) · M17 `RoundPlay` ohne Schussprotokoll (8) · M18 ohne Wind
(3) · M19 ohne `GuidanceTarget = Target` (1, Runde 11 – #219) · M20 `TurnSession` ohne `ComputerDrew` (**grün**, P3-2) · M21
Ansicht spielt nichts ab (1) · M22 `ShotLog.Entry` um einen Eintrag versetzt (30).

**Akzeptierte `[APPROX]`:** `PlayfieldTurnView.ComputerDrew` (alles in einem Bild, eigener Puffer statt `DS:E5BC`; Wind Master legt
vor `CopyEllipse` stets selbst `SaveScreen` an, der frische Puffer ist also nie ungelesen leer); Endlosschleifen des Originals als
Ausnahme (`Lobber.cs#L86`, `#L180`, `WindlessWit.cs#L99`; im Spiel nicht erreichbar, solange die Runde mit dem letzten Gegnerteam
endet); `ShotLog.Entry` liest außerhalb des Protokolls 0 (Eintrag ≤ +5Eh − 1, 201 Einträge je Satz).

**Annahmen (nicht geprüft):** Ob `DS:E5BC` im Original nach der Planung noch von einem Fenster gelesen wird, habe ich nicht im
Disassembly verfolgt; die Runden- und Folgevergleiche (Feld-Hashes an allen Messpunkten) zeigen keine Abweichung.
