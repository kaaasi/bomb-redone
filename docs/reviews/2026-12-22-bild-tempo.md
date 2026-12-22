# Review: bild-tempo (#424) – Erstreview

Sitzung: `Bomb R7 bild-tempo – Erstreview` (Claude Code, geplanter Lauf, ohne Implementierungskontext) · PR #424 ·
Base `3196aebb9b674c2ce1732bdb5a237965fd73f419` · Head `cca83f932454ad726f2372258c097f9e396d3f71` (Checkout geprüft:
`git rev-parse HEAD` = Head, `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Ja** für diesen Head. Die Standzeiten stimmen mit Disassembly, Probe und Aufnahmen überein, Core ist inhaltlich bitgleich, Bild und Ton
bleiben auf einer Zeitachse. Der PR verursacht keinen P0–P2. P2-1 bestand schon auf der Base und liegt außerhalb von #422: eigenes Issue
nötig. Ob der PR trotz dieses offenen P2 gemergt wird, entscheidet nach `zusammenarbeit.md` §6 Nr. 5 der Nutzer.

**Gegenbeispiele – bestätigt.** `ShotDurationTests` gegen die alte Regel: 9 von 10 rot, mit den Werten aus dem PR (4195, 2070, 2595, 1494,
3224 ms). Grün bleibt nur R 10.

**Tabelle nachgemessen** (eigene Auswertung der Palettenindizes, 14,3 ms je Bild; Probe: Zählskript aus dem Übergabekommentar):

| Bildart | Aufnahme, eigene Messung | Probe, eigene Messung | Remake |
|---|---|---:|---:|
| Laserladung | 1,63 s (`s5_122`, 0,813–2,440) | 1612 ms | 1600 ms |
| Explosion R 10 | 300 ms (`s5_106`) | 291 ms | 291 ms |
| Explosion R 15 | 457 ms (`s5_106`, 2,226–2,683) | 438 ms | 438 ms |
| Explosion R 30 | 970 und 985 ms (`s7_38`, `s7_46`) | 932–950 ms | 933 ms |
| Tod, größter Ringstoß | 357 ms (`s11_04`, 4,651–5,008) | – | 373 ms |
| Tod, 15 Ringe um den Panzer | 157 ms (`s11_04`, `s7_75`) | – | 136 ms |

**`PlaybackBench`, acht Schüsse – bestätigt:** Explosionston Mittel 43,5 → 43,0 ms, Abschusston −55,0 → −53,8 ms, Einzelwerte wie im PR.

**(1) Core bitgleich – bestätigt.** Eigene Probe in Kopien von Base und Head: 120 Runden, 2–5 Panzer, Waffen 0–17, alle sieben Todesbilder, Ton
an und aus, ES 8 und 0. Je Bild verglichen: Bildschirm, Hintergrundpuffer, Palette, RandSeed, dazu alle Tonbefehle. 382.228 Bilder,
beide Protokolle SHA-256 `770cda7f…`. Jede Meldestelle im Code gelesen: Bildart und Größe stimmen; die Zuordnung alt → neu ist in der
Probe vollständig (Größen 2, 10, 15, 30, 60; Ringe 0–60).

**(2) Bilder unter 1 ms.** Das Todesbild 6 ist mit `Delay(0)` im Original kaum, aber sichtbar: zwei Aufnahmebilder. Die Lücke von 157 ms besteht fast
ganz aus Krater, Erdrutsch und Namen, nicht aus den Farbläufen (Probe 15 ms). Dass sie im Remake wegfallen, ist vertretbar (P3-2). Beim
Ausblenden ist der Farbverlauf in beiden Programmen höchstens als einzelnes Bild zu sehen; es fehlt aber die schwarze Scheibe danach (P3-1).

**(3) Formel A155 – nachvollziehbar, keine Überanpassung.** Die Form folgt dem Code (Ellipsen je Radius 0..R, Rampe mit R + 1 Farben). Eigene
Zählung samt `Delay`: R 10, 15, 30 und 60 im freien Feld auf 0,2 % genau, Palettenschritt 0,365/0,518/0,965/1,864 ms gegen
0,37/0,52/0,97/1,87 ms. Am Feldrand rechnet das Original länger; dort liegt die Formel tiefer: R 30 1,8 %, R 60 bis 8,5 %, MIRV bis 13 %
(15 ms). Gegen die Aufnahmen fehlen bei R 15 und R 30 4–5 %, wie im PR genannt.

**(4) Bruchteile – kein Auseinanderlaufen.** 576 Wiedergaben, 182.343 Bilder, alle Waffen, längste 43,4 s: Bildzeit minus ausgegebene
`Delay` an jedem Bild zwischen 0 und 0,9999 ms. Verwirft man den Übertrag, werden zwei Tests rot.

**(5) Geänderte Erwartungen – begründet.** Die Toleranz von 1 ms folgt aus den ganzen Millisekunden der Tonbefehle; sie gilt je
Wiedergabe und verdeckt kein Anwachsen (siehe 4). 8 → 2 ms am letzten Ladebild ist `LS div 2`, das entfallene `D11` folgt aus der neuen Regel.

**(6) Kein Rückfall.** `PlaybackClockTests` (#411, #420) und `TurnSoundTests` (P2-1 aus `ton-uhr`) unverändert und grün;
`src/BombRedone.Audio` ohne Diff.

**Erwartet offen, bestätigt:** Windows-Messung (Sitzung 15); #418; Splitterflug im Todesbild 2 (126 Bilder = 1,9 s); R 60 ohne Aufnahme.

## 2. Befunde

**P2-1 (Vorbestand, nicht durch diesen PR) – Der CRI brennt im Remake 4- bis 9-mal so lange wie im Original.**
[Impact.Special.cs:123](https://github.com/kaaasi/bomb-redone/blob/cca83f932454ad726f2372258c097f9e396d3f71/src/BombRedone.Core/Shot/Impact.Special.cs#L123)
meldet je Schritt `Explosion` ohne Größe, das ergibt 15 ms. Das Original hat dort kein `Delay`, ein Schritt dauert rund 2–4 ms. Es ist
dieselbe Fehlerart wie beim Splitterflug, wird aber weder in der PR-Beschreibung noch in `ton.md` §12.7 genannt.
Beleg: gleicher Fall (Feld A, 45°, Kraft 262) in `ton.py` (Fälle 8–10, erster bis letzter Ton `O6:0D42`) und mit `Fire(w, 45, 262)` aus
`ShotDurationTests`:

| Waffe | Schritte | Original (Probe) | Remake |
|---|---:|---:|---:|
| 8 | 1601 | 2,7 s | 24,0 s |
| 9 | 467 | 1,3 s | 7,0 s |
| 10 | 729 | 3,0 s | 10,9 s |

In den Aufnahmen brennt der CRI 1,1–1,8 s (`s5_42`, `44`, `46`, `48`, Schwund des Geländeindex 2; andere Runden). Die Todesbilder 1, 3 und
4 laufen umgekehrt zu schnell: Probe 2,7, 2,2 und 1,9 s, Remake 0,60, 0,53 und 0,56 s. Vorschlag: ein gemeinsames Issue mit dem Splitterflug.

**P3-1 – Die Zeit fürs Löschen hängt am gelöschten Bild; das Bild davor fehlt.**
[PlayfieldShotScreen.cs:73–77](https://github.com/kaaasi/bomb-redone/blob/cca83f932454ad726f2372258c097f9e396d3f71/src/BombRedone.UI/Screens/PlayfieldShotScreen.cs#L73-L77).
Im Original bleibt das alte Bild stehen, während das Programm es löscht.
- Todesbilder 0 und 2: Nach dem Ausblenden steht eine schwarze Scheibe um den Panzer und schrumpft über 3–4 Bilder (43–57 ms; `s11_04` 7,177–7,220,
  `s7_75` 4,423–4,452). Im Remake steht dieses Bild 0,53 ms; bei 60 Hz und 200 Startlagen erschien es in 3 % der Fälle. Auf der Base stand
  es 8 ms.
- Laser: Der Strahl steht nach dem Ende schwarz im Gelände und verschwindet über rund 100 ms (`s5_122` 6,578–6,677). Im Remake steht das
  letzte Strahlbild höchstens 8,6 ms.

Die Gesamtdauer stimmt bis auf rund 40 ms (31 Ringpaare aus dem Hintergrund, `O5:08D1`). Vorschlag: Diese Zeit dem letzten Bild vor dem
Löschen geben, beim Laser zusätzlich das schwarze Strahlbild melden.

**P3-2 – Todesbild 6 bei `Delay(0)`: Der kurze Farbblitz fehlt.**
[PlayfieldShotScreen.cs:70](https://github.com/kaaasi/bomb-redone/blob/cca83f932454ad726f2372258c097f9e396d3f71/src/BombRedone.UI/Screens/PlayfieldShotScreen.cs#L70)
(Palettenschritt ohne Größe: 0 ms). In `s5_106` hat der Panzer bei 1,883 und 1,898 s die Zwischenfarben (44, 44, 0) und (146, 146, 0), davor
und danach Schwarz. Im Remake erschien bei 60 Hz in keiner von 200 Startlagen eines der 403 Bilder. Vorschlag: rund 0,04 ms je Schritt; die
Laserladung träfe damit eher noch besser (1620 statt 1600 ms, Probe 1612 ms).

**P3-3 – Testlücke: `Delay(0)` und fehlendes `Delay` werden nur in der Regel unterschieden, nicht in ihren beiden Nutzern.**
[FramePacedSoundOutput.cs:51](https://github.com/kaaasi/bomb-redone/blob/cca83f932454ad726f2372258c097f9e396d3f71/src/BombRedone.Desktop/FramePacedSoundOutput.cs#L51),
[PlayfieldRoundScreen.cs:259](https://github.com/kaaasi/bomb-redone/blob/cca83f932454ad726f2372258c097f9e396d3f71/src/BombRedone.UI/Screens/PlayfieldRoundScreen.cs#L259).
Beleg: Mutation „Summe 0 wird `null`“ in nur einer der beiden Klassen; alle 28 bzw. 22 ausgewählten Tests bleiben grün. Bei Todesbild 6
liefen Ton und Bild dann um 3,2 s auseinander. Der Code am Head ist richtig.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe) am Head, SDK 10.0.402, Ergebnis „bestanden“:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3481 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2891 | 0 | 278 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2891 | 590 | 0 |

**Mutationen** in einer Kopie (`ShotDurationTests`, `PlayfieldRoundScreenTests`; `FramePaced…`, `PlaybackClock…`, `PlaybackLoop…`):
- **Rot (7):** alte Regel, `Delay` nur als Untergrenze, ohne Rechenzeit, Übertrag verworfen, Löschen 2 → 1, Funken im Gelände 0,
  Krater ohne Größe.
- **Grün (5):** die beiden aus P3-3; Ring doppelt → einfach und Ring beim Abbau ohne Größe (innerhalb der Toleranz von 3 %);
  Löschen der Teilchenbilder 1 → 2 (kein Test). Die letzten drei sind ohne spürbare Folge.

**Probe des Originals:** Zählskript aus dem Übergabekommentar, 37 Fälle von `ton.py`. **CI** am Head: Build grün.

**Akzeptierte `[APPROX]`:** A155 (Rechenzeit bei `cycles=3000`, ohne Ton nicht unterschieden), A136 (Flug 15 ms je Bild).

**Annahmen, nicht geprüft:** Verhalten am Windows-Build und an echten Bildschirmen; die 60-Hz-Aussagen stammen aus einer Rechnung mit den
Standzeiten. Die Strahldauer in `s5_122` ist im PR erschlossen und wurde hier nicht nachgestellt.
