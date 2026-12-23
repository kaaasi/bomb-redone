# Erstreview restliche Töne (PR #443)

- **PR:** #443 · **Base:** `4b1349461ed759d6c0ed4f68b2b0bcb335beec7c` · **Head:** `b60fcbe9fe2591a850ee8f2093a9af220a8cdb62`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · 23.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; eigene Proben und Mutationen in getrennten Arbeitskopien

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Blitz, CRI, MIRV, hohe Töne und die Ringe ab Radius 30 stimmen in meiner eigenen Messung mit den Aufnahmen überein. Bilder, Zufall und Tonbefehle
sind bitgleich. Außerhalb der genannten Töne weicht kein Sample ab, sobald der Zähler des PIT auf beiden Seiten gleich beginnt. Die drei Befunde sind P3 und betreffen Doku und Testabdeckung.

## 2. Befunde

### P3-1: Streuung der Ringe R 30 in der Tabelle nicht nachvollziehbar

[`ton.md`, Zeile 926](https://github.com/kaaasi/bomb-redone/blob/b60fcbe9fe2591a850ee8f2093a9af220a8cdb62/docs/analyse/ton.md?plain=1#L926) nennt „26–29 % / 31 %“. Über 121 Explosionen des Remakes messe ich
13–24 % (Median 20 %). Die Aufnahmen haben bei gleichem Schnitt (1 ms am Anfang und Ende weggelassen) 24 % (`s7_38`) und 22 % (`s7_46`). Nimmt man den ersten Farbschritt mit, steigt der Wert auf 16–49 %;
wahrscheinlich ist so die 31 entstanden. Das Urteil „behoben“ bleibt richtig, die beiden Seiten liegen sogar näher beieinander als angegeben.

### P3-2: Grenze 120 s: Speicher und Begründung

[`SampleQueue.MaxPlaybackMs`](https://github.com/kaaasi/bomb-redone/blob/b60fcbe9fe2591a850ee8f2093a9af220a8cdb62/src/BombRedone.Desktop/SpeakerOutput.cs#L199-L204):

- Belegt werden 16,8 MB statt 10,6 MB, weil die Liste ihre Kapazität verdoppelt (`GC.GetTotalMemory` bei 119 s Ton). Unkritisch, nur die Angabe stimmt nicht.
- Die Begründung zählt Tote und Schuss, aber nicht die Blitze: `RoundPlay.DeathLoop` wiederholt sie, solange `Pass > Random(100)`. Mit erzwungenem `Pass = 95` dauerte eine Wiedergabe 74,8 s
  (74 Blitzfolgen). Die Grenze reicht auch dafür; über 120 s wäre der Rest stumm, danach läuft der Ton normal weiter (Punkt 5).

### P3-3: Kein Test für die Grenze bei Tonfolgen

[`SampleQueue.Add(tones, …)`](https://github.com/kaaasi/bomb-redone/blob/b60fcbe9fe2591a850ee8f2093a9af220a8cdb62/src/BombRedone.Desktop/SpeakerOutput.cs#L240): `Full ? TimeSpan.Zero : time` durch `time` ersetzt, alle
betroffenen Tests bleiben grün (Audio 33, Core 4, Desktop 77). Der Code ist richtig. Die Lücke bestand schon im Review #441 („Grün blieben …“).

### Erwartet offen (bestätigt)

- **Hörprobe unter Windows:** hier nicht möglich (kein Tongerät).
- **Zieltempo:** `s7_01` hat je Schritt 23–24 ms (Winkel) und 21 ms (Kraft), auf ganze Millisekunden gemessen. Im Remake 18 ms laut PR; eigenes Issue, R7-D12 des Nutzers.
- **Fehlende Aufnahmen** laut `ton.md` §12.13 „Offen“; **Zeitprobe-Skript** nicht im Repo.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` auf dem Head, Ergebnis „bestanden“; CI-Lauf `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3598 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2994 | 0 | 285 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2994 | 604 | 0 |

**Gegenbeispiele**

- **P3-1 aus #441:** beide Zeilen entfernt: 4 Fälle rot; auch jede Zeile einzeln: 4 rot.
- **P3-2 aus #441:** 911 Schüsse durch die echte `SampleQueue`, davon 41 über 20 s (längster 74,0 s, mit erzwungenen Blitzen). Base: alle 41 abgeschnitten, bis zu 54,0 s fehlen. Head: keiner.
- **Verhalten der Base** (alle Änderungen per Mutation abgeschaltet): genau 3 Fälle in `SpeakerSynthTests`, 12 in `PictureToneTests` und der Test über 27,8 s rot, wie im PR angegeben.
- **`PlaybackBench`:** acht Schüsse mal vier Kombinationen (Rechenzeit, Gerätetakt), Runden der sieben Computerarten mit 0 und 30 ms Rechenzeit: 386 Zeilen, alle Zeiten gleich.
  Explosionston Mittel 43,0 ms, Abschusston −53,8 ms.

**(1) Aufnahmen**, eigene Flankenmessung (Sprung über 20), Remake von 6000 auf 5000 umgerechnet:

| Ton | Aufnahme | Base | Head |
|---|---|---|---|
| Blitz | `s5_100`: sechsmal 8,1–8,6 ms, 906–1029 Hz, RMS 4603–4761; `s7_119`: 8,4 ms | stumm (13.511 Blitze) | 8,1 ms, Median 867 Hz, RMS 4770 |
| CRI im Gelände | `s16_04`, `s5_42`, `s5_44`, `s5_46`, `s5_48`: 145–160 Hz, RMS 4938–4963, Band 8 kHz 204–218 | Median 328 Hz, Band 8 kHz 574 | Median 147 Hz, RMS 4959, Band 8 kHz 202 |
| MIRV, mehrere Teile | `s7_04` ab 5,19 s: Streuung 28 %, davor (ein Geschoss) 9 % | ein Ton je Bild | Streuung 8–40 %, Median 15 % |
| Todesbild 5 | `s7_32`: 1626 ms; 4600 Hz 3706, 7974 Hz 2437, 9657 Hz 1957 | 5000 | 4500 Hz 3737, 8500 Hz 2257, 10.000 Hz 1872 |
| Sonic Blaster | `s5_63`: 1617 ms, RMS 3988, Band 8/16 kHz 344/193 | RMS 5000, 1249/1680 | RMS 3973, 341/204 |

**(2) Explosionsringe ab Radius 30: Änderung trägt.**

- `s7_38` und `s7_46` zeigen in den ersten 56 ms eine Folge verschiedener Halbwellen von rund 0,5 bis 1 ms, keinen stehenden Ton. Am Anfang wechselt die Tonhöhe nach ein bis zwei Halbwellen, am Ende nach fünf bis sechs.
- Eigene Zeitprobe des Originalcodes (Fall 3 und 4 aus `ton.py`, Befehle je Aufruf gezählt): `O6:0305` gibt bei R 30 31 Töne in 55,9 ms, bei R 60 61 Töne in 268,1 ms aus, jeweils 500–986 Hz.
  Es ist dieselbe Schleife, nur mit anderem Radius. Für R 60 ist die Änderung daher auch ohne Aufnahme vertretbar.
- Ein Ring dauert in der Probe 0,26 ms am Anfang und 4,8 ms (R 30) bzw. 9,0 ms (R 60) am Ende. Das Remake wächst flacher (0,3 bis 3 ms bzw. 5,7 ms), `[APPROX]` A165.
- **Beginn mit dem Bild:** 111 große Explosionen, erstes lautes Sample −0,8 bis +0,3 ms neben dem Bild (Base −1,0 bis 0,0). Der Abstand im `PlaybackBench` ist unverändert.
- **Explosionen bis Radius 15 und Abschuss:** kein abweichendes Sample.
- Hörbar ändert sich der Anfang der Explosion bei Waffe 3 und 4: rau statt eines Tons. Diese Stelle gehört in die Hörprobe.

**(3) und (4) Base gegen Head**, zwei eigene Läufe mit je 220 Runden (2–6 Spieler, alle Waffen, Wände und Winde, „Effect“, Flying und ES an und aus; Lauf 2 mit erzwungenen Blitzen):

| | Lauf 1 | Lauf 2 |
|---|---:|---:|
| Schüsse / Bilder | 2108 / 553.566 | 1578 / 652.461 |
| Tonbefehle / Samples | 11.107.450 / 213.953.434 | 13.933.378 / 311.519.741 |
| Bildschirm, Hintergrund, `RandSeed`, Energien, Tonbefehle, Länge | gleich | gleich |
| samplegleich | 1224 | 802 |
| samplegleich, Zähler beginnt nach jeder Pause neu | 1316 | 865 |
| abweichende Samples außerhalb der genannten Töne und der Folgen aus #439 | 0 | 0 |
| dasselbe mit neu beginnendem Zähler, auch in den Folgen aus #439 | 0 | 0 |

- Die Behauptung zum PIT-Zähler ist damit belegt. **Kein hörbarer Unterschied:** In den späteren Folgen weicht der mittlere Pegel höchstens 0,3 % ab, die Zahl der Nulldurchgänge höchstens 0,7 %.
- In Core ändert sich nur `ShotFrame.Size` beim Flugbild der MIRV (3164 und 2389 Bilder); außer dem Ton wertet niemand diese Zahl beim Flug aus.

**(5) Lange Wiedergaben**, `SampleQueue` mit Geräte-Modell, Ton alle 250 ms:

| Länge | Rechenzeit | `Pump` Mittel / Maximum | letzter Ton |
|---|---:|---:|---|
| 28 s | 5 ms | 0,10 / 0,4 ms | mit seinem Bild |
| 60 s | 15 ms | 0,31 / 3,1 ms | mit seinem Bild |
| 119 s | 29 ms | 0,72 / 5,0 ms | mit seinem Bild |
| 150 s | 24 ms | 0,61 / 3,3 ms | bis 120 s, danach still |

- Ein Hänger von 1 s in der Wiedergabe verschiebt nichts (Abweichung 0,01 ms), `Pump` braucht dann höchstens 8,2 ms. Nach jeder Länge kommt der nächste Zugton nach 55 ms wie auf der Base.
- **Pause und Beenden** (gelesen): Solange das Spiel steht, wird nichts ausgegeben (`PlaybackLoop.Picture`). Verlassen lässt sich eine Wiedergabe nur mit Strg+Q, das Programm endet dann; ein langer Rest klingt also nicht nach.

**(6) Klang und Aufwand**

- Energie neben Grundton und ungeraden Obertönen: bei 2600–15.000 Hz −63 bis −75 dB, auf der Base −6 bis −13 dB. Bis 2501 Hz unverändert.
- 400 kurze Töne abwechselnd unter und über der Grenze: Spitze 5104 bei Amplitude 5000, kein Sprung über den einer Rechteckwelle hinaus. Spitze in allen Runden 6218 von 32.767.
- Rechenzeit je Wiedergabe: Median 1,05 statt 0,69 ms, Maximum 58 statt 33 ms, vor dem ersten Bild.

**(7) Tabelle „alle Töne“:** nachgemessen und bestätigt: Abschuss (`s5_100`: 100,5 ms, RMS 4683), Flugton (`s7_04`: RMS 4882), Sonic Blaster, Todesbild 5 (Dauer), CRI, Blitz, Zug Winkel und Kraft (`s7_01`: 9,9 und 10,1 ms),
Ringe R 60 und Laser-Tonleiter `O4:371E` (Probe: 100 Töne, 14,3 ms). Abweichung nur in P3-1. Die Zählung 74 Dateien und 145 Markerzeilen stimmt.

**Bestehende Tests:** eine Erwartung geändert, begründet: Mit der alten Prüfung scheitert ein Fall der Todesbilder 1 und 3, weil die nächste Welle 6,1 ms nach dem Ende der vorigen beginnt (4289,25 nach 4283,13 ms).

**Mutationen:** 26, davon 22 rot. Grün blieben P3-3 und drei ohne hörbare Folge: erster Ring ohne eigenen Ton, `Size` statt `Size / 2` beim CRI, `_cycles` nach hohen Tönen nicht zurückgesetzt.

**Akzeptierte `[APPROX]`:** A163 (Klang über 2500 Hz nach DOSBox), A164 (52 µs je Zeile des Blitzes; Probe 50 µs ohne Portzugriffe), A165 (Dauer je Ring). **Annahme, nicht geprüft:** Klang am echten Windows-Gerät.
