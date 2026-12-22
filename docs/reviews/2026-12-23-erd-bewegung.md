# Review: erd-bewegung (#431) – Erstreview

Sitzung: `Bomb R7 erd-bewegung – Erstreview` (Claude Code, geplanter Lauf, ohne Implementierungskontext) · PR #431 ·
Base `fad4e39eba7bd70c61ad0d22ea5209fb27f32cf6` · Head `0d986ae793d9c9e532535fddbd2ed316894f06aa` (Checkout geprüft:
`git rev-parse HEAD` = Head, `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Ja** für diesen Head. Erdrutsch, Erdkugeln und die leere Pause laufen in Reihenfolge, Inhalt und Dauer wie im Originalcode, auch auf Feldern,
die der PR nicht prüft. Alles bisher Gemeldete ist bitgleich zur Base. Kein P0–P2; zwei P3.

**Gegenbeispiele – alle behoben**

| Fall | Ergebnis am Head |
|---|---|
| #428 Erdrutsch nach CRI 8/D (Runde von `s5_44`) | 4463 ms, 269 Bilder; Aufnahme 4452 ms |
| #428 Erdkugeln, Waffen 13–16 | wachsen Kreis für Kreis, Bilder gleich dem Originalcode |
| #428 leere Pause, Todesbild 1 | nach jeder Welle ein Bild ohne Teilchen, gleich dem Originalcode |
| #430 Mutation „immer `Cleanup`“ | rot: `The_last_sparks_stand_while_the_screen_is_searched` |
| Neue Tests gegen den Code der Base (nur neue Namen und der Parameter `frame` ergänzt) | rot: 15 in Core, 12 in `ShotDurationTests`, 4 Videovergleiche, 1 in Desktop |
| `PlaybackBench`, acht Schüsse, Base und Head | jeder Einzelwert gleich: Explosionston Mittel 43,0 ms, Abschusston −53,8 ms |

**(1) Zwischenbilder – Reihenfolge und Inhalt bestätigt.**
- *Disassembly:* `U431:0496–0566` selbst gelesen. Suchlauf rückwärts mit sofortigem Rücken, danach die Durchgänge über die Liste; die Befehlszahlen
  je Zweig in `AfterShot.Landslide` stimmen. `O6:1083–111D` (Mitten x + 1, x − 1, x) und `O5:0C19–0C66` ebenso.
- *Erdrutsch:* 31 Erdrutsche aus eigenen Runden (2–8 Panzer, alle Hintergründe, 0,08–25,2 Mio. Befehle) durch den Originalcode im Emulator:
  Zahl der Bilder, Befehle je Bild und SHA-256 des **ganzen** Bildschirms je Bild in 31 von 31 Fällen gleich.
- *Erdkugeln:* acht Fälle auf sechs neuen Feldern, alle Bilder gleich (7–59 Bilder außer Waffe 13 mit 4).
- *Todesbild 1:* drei weitere Zufallszahlen mit 7 und 9 Wellen, alle Pausenbilder gleich.
- *Aufnahmen:* Jedes Videobild wurde dem ähnlichsten Bild des Remakes zugeordnet. Die Folge läuft nie rückwärts.

  | Aufnahme | Remake | Videobilder | Videozeit je Remakezeit | größte Abweichung |
  |---|---:|---:|---:|---:|
  | `s5_44` | 4463 ms | 313 | 1,002 | 16 ms |
  | `s5_46` | 902 ms | nur Verlauf | 0,995 | 11 ms |
  | `s5_111`, 2. Rutsch | 388 ms | 26 | 0,980 | 11 ms |
  | `s5_111`, 3. Rutsch (Video endet darin) | 757 ms | 14 | 0,960 | 11 ms |

  `s5_108`: zwei Rutsche mit 114 und 136 ms, je 6–7 Videobilder in richtiger Reihenfolge, Endbild exakt; für eine Zeitmessung zu kurz.

**(2) Bitgleich zur Base – bestätigt.** Eigene Probe, 220 Runden mit 3.132 Schüssen: 2–8 Panzer, alle Wände und Hintergründe, alle 18 Waffen (je mindestens
158-mal), alle sieben Todesbilder (je mindestens 93-mal), 18 Blitze, Ton und Flugton an und aus, ES 8 und 0, Crumble 0–100. Verglichen je
bisherigem Bild und Rundenpunkt: Bildschirm, Hintergrundpuffer, Palette, RandSeed, Panzer, dazu jeder Tonbefehl **an seiner Stelle zwischen den
Bildern**. 908.631 Bilder und 10.538.354 Befehle, beide Protokolle SHA-256 `5F6C0CAD…`. 74.592 Bilder sind neu.

**(3) Längster Fall – unkritisch.**
- `s5_44`: 269 statt 1 Bild vom Erdrutsch, der ganze Schuss 1270 Bilder, rund 78 MB. Die Angaben des PR stimmen.
- Der längste Fall ist größer als im PR: In den eigenen Runden dauert ein einzelner Erdrutsch bis 25,2 Mio. Befehle = 8,4 s (502 Bilder); auch dieser ist
  gleich dem Originalcode. Der Zug dauert dann entsprechend, wie im Original.
- Über 817 Wiedergaben im Rundenbildschirm: höchstens 3.824 Bilder (236 MB) statt 3.631 (224 MB) an der Base. Rechenzeit vor der Wiedergabe:
  Median 3,1 statt 3,0 ms, Spitze 125 statt 127 ms. Den Speicher bestimmen weiter die Farbläufe und der CRI-Brand.

**(4) Dauern und Gleichlauf.** `PlayfieldRoundScreen` und `FramePacedSoundOutput` gemeinsam über 817 Wiedergaben mit 353.218 Bildern: Bildfolge immer
gleich, Bildzeit minus Tonzeit an jedem Bild und am Ende zwischen 0 und 0,9999 ms, kein Anwachsen. Die Dauer des Erdrutschs ist auf jedem Feld die des
Originalcodes, weil Core dessen Befehle zählt. Für die Erdkugeln gilt das nicht: P3-1.

**(5) Ablauf.** 120 Runden bis zum Ende gespielt, davon 40 nur mit Computern (229 Computerzüge, alle sieben Arten zugelassen): kein Hänger, jede Runde endet.
In 257 Wiedergaben fallen Panzer nach einem Erdrutsch; die Fallbilder kommen danach und sind bitgleich zur Base.

**(6) Geänderte Erwartungen – begründet.** Die Zahlen gleicher Videobilder steigen nur. `FirstEqual` ist nötig, weil ein Erdrutsch ohne Bewegung zwei gleiche
Bilder meldet und `Matches` das erste findet; die Prüfung bleibt an einen gleichen Bildschirm gebunden. `Landslide` hat keinen Takt von 15 ms mehr,
daher die Änderungen in `A_picture_stands_for_the_delay_of_its_kind` und `Only_the_flight_stands_for_a_flat_tick`.

**Erwartet offen, bestätigt:** Messung unter Windows (Sitzung 15) und #418. Die Übergabe nennt keine Frage an den Nutzer.

## 2. Befunde

**P3-1 – Erdkugel am Rand: Die Formel weicht stärker ab als angegeben.**
[PlayfieldShotScreen.cs:69](https://github.com/kaaasi/bomb-redone/blob/0d986ae793d9c9e532535fddbd2ed316894f06aa/src/BombRedone.UI/Screens/PlayfieldShotScreen.cs#L69)
rechnet je Kreis mit einer festen Zeit; schneidet der Rahmen die Kugel ab, zeichnet das Original weniger. PR und `ton.md` §12.9 nennen ±3,5 %.
Beleg (Originalcode im Emulator, `feld_schuss.run_shot`, Befehle / 3000 zwischen `O6:1083` und dem letzten `O6:1115`):

| Seed, Panzer, Wand, Hintergrund, Windoption | Schütze, Waffe, Winkel, Kraft | Original | Remake |
|---|---|---:|---:|
| 0BADF00D, 4, 4, 6, 1 | 1, 16, 88°, 60 | 1087 ms | 1196 ms (+10 %) |
| 31415926, 8, 0, 5, 0 | 5, 14, 45°, 180 | 76 ms | 100 ms (+32 %) |
| 55AA1234, 2, 1, 8, 4 | 1, 16, 85°, 120 | 1240 ms | 1196 ms (−4 %) |

Die übrigen fünf Fälle liegen zwischen −3 und 0 %. Die Bilder sind in allen Fällen gleich, nur ihre Dauer weicht ab, höchstens um 0,11 s. Vorschlag: die
Angabe in `ton.md` berichtigen; eine genauere Formel lohnt kaum.

**P3-2 – Testlücke, Gegenstück zu #430: Dass Todesbild 1 `Cleanup` meldet, prüft kein Test.**
[DeathExplosion.cs:488](https://github.com/kaaasi/bomb-redone/blob/0d986ae793d9c9e532535fddbd2ed316894f06aa/src/BombRedone.Core/Round/DeathExplosion.cs#L488).
Beleg: Mutation „immer `Wipe`“, danach alle Tests in Core, UI und Desktop mit Originaldaten grün (2051, 1034, 193). Das aufgeräumte Bild (Panzer
gelöscht) käme dann 107 ms zu spät; in `s5_108` ändert es zehn Pixel. Der Code am Head ist richtig. Vorschlag: im Fall `0x2006` zusätzlich `Cleanup` als letztes Bild prüfen.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe) am Head, SDK 10.0.402, Ergebnis „bestanden“:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3525 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2935 | 0 | 278 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2935 | 590 | 0 |

**Mutationen** in einer Kopie (Core: Schuss, Runde, Tod; UI: `ShotDuration…`, `PlayfieldRoundScreen…`; Desktop: `FramePaced…`, `PlaybackClock…`):
- **Rot (17):** immer `Cleanup`; `WaveOut` vor dem Löschen; Startbild fehlt (Erdrutsch, Erdkugel); Befehlszählung in Suchlauf, Vergleichen und bei Luft 30–99;
  keine Bilder in den Durchgängen; Bildabstand Erdrutsch und Erdkugel; letztes Bild ohne Zeit; keine Bilder bei Sonic Blaster bzw. Xplosive Dirt;
  Reihenfolge der Kreismitten; Kreiszeit −9 %; 3100 statt 3000 Befehle je ms; Erdrutsch wieder mit 15 ms.
- **Grün (1):** immer `Wipe` (P3-2).

**Eigene Proben** (temporär, nicht eingecheckt): Rundenvergleich in Kopien von Base und Head; `U431:0496` direkt auf `feld_cpu.Cpu` (REP je Wiederholung ein
Befehl, Bild nach `04F7` bzw. `0564` ab 50.000 Befehlen); Erdkugeln über `feld_schuss.run_shot`, Todesbild 1 über `tod.run_round`; Gleichlauf über die Bilderliste
des Rundenbildschirms; Videobilder per `ffmpeg -pix_fmt pal8`, 70,086 Bilder/s. **CI** am Head: `build` grün. `src/BombRedone.Audio` ohne Diff.

**Akzeptierte `[APPROX]`:** A157 und A158 (Bildabstand rund 1/60 s), A156 erweitert (Rechenzeit bei `cycles=3000`; Erdkugeln mit der Einschränkung aus P3-1).

**Annahmen, nicht geprüft:** Verhalten am Windows-Build und an echten Bildschirmen. Erdkugeln sind in keiner Aufnahme zu sehen, dort trägt nur der
Originalcode im Emulator. Der Gleichlauf ist gerechnet (Standzeiten gegen ausgegebene `Delay`), nicht am Gerät gemessen. Im Gleichlauf fehlt die MIRV.
