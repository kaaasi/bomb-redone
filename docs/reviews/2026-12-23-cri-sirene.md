# Erstreview CRI-Sirene (PR #436)

- **PR:** #436 · **Base:** `754da9c2925af80288fc227fa0d46773deaf056a` · **Head:** `a97eb6f6dceb0f3c8a361ac0533c994d14dce513`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · 23.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; eigene Proben in getrennten Arbeitskopien von Base und Head

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Dauer, Verlauf und Pegel der Sirene stimmen mit allen vier Aufnahmen überein. Bild und Ton bleiben zusammen, und außerhalb der
Sirene ändert sich nichts. Der einzige Befund ist P3 und betrifft nur die Dokumentation und Issue #437.

## 2. Befunde

### P3-1: Todesbild 4 ist im Remake nicht stumm

[`docs/analyse/ton.md` §12.10](https://github.com/kaaasi/bomb-redone/blob/a97eb6f6dceb0f3c8a361ac0533c994d14dce513/docs/analyse/ton.md) („Weitere Töne ohne
Dauer“), die PR-Beschreibung und Issue #437 nennen Todesbild 4 „stumm“ mit 5983 von 5983 Tönen ohne Samples. Das trifft nicht zu.

`DeathExplosion.Fountain` meldet nach jedem Ring das Bild `Fountain`, ohne vorher `NoSound` auszugeben. Der letzte Ton des Rings klingt deshalb, solange das Bild
steht. Das folgt auch aus der Regel, die über der Tabelle steht.

Beleg: Probe über ganze Runden (`RoundPlay` → `FramePacedSoundOutput` → `SpeakerSynth`): Nuke auf den eigenen Panzer (90°, Kraft 50), RandSeed = 7919 · s,
gezählt vom ersten Bild nach `DeathStart` bis zum Ende. Base und Head liefern dasselbe:

| Todesbild | s | Töne | Dauer | davon hörbar | Bilder |
|---|---:|---:|---:|---:|---|
| 1 | 17 | 6035 | 2023 ms | **0 ms** | 5 `Wave`, 20 `Particles` |
| 3 | 20 | 4555 | 1622 ms | **0 ms** | 5 `Wave`, 20 `Particles` |
| 4 | 13 | 8261 | 2644 ms | **2644 ms** | 40 `Fountain`; erste Tonhöhen 684, 853, 1008, 1016 Hz |
| 4 | 18 | 9488 | 3037 ms | **3037 ms** | 43 `Fountain`; erste Tonhöhen 471, 429, 843, 996 Hz |

Folge: Todesbild 4 gehört in die Gruppe „je Bild klingt der letzte Ton“, wie Todesbilder 0 und 2. In #437 bleiben Todesbilder 1 und 3 sowie Xplosive Dirt als stumme
Fälle. Ob der eine Ton je Ring dem Original genügt, ist eine andere Frage als „stumm“. Am Code dieses PR ist nichts zu ändern.

### Erwartet offen

- **Hörprobe unter Windows:** offen, hier nicht möglich (kein Tongerät).
- **Todesbilder 1 und 3, Xplosive Dirt:** bestätigt. Bei Xplosive Dirt (Waffe 17, 80°, Kraft 60) sind von 50.318 Samples nur die 4410 des Abschusstons nicht still.
  **Todesbild 4: nicht bestätigt**, siehe P3-1.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` auf dem Head, Ergebnis „bestanden“:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3544 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2953 | 0 | 279 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2953 | 591 | 0 |

**Gegenbeispiele**

- CRI auf den eigenen Panzer (90°, Kraft 50), eigenes Modell der Desktop-Schleife: Base nur Abschusston, Wiedergabe 435 ms. Head Abschusston und Sirene, 952 ms.
- Neue Tests gegen den Code der Base (fehlende Schnittstellen nur als leere Stümpfe ergänzt): `SirenTests` 4 rot, `FramePacedSoundOutputTests` 1, `SpeakerSynthTests`
  9, `ShotDurationTests` 4. Der Test zu #433 ist dort grün, weil er vorhandenes Verhalten sichert.
- #433-Mutation „immer `Wipe`“: genau `The_sky_is_empty_while_the_screen_is_searched` rot.
- `PlaybackBench`, acht Schüsse aus `PlaybackClockTests`, Rechenzeit 0 und 50 ms, Gerätetakt 1 und 1,003, dazu Runden aller sieben Computerarten: 213 Ausgabezeilen
  Base gegen Head gleich. Mittel ohne Rechenzeit: Explosionston 43,0 ms, Abschusston −53,8 ms.

**(1) Dauer.** Eigene Flankenmessung (Sprung von Sample zu Sample über 5, 20 und 60; die Schwelle ändert höchstens 0,2 ms):

| Aufnahme | Beginn | Ende | Dauer | still |
|---|---:|---:|---:|---:|
| `s16_01` | 2232,7 ms | 2754,8 ms | 522,1 ms | 149,5 ms |
| `s16_02` | 2250,8 ms | 2772,7 ms | 521,9 ms | 149,5 ms |
| `s16_03` | 2245,8 ms | 2768,0 ms | 522,2 ms | 149,5 ms |
| `s16_05` | 2462,2 ms | 2984,3 ms | 522,1 ms | 149,5 ms |

522 und 149,5 ms sind richtig. Die 529 und 142 ms aus #418 enthalten Fensterränder. In `s16_01` steht das Spielfeld von 2254 bis 2768 ms (36 Videobilder), nur Sterne
und ihre Farben laufen.

**(2) Verlauf und Pegel.** 18 Fenster von 10 ms mit Ton, mit FFT statt der Nulldurchgänge des Tests: Neben den Rändern der Stille weicht der Pegel höchstens 1,3 % von jeder der
vier Aufnahmen ab, die Tonhöhe höchstens 215 Hz (die Aufnahmen untereinander bis 330 Hz). An den Rändern hat die Aufnahme einen Gleichspannungssprung von DOSBox. Energie
neben Grundton und ungeraden Obertönen: Remake −48,7 dB, Aufnahmen −32 dB, einfache Rechteckwelle −9,1 dB. `SpeakerSynth` mit 22.050, 32.000, 48.000 und 96.000 Hz: immer
522,0 ms, −47 bis −53 dB, also keine Spiegelfrequenzen. Das Spiel selbst rechnet fest mit 44.100 Hz; die Umrechnung auf das Gerät (OpenAL) war hier nicht prüfbar.

**(3) Ohne „Effect“.** Weder Ton noch Bild `Siren` noch Wartezeit (Desktop-Modell: 0 Samples, 335 ms wie auf der Base). Mutation „Bild auch ohne Effect“: 4 Tests rot.

**(4) Übrige Töne und Bilder.** Eigene Probe über 300 Runden (2–6 Spieler, alle Wände und Winde, Hintergründe 0–8, Ton an und aus, Flying an und aus), jede der 18 Waffen
mindestens 182-mal, 355 Sirenen, 891 Tode, 1.405.248 Bilder, 31.719.054 Tonbefehle:

- Bildschirm, Hintergrundpuffer, Palette, RandSeed, Energie, Lage und Punkte der Panzer sowie alle Tonbefehle aus Core sind gleich.
- Alle 4603 Wiedergaben ohne Sirene sind samplegleich und gleich lang, alle 355 mit Sirene genau 522,0 ms länger.
- Die Befehle an die Tonausgabe sind auch in Wiedergaben mit Sirene gleich, bis auf drei: Folgt direkt ein Blitz, liegt seine Wartezeit von 43 ms jetzt hinter der Sirene
  statt vor den dort stummen Tönen. Das ist die richtige Reihenfolge und kein Befund.

**(5) Gleichlauf.** Eigenes Modell (60 Hz, Gerät spielt Puffer in Echtzeit), Abstand der beiden Einsätze der Sirene zu ihrem Bild, Soll 55 ms:

| Fall | Abstand |
|---|---|
| vier Treffer hintereinander, Tastatur | 51–54 ms |
| Gerätetakt ±0,5 % | 47–58 ms |
| fünf Computerarten, 42 Sirenen, 30 ms Rechenzeit; gezeigte Schüsse | 50–55 ms |
| Pause von 1 s in der Sirene | 52–64 ms, danach 55 ms; kein Sample verloren |
| Hänger 60 ms | 41–51 ms, innerhalb der vorhandenen Toleranz von 40 ms |
| Hänger 300 ms | danach 55 ms; Samples übersprungener Bilder entfallen wie bisher |

Der Ton weicht an keinem Bild mehr als 1,02 ms von der Zeitachse der Bilder ab, auf der Base ebenso. Beenden in der Sirene und eine Ausgabe ohne Tongerät laufen ohne
Fehler. Ein Schuss mit zwei Sirenen kam in 300 Runden nicht vor.

**(6) Aufwand.** Ganzer Weg Ausgabe → Warteschlange: 9,0 ms beim ersten Mal, dann 5,9–6,6 ms, 128–130 KB. Das liegt unter einem Bild (16,7 ms).

**(7) Bestehende Tests.** Keine Erwartung ist geändert. Gelöscht oder ersetzt sind nur vier Zeilen in Hilfsmethoden (neue Parameter, `FrameSpy`).

**Weitere Mutationen, alle rot:** 529 statt 522 ms; ohne Bandgrenze; Flanke 0; Tonzeit nicht abgezogen; Tonzeit nicht zurückgesetzt; Sirene wie bisher gesammelt;
Phase nicht weitergeführt (nur mit Aufnahme); Restzeit verworfen.

**Fundstelle.** `BOMB.OVR` 0x19824: `80 3E B3 E8 00 74 37` (Abfrage „Effect“, Sprung über alles), dann 1000 bis 30000 aufwärts, 30000 bis 1000 abwärts mit je einem `Crt.Sound`
ohne `Delay`, danach `NoSound`. Das entspricht `O6:08F8–0931` und dem Code.

**Akzeptierte `[APPROX]`:** A155 (Standzeit 522 ms, gemessen), A159 (Flanke 70 µs, an den Pegel der DOSBox-Aufnahme angepasst, kein echter Lautsprecher), A160 (alle Töne
gleich lang; Verlauf bestätigt). Zählung 74 Dateien und 140 Markerzeilen stimmt. **Annahme, nicht geprüft:** Klang und Gleichlauf am echten Windows-Gerät.

CI auf dem Head: `build` grün (`publish` übersprungen).
