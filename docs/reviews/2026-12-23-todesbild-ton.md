# Erstreview Töne der Todesbilder und des Xplosive Dirt (PR #439)

- **PR:** #439 · **Base:** `4d4dfe8a3b7bd6ebfac9fa25412a45a4d53ceb02` · **Head:** `175da0a50124bd739055b7eea3b4b3c47fa0f3bc`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · 23.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; eigene Proben und Mutationen in getrennten Arbeitskopien

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Dauer, Tonhöhenverlauf und Pegel stimmen mit den sechs Aufnahmen überein. Außerhalb der fünf Bildarten ist am Head jedes Sample
gleich geblieben. Die zwei Befunde sind P3: eine Testlücke und eine Grenze, die schon auf der Base bestand.

## 2. Befunde

### P3-1: Kein Test für das Zurücksetzen des Lautsprechers nach einem `Delay`

[`SpeakerSynth.cs`, `case SoundCommandKind.Delay`](https://github.com/kaaasi/bomb-redone/blob/175da0a50124bd739055b7eea3b4b3c47fa0f3bc/src/BombRedone.Audio/SpeakerSynth.cs#L73-L74):
`_cone = _stepSum = 0` und `Array.Clear(_history)` verhindern, dass der Rest einer Tonfolge am Anfang der nächsten nachklingt. Der Code ist richtig, aber kein Test sichert ihn.

Beleg: beide Zeilen entfernt, Tests zu Ton und Wiedergabe in `Audio.Tests` (24) und `Desktop.Tests` (72): alle grün. Mit derselben Mutation weichen die Samples ab: im Todesbild 0
um bis zu 6387 (mehr als der volle Pegel von 6000, also ein lauter Knackser), in den Todesbildern 1 und 3 um bis zu 324 (so groß wie ein Knackser des Bilds).

### P3-2 (schon auf der Base): Nach 20 s Wiedergabe fehlt der Ton

[`SampleQueue.MaxQueuedMs`](https://github.com/kaaasi/bomb-redone/blob/175da0a50124bd739055b7eea3b4b3c47fa0f3bc/src/BombRedone.Desktop/SpeakerOutput.cs): Alle Töne einer Wiedergabe entstehen
auf einmal, ab 20 s wartender Töne kommt nichts mehr dazu. Die Grenze steht in `ton.md`. Nicht beschrieben ist, dass Schüsse mit mehreren Toten sie erreichen.

Beleg: 320 Runden mit sechs Spielern, 3599 Schüsse, Länge der Warteschlange nach dem Schuss: In 19 Fällen dauern die Bilder länger als 20 s (längster 27.830 ms), die Warteschlange endet
bei rund 20.000 ms. Im längsten Fall sind die letzten 7,8 s stumm. Alte und neue Ausgabe sind in allen 3599 Fällen gleich lang, der PR ändert daran nichts.

### Erwartet offen

- **Hörprobe unter Windows:** offen, hier nicht möglich (kein Tongerät).
- **Blitz stumm, CRI im Gelände zu hoch:** als eigenes Issue #440 angelegt, hier nicht erneut gemessen.
- **Xplosive Dirt:** im Referenz-Repo gibt es keine Aufnahme mit Ton. Die drei WAV des PR lagen mir nicht vor; mein Urteil stützt sich auf Disassembly und Probe (Punkt 2).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` auf dem Head, Ergebnis „bestanden“; CI-Lauf `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3568 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2973 | 0 | 281 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2973 | 595 | 0 |

**Gegenbeispiele**

- P3-1 aus `2026-12-23-cri-sirene.md`: Nuke auf den eigenen Panzer (90°, Kraft 50), RandSeed = 7919 · s. Gezählt sind Samples ungleich 0 in den Bildern mit Tönen je Stück:

| Fall | Töne | Zeit dieser Bilder | hörbar Base | hörbar Head |
|---|---:|---:|---:|---:|
| Todesbild 1, s = 17 | 6035 | 422 ms | **0 ms** | 240 ms (Knistern mit Lücken) |
| Todesbild 3, s = 20 | 4555 | 319 ms | **0 ms** | 176 ms (Knistern mit Lücken) |
| Todesbild 4, s = 13 | 8261 | 2644 ms | durchgehend, ein Ton je Ring | durchgehend, ein Ton je Korn |
| Xplosive Dirt (80°, Kraft 60), s = 1 bis 4 | 1914–3096 | 92–149 ms | **0 ms** | durchgehend |

- Verteilung abgeschaltet (Verhalten der Base): genau 14 Tests rot, wie im PR angegeben.
- `PlaybackBench` auf Base und Head (acht Schüsse, Rechenzeit 0 und 50 ms, Gerätetakt 1 und 1,003, Runden der sieben Computerarten): alle Zeiten gleich, Explosionston Mittel 43,0 ms,
  Abschusston −53,8 ms. Unterschiede nur in der Zahl hörbarer Samples und bei 2 von 44 Sirenen, hinter denen im Messfenster ein Todesbild folgt; die Sirene selbst ist gleich.

**(1) Aufnahmen**, eigene Flankenmessung (Sprung über 20) und Farben im Feld aus den Videobildern:

| Aufnahme | Zuordnung nach Farben | gemessen |
|---|---|---|
| `s7_46`, `s8_77` | Funken 201–214, keine 1–14: Todesbild 3 | 6 und 4 Wellen, 12–113 ms, RMS je Welle 91–114 |
| `s5_108`, `s5_111` | Teilchen 1–14, nach der Welle 0: Todesbild 1 | 14 und 16 Wellen, 12–148 ms, RMS meist 88–115 |
| `s7_59` | nur Gelände wächst: Todesbild 4 | 1,610 s, 2521 ms, 748 auf 4922 Hz |
| `s9_16` | nur Gelände wächst: Todesbild 4 | 2,698 s, 2169 ms, 652 auf 3725 Hz |

- Todesbild 4: In Fenstern von 50 ms weicht der Pegel bei gleicher Tonhöhe höchstens 1,2 % ab (93 Fenster, Mittel 0,2 %). Drei Läufe des Remakes steigen von 547–747 auf 4396–5424 Hz.
- Todesbilder 1 und 3, RMS ohne Gleichanteil: Aufnahmen 95–99, Remake 93–94. Die Bänder bis 8 kHz liegen höchstens 8 auseinander (absolut). Im Todesbild 1 hat die Aufnahme
  bei 8–12 kHz mehr Pegel (29 zu 12), wie in `ton.md` beschrieben. Oberhalb von 16 kHz ist das Remake leiser (11 zu 20–46), eine Folge des Tiefpasses.
- Die lauten Einzelknackser in `s5_111` (zwei der Wellen, RMS 217 und 296) sind bestätigt und bewusst nicht nachgebildet.

**(2) Xplosive Dirt ohne Aufnahme: trägt.** Eigenes Listing `O6:1383–1423`: je Korn `PutPixel`, Abfrage „Effect“, `Random(200) + 100 · Ring`, `Crt.Sound` (`O6:140B`); kein `Delay`,
`NoSound` erst nach der Schleife. Eigene Zählung der Befehle in der Probe (Fall 17, 2776 Körner): Median 151, Mittel 145 je Korn, zusammen 134,2 ms; im Remake 0,048 ms je Korn, also 133,2 ms.
Folge 101 bis 998 Hz, steigend. Dieselbe Zählung ergibt im Todesbild 4 0,32 ms je Korn; dort bestätigen Aufnahmen den Maßstab.

**(3) Alte gegen neue Ausgabe am Head**, gleiche Befehle aus Core, 320 eigene Runden (2–6 Spieler, alle Wände, Winde und Hintergründe, „Effect“, Flying und ES an und aus): 2861 Schüsse, jede Waffe
mindestens 135-mal, jedes Todesbild mindestens 104-mal, 16.078.113 Befehle, 320.631.130 Samples.

- Alle Wiedergaben gleich lang, 2261 samplegleich; in den übrigen 600 liegt **kein** abweichendes Sample außerhalb der fünf Bildarten. Alle 104 Schüsse mit Sirene eingeschlossen.
- Jede Tonfolge beginnt und endet höchstens 1,02 ms neben ihrem Bild, und ihre Zahl Töne ist die Größe des Bilds.

**(4) Rechenaufwand: kein Befund.** Er fällt ganz in das Update, in dem Core den Schuss rechnet, vor dem ersten Bild der Wiedergabe; danach setzt `PlaybackLoop` die Uhr zurück. Während der Wiedergabe braucht
kein Update mehr als 0,9 ms (99.401 Updates). Das Update beim Schuss dauert mit Erdfontäne im Median 20 statt 8 ms, höchstens 38 ms (Base: 41 ms). Längste Folge aus 1500 Schüssen (12.683 Töne, 4,1 s):
beim ersten Mal 49 ms, danach 23–26 ms. Dabei steht das letzte Bild des Zugs etwas länger, sichtbar höchstens am Farblauf des Hintergrunds.

**(5) Klang.** Ton von 3 kHz: Energie neben Grundton und ungeraden Obertönen −50 bis −51 dB bei 22.050 bis 96.000 Hz. Zufällige Tonfolgen gegen achtfache Abtastrate: bis 8 kHz höchstens 0,3 dB Unterschied,
darüber nur der Abfall des Tiefpasses. Spitze 6197 von 32.767, kein übersteuertes Sample. An den Rändern der Folgen springt der Pegel nicht stärker als in einer gewöhnlichen Rechteckwelle.

**(6) Ohne „Effect“, Gleichlauf** (eigenes Modell der Desktop-Schleife, 60 Hz, Abstand Ton zu Bild, Soll 55 ms):

| Fall | Abstand |
|---|---|
| Tastatur, Todesbilder und Xplosive Dirt | 50–57 ms |
| sieben Computerarten, 30 ms Rechenzeit | 50–59 ms |
| Gerätetakt ±0,5 % | 22–82 ms, innerhalb der vorhandenen Toleranz von 40 ms |
| Pause von 1 s in der ersten Folge; Hänger von 300 ms | spätere Folgen 53–58 ms |
| Hänger 60 ms | 43–54 ms |

Ohne „Effect“ kein hörbares Sample (45 Schüsse, dazu die Runden aus Punkt 3). Beenden mitten in der Folge und eine Ausgabe ohne Tongerät laufen ohne Fehler.

**(7) Bestehende Tests:** nur Ergänzungen, keine Zeile gelöscht, keine Erwartung geändert. Core und UI ohne Diff.

**Mutationen:** 12 weitere rot, darunter ohne 7-µs-Tor, 14 statt 7 µs, Splitter bzw. Körner weggelassen, Tonzeit nicht gemerkt, `NoSound` am Ende fehlt, Teiler sofort übernommen, Zähler steht in der Pause,
ohne Tiefpass, ohne Flanke. Grün blieben P3-1 und die 20-s-Grenze für Tonfolgen.

**Akzeptierte `[APPROX]`:** A161 (Klang nach DOSBox, nicht nach einem echten Lautsprecher), A162 (7 µs je Knackser: 21 Befehle zwischen den Aufrufen in der Probe, Höhe der Knackser in den Aufnahmen
meist 314–316). Die Zählung 74 Dateien und 142 Markerzeilen stimmt. **Annahme, nicht geprüft:** Klang und Gleichlauf am echten Windows-Gerät.
