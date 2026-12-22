# Review: ton-abschuss (#421) – Erstreview

Sitzung: `Bomb R7 ton-abschuss – Erstreview` (Claude Code, geplanter Lauf, ohne Implementierungskontext) · PR #421 ·
Base `97c966bc7c2907a8f59bd3747f7fd1e3b706c8cf` · Head `fdf275b9851577706c3ceb61c52346eef61a301f` (Checkout geprüft:
`git rev-parse HEAD` = Head, `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Ja** für diesen Head. Das Geschoss erscheint erst nach dem Abschusston, der Ablauf ist in der Disassembly belegt, und Bild und Ton
rechnen in allen geprüften Wiedergaben dieselbe Zeit. Es gibt keinen Rückfall bei #411 und P2-1. Offen ist nur ein P3, der schon vor dem
PR bestand.

**Prüfpunkt 1, Disassembly – bestätigt** (`bombre.py listings`, Block O4):

| Block | Prüfung `cmp byte [0xe8b3],0` / Sprung | Summe `Delay` | danach |
|---|---|---:|---|
| ballistisch `01F5–02DF` | `01EB` / `01F2 jmp 0x2e4` | 100 ms | Vorrat `02FE`, Rechnen, erstes Bild `11EE` |
| MIRV `1B0D–1BF7` | `1B03` / `1B0A jmp 0x1bfc` | 100 ms | Vorrat, Rechnen |
| Laser `389D–3987` | `3893` / `389A jmp 0x398c` | 201 ms | Energie, Strahl; davor die Ladung mit `Delay` `3887` |
| oben verloren `1190–11D8`, `2C90–2CD8` | `1189`, `2C89` / `jz` | 44 ms | Schussende |

Der Sprung führt jeweils hinter `NoSound`. Ohne Ton entfallen also auch alle `Delay` des Blocks.

**Prüfpunkt 2, neue Regel – trägt.** Probe: eigener Test in Kopien von Base und Head, `PlayfieldRoundScreen` mit `FramePacedSoundOutput`.
Je eine Runde für die sieben Computerarten und die Waffen 1–17, Ton an und aus, ES/FS/LS 8/5/5, 40/30/60 und 0/0/0, zusammen
1316 Wiedergaben.
- **Gleiche Zeit:** Standzeit aller Bilder − ausgegebene `Delay` = 15 ms in allen 1316 Wiedergaben (das Bild des nächsten Zugbeginns, das
  nicht zur Wiedergabe des Tons gehört). Auf der Base wich die Differenz in 73 Wiedergaben ab (−85 bis +5 ms).
- **Nichts doppelt gezählt:** Bei 8/5/5 mit Ton ist jede vergleichbare Wiedergabe genau 100 ms länger als auf der Base, beim Laser 195 ms
  (203 statt 8 ms am letzten Ladebild). Kein anderes Bild steht länger.
- **Ton aus:** kein zusätzliches Bild, bei 8/5/5 und 0/0/0 alle Wiedergaben gleich lang wie auf der Base. Bei 40/30/60 stehen Ringe und Abbau in
  den Todesbildern 40 ms und Ladung und Strahl des Lasers 60 bzw. 30 ms. Das sind ES, LS und `LS div 2` des Originals, dort ebenfalls
  unabhängig vom Ton.
- **Bild vor dem Schuss:** entspricht dem letzten Bild des Zugs. Unterschiede nur dort, wo der letzte Zugschritt selbst noch zeichnet
  (Rohr, Schließen der MIRV-Abfrage, Wegnehmen der Sichtlinien; Pixel und Palette verglichen).
- Ein oben verlorener Schuss kam in der Probe nicht vor. Dafür gibt es nur den Test der Regel (`Hold(Flight, 44)`) und die Fundstelle.

**Prüfpunkt 3, geänderte Erwartungen – begründet.** Die fünf angepassten Tests schrieben fest, dass der Ton vorausläuft und Bilder aufholen.
Die neuen Werte folgen aus der Regel. In `PlaybackClockTests` und `TurnSoundTests` bleiben die alten Grenzen als `StartOffset` erhalten; die
Grenzen des Explosionstons sind unverändert. `Firing_tone_comes_before_the_shell_as_in_the_original` rechnet mit festen Messwerten und
belegt keine Originaltreue; das steht so im PR.

**Prüfpunkt 4, kein Rückfall:** #411 – kein Anwachsen über acht Schüsse (Tabelle unten). P2-1 – 133 Computerzüge mit Ton, keiner stumm, es
fehlen 1315 von 1.195.992 Samples (30 ms; Base 26 ms). `src/BombRedone.Core` und `src/BombRedone.Audio` ohne Diff.

**Erwartet offen, bestätigt:** Messung unter Windows (Sitzung 15). Laserladung (500 Bilder: 4,0 s statt 1,6 s) und MIRV-Explosionen
(ES statt `ES div 5`): Issue #422.

## 2. Befunde

**P3-1 – #422 und `ton.md` §12.6 „Umgekehrter Fall“ sind unvollständig: Auch Todesbilder und Laserstrahl stehen länger als im Original.**
Schon vor diesem PR so, hier nicht verschlechtert.
[ton.md:562–566](https://github.com/kaaasi/bomb-redone/blob/fdf275b9851577706c3ceb61c52346eef61a301f/docs/analyse/ton.md#L562-L566),
[PlayfieldShotScreen.cs:22–27](https://github.com/kaaasi/bomb-redone/blob/fdf275b9851577706c3ceb61c52346eef61a301f/src/BombRedone.UI/Screens/PlayfieldShotScreen.cs#L22-L27)
(`Explosion`, `Crater` und `Flight` → `Tick` 15 ms).
- Ringe und Abbau in den Todesbildern (`O5:059E`, `062A`, `0799`, `2283`, `2301`, `2414`): `Delay(ES)`, bei ES 8 also 8 ms, im Remake 15 ms.
- Laserstrahl (`O4:40C9`): `Delay(LS)`, bei LS 5 also 5 ms, im Remake 15 ms.

Beleg: Probe wie oben (8/5/5, Ton an), gezählt sind je Bild die `Delay` aus Core. Runde der Computerart 1: 296 Bilder `Explosion` und 266
`Crater` mit 8 ms, gezeigt je 15 ms, zusammen 3,9 s zu lang. Sechs Laserschüsse: 460 Bilder `Flight` mit 5 ms, gezeigt je 15 ms, zusammen
4,6 s zu lang. Die Rechen- und Zeichenzeit des Originals ist darin nicht enthalten. Vorschlag: in #422 aufnehmen, kein Fixlauf für #421.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` am Head, alle drei Läufe (SDK 10.0.402), Ergebnis „bestanden“; CI-Lauf `build` auf dem Head grün:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3470 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2880 | 0 | 278 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2880 | 590 | 0 |

**Gegenbeispiele:**
- `ton_zeit.py flug`: Original `s12_01`–`03` −52, −62, −52 ms; Remake `s14_01`–`06` +72, +35, +41, +61, +54, +56 ms – wie im PR. Auch
  `s11_01`–`04`, `s11b_01`–`04` und `s11b_09`–`12` stimmen mit `ton.md` §12.6 überein. Alte und neue Fassung des Skripts geben für alle 13
  Remake-Clips (`s12_04`–`06`, `s13_01`–`04`, `s14_01`–`06`) dieselben Werte. `selbsttest`: ok (drei Fälle).
- `messen --rot 40` auf `s14_01`–`06`: −1, −11, −13, +15, +20, +8 ms, wie in §12.6.
- Tabelle der drei Abläufe: `PlaybackBench` des Heads auf Base und Head, alle 96 Werte wie im PR. Nachher Explosionston − Ringbild 39…54 ms
  (erster Lauf 34…52), Abschusston − erstes Flugbild −47…−61 ms (vorher +39…+53).
- 0x1A/0x1B vertauscht: `ArrowsPointInTheirDirection` rot (beide Fälle), auch bei angepasster Prüfsumme; dann ist es der einzige rote Test.

**Neue und geänderte Tests auf dem Code der Base:** 17 Desktop-Tests und 4 UI-Tests rot; die drei Fälle ohne Ton grün, wie im PR beschrieben.

**Mutationen am Head** (einzeln, danach zurückgenommen; rote Tests Desktop / UI):

| Mutation | rot |
|---|---:|
| Bildschirm verlängert das Bild nicht | 22 / 4 |
| kein Bild vor dem Schuss | 22 / 3 |
| `_delays` im Bildschirm nicht zurückgesetzt | 25 / 5 |
| `Hold`: Summe statt Maximum / `Delay` ignoriert / nur `Delay` | 2 / 3, 22 / 4, 1 / 2 |
| `FramePacedSoundOutput`: Haltezeit immer zusätzlich / `_delays` nicht zurückgesetzt | 9 / 0, 17 / 0 |
| `DelayTap` reicht `Frame` bzw. `BeginPlayback` nicht weiter | 12 / 1, 17 / 1 |
| Abschusston auch ohne „Effect“ (Core) | 2 / 2 |

**Weitere Punkte, kein Befund:** `PlayfieldShotScreen.Fire` ohne Wartezeit wird nur vom Testbildschirm `PlayfieldTurnScreen` benutzt.
`markerliste.py` meldet auf Base und Head dieselben 6 unklassifizierten Einträge.

**Akzeptierte `[APPROX]`:** keine neuen; Flug weiter mit 15 ms je Bild (A136).

**Annahmen, nicht geprüft:** Verhalten unter Windows und Hören am Gerät. Die erwarteten rund −46 ms sind aus Modell und Sitzung 14 gerechnet.
