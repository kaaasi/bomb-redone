# Erstreview Zieltempo (PR #451)

- **PR:** #451 · **Base:** `ae9eb6be57d9e3a09513794f901f953a9013c186` · **Head:** `65b781c999537f6c5374e98d1ac2f23c26e0ec2a`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · 24.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; eigene Proben und Mutationen in getrennten Arbeitskopien

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Das Zieltempo stimmt mit meiner eigenen Zeitprobe und meiner eigenen Messung der Aufnahmen überein, mit und ohne Ton, bei Tastatur, Maus und Computern.
Zugergebnisse, Zufall, Tonbefehle und Bilder sind bitgleich zur Base. Alle fünf Befunde sind P3: Randfälle, eine zu kleine Einzelzeit, eine Doku-Angabe und Testlücken.

## 2. Befunde

### P3-1: Ein Tastendruck zählt doppelt, wenn im selben Bild die vorige Taste losgelassen wird

[`PlayfieldTurnDriver.cs`, Zeile 102](https://github.com/kaaasi/bomb-redone/blob/65b781c999537f6c5374e98d1ac2f23c26e0ec2a/src/BombRedone.UI/Screens/PlayfieldTurnDriver.cs#L102): Wartet der Zug auf das
Loslassen von Tab, I, H, V oder einem Pfeil mit Alt, und wird im Bild des Loslassens eine andere Taste gedrückt, sieht Core sie sofort (`Sample`). Der Druck bleibt aber in `_presses` und gilt bei der nächsten
Abfrage noch einmal. Mit `Rig` aus `PlayfieldTurnTempoTests`:

```csharp
var rig = new Rig(new TurnSettings(true, 20)); rig.Tank.Aim(45, 300);
for (var i = 0; i < 10; i++) rig.Frame();
rig.Held[Scancode.H] = true; for (var i = 0; i < 6; i++) rig.Frame();
rig.Held[Scancode.H] = false; rig.Held[Scancode.PageUp] = true; rig.Frame();
rig.Held[Scancode.PageUp] = false; for (var i = 0; i < 30; i++) rig.Frame();
Assert.Equal(400, rig.Tank.Power);   // Head: 500, mit Tab statt H ebenso
```

Mit einem Bild Abstand ist das Ergebnis richtig (400). Die Base ist in beiden Fällen schlechter (700 bzw. 300, also Druck verloren), daher keine Verschlechterung in diesem Ablauf. Mit `_presses.Clear();` direkt nach
`_release = null;` wird die Probe grün, und alle `PlayfieldTurn*`-Tests bleiben grün.

### P3-2: Richtungswechsel: 2,1 ms gelten nur bei senkrechtem Rohr

[`TurnTiming.cs`, Zeile 24](https://github.com/kaaasi/bomb-redone/blob/65b781c999537f6c5374e98d1ac2f23c26e0ec2a/src/BombRedone.UI/Screens/TurnTiming.cs#L24) und `zug.md` §9 (Zeile „I, Richtungswechsel“, 3,0 ms).
Eigene Probe über `zug.py`, Fall A, Schritte `I;I;I;Space`, Rechenzeit vor dem ersten Ton:

| Winkel | 0 | 5 | 20 | 45 | 60 | 75 | 90 |
|---|---:|---:|---:|---:|---:|---:|---:|
| ms | 1,48 | 3,44 | 3,40 | 3,29 | 3,42 | 3,43 | 2,18 |

Üblich sind also 3,3–3,4 ms, der ganze Befehl dauert bei 75° 4,25 statt 3,0 ms. Panzer 1 bis 4 in Fall B geben bei 45° denselben Wert. Kaum spürbar, weil I nicht wiederholt. Vorschlag: 3,4 wie `Barrel`, Tabelle berichtigen.

### P3-3: Angabe zur Zählweise der Probe stimmt nicht

`zug.md` §9 (Zeile 233) sagt „je Wiederholung einer `REP`-Folge einer“. `feld_cpu.py` zählt in `step` (Zeile 319) die ganze Folge als **einen** Befehl, `zt.py` rechnet nichts dazu. DOSBox zieht je Wiederholung einen Takt ab.
Richtig gezählt sind es 5,25 statt 5,21 ms je Grad und 2,64 statt 2,56 ms je Krafteinheit, je Schritt mit Ton also höchstens 0,4 % mehr. Die Werte in `TurnTiming` können bleiben, der Satz gehört berichtigt.

### P3-4: Ab etwa TS 85 geht je Schritt Zeit verloren (Bestand)

[`PlayfieldTurnDriver.cs`, Zeile 79](https://github.com/kaaasi/bomb-redone/blob/65b781c999537f6c5374e98d1ac2f23c26e0ec2a/src/BombRedone.UI/Screens/PlayfieldTurnDriver.cs#L79): Das Zeitguthaben ist auf `max(100, _delayMs)` begrenzt,
bei längeren Wartezeiten verfällt der Rest des Bilds. Winkel ohne Ton bei 60 Hz: TS 101 117,8 statt 106,2 ms (+11 %), TS 200 223,6 statt 205,2 (+9 %). Die Base hat bei TS 101 und 200 dieselben Werte. Bei TS 0 bis 50 tritt es im gleichmäßigen
Bildtakt nicht auf. Vorschlag: die Grenze um ein Bild anheben oder als bekannte Abweichung vermerken; der Standard ist TS 8.

### P3-5: Testlücken

Diese Mutationen bleiben in den Zug-, Ton-, `SampleQueue`- und Rundentests aller drei Projekte (Core, UI, Desktop) grün: `Flip`, `Arrow`, `Weapon`, `PollMouse`, `PollComputer` je auf 0 (bei den beiden letzten ist die Toleranz größer als der Wert); `_budgetMs = 0` beim Warten aufs Loslassen entfernt;
`_budgetMs = 0` in `Start` entfernt; `_blocked.ExceptWith(press.Keys)` entfernt. Ein Test für das Guthaben beim Loslassen lohnt sich, die Doku nennt es ausdrücklich (`zug.md` §9).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, Commit `65b781c999537f6c5374e98d1ac2f23c26e0ec2a`, SDK 10.0.402): **bestanden**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3633 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3029 | 0 | 285 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3029 | 604 | 0 |

**Schrittdauer** (TS 8, ms). Aufnahmen: Beginn eines Tons bis zum Beginn des nächsten, eigenes Skript. Probe: Befehle je Schritt / 3000, `REP` je Wiederholung, 2 Takte je Portzugriff.

| | Aufnahme | eigene Probe | Base | Head, 60 Hz |
|---|---:|---:|---:|---:|
| Winkel mit Ton | 23,0–23,8, Mittel 23,5 (`s7_01`, 5 Paare) | 23,3 | 18,0 | 23,2 |
| Kraft mit Ton | 20,8–21,2, Mittel 20,9 (`s7_01`, 3 Paare) | 20,7 | 18,0 | 20,6 |
| Winkel / Kraft ohne Ton | keine | 13,3 / 10,6 | 8,3 / 8,0 | 13,3 / 10,6 |
| Computer mit Ton, Winkel | 15,3 (`s7_113`: 55 und 45 Töne; `s9_11`: 76) | nicht nachgerechnet | 10,0 (Test) | im Test ± 1 Bild um 15,36 |
| Computer mit Ton, Kraft | 12,6–13,0 (`s7_113`, `s9_11`, `s9_18`) | nicht nachgerechnet | – | – |

1. **Rechenzeit:** Winkel über 60 Grad, Kraft über 90 Einheiten, zwei Panzer. Die Zeiten hängen wie im Code an Rohr und Ziffern (eine Ziffer rund 0,77 ms), nicht an einem einzelnen Wert; Ausnahme P3-2.
2. **Rundung:** 660 Kombinationen (30 bis 1000 Hz, zufällige Bildlängen, Hänger von 300 und 99 ms; TS 0 bis 255; Winkel, Kraft, Maus; mit und ohne Ton). Bei 60 und 120 Hz und TS 8 höchstens 0,3 % Abweichung,
   Winkel bei TS 50 höchstens 0,8 %. Hänger werden wie bisher auf 100 ms gekürzt. Darüber P3-4.
3. **Kurze Drücke:** Druck von einem Bild, neun Tasten, 60/120/144 Hz, TS 0/8/20/101, je 24 Zeitpunkte: kein Druck geht verloren (Base bei TS 101 mit Pfeilen und Bildtasten 19 bis 21 von 24). Doppelt gezählt wird nur im Ablauf P3-1 oder wenn der Druck
   länger dauert als der Schritt, wie im Original. Tab, Umschalt + Tab und I wirken immer genau einmal. Mausklicks auf Winkel, Kraft ± 1 und ± 100, Richtung und Waffe: einmal, ohne Ton bei 60 Hz zweimal (16,7 ms Klick, 13,4 ms Schritt); Base bis 13-mal.
4. **Bitgleich zur Base:** 162 Runden, 2907 Züge, 476 193 Bilder (alle sieben Computerarten, Tastatur mit festem Ablauf, gemischt; 2, 4, 8 Spieler; mit und ohne Ton; mit allen Waffen). `RandSeed`, Panzersätze, Tonbefehle
   (ohne `Delay(8)` der Abfragen), alle Wiedergabebilder samt Palette und Standzeit und der Bildschirm am Zugende: Protokolle ohne Unterschied (`cmp`).
5. **Wiedergabe:** eigener Lauf mit `PlaybackBench`, 32 Schüsse (Hänger, Rechenzeit 0 und 50 ms, Gerätetakt 1 und 0,999): alle Werte vorher und nachher gleich. Der Zugton der Computer klingt aus: höchstens 184 Samples (4 ms)
   gekürzt, Base 211; Wartezeit auf den letzten Ton höchstens 16,7 statt 66,7 ms.
6. **Neue Tests gegen die Base:** `PlayfieldTurnTempoTests` 17 von 18 rot, `TurnSoundTests` (neu) 4 von 4 rot. `TurnWorkTests` lässt sich dort nicht übersetzen (`TurnWork` fehlt); ohne `Compute(Barrel)` 3 von 11 rot.
   Auch rot: `Barrel` 3,0 statt 3,4; Ziffern fest; `Pause` weg; Guthaben beim Abfragen; Druck nicht gemerkt; `_presses.Clear()` beim Warten weg.
7. **#446 P3-3:** `Full ? TimeSpan.Zero : time` durch `time` in `SampleQueue.Add(tones, …)`: 2 Tests rot. P3-1 und P3-2 aus #446 sind im Text berichtigt.
8. **Geänderte Erwartungen:** `PlayfieldTurnScreenTests` (11–13 statt 15–21 Schritte, 7–8 statt 8–11) folgt aus 160 ms / 13,2 bzw. 21,2 ms; die Base liefert 20 und 10. Haltedauer in `SteerAndFire` (26 statt 20 Bilder) gleicht die längeren
   Schritte aus. Beides begründet. `src/BombRedone.Audio`: kein Diff.

**Akzeptierte `[APPROX]`:** A166 (Computer im Tempo des Originals), A167 (kurzer Druck bekommt die nächste Abfrage), A168 (feste Zeiten bei 3000 Takten je ms, mit P3-2).

**Annahmen und erwartet offen:** Probe unter Windows durch den Nutzer; Tempo der Tastatur ohne Ton nur aus der Zeitprobe; Planungszeit der Computer vor dem ersten Befehl (A121). `s10_13` (Computer ohne Ton, 5,45 ms) habe ich nicht
selbst nachgemessen. Die Übergabe nennt keine offene Frage an den Nutzer.
