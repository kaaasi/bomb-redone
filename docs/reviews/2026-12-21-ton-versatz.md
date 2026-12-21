# Review: ton-versatz (#407) – Erstreview

Sitzung: `Bomb R7 ton-versatz – Erstreview` (Claude Code, geplanter Lauf, ohne Implementierungskontext) · PR #407 ·
Base `514c965` · Head `e56f61701a7a0d541383359542e6c593c20fdb5f` (Checkout geprüft: `git rev-parse HEAD` = Head,
`git status --porcelain` leer).

## 1. Merge-Empfehlung

**Nein** für diesen Head – wegen P2-1 (Kennzeichnung, kleiner Fix). Messung, Verhalten und Tests sind in Ordnung: Werte aus
`ton.md` §12.4 exakt nachgerechnet, Zuschnitt begründet und nicht ergebnisgetrieben (Schwelle 40 = bisherige Vorgabe aus #403,
Original-Werte mit und ohne Zuschnitt gleich), alle Regressionstests per Mutation rot, `pruefen.sh --schnell` mit Daten grün.
Aber die 15 ms des Ringtons werden als „Modellfehler“ mit `[ORIGINAL]` geführt, obwohl die eigenen Original-Belege das
Gegenteil zeigen. Nach Umetikettierung (reiner Text-/Kommentar-Fix, Delta-Prüfung der Leitstelle genügt) Merge ja.

Erwartet offen, bestätigt: Windows-Gegenprobe mit neuer Aufnahme (`PictureLatencyMs` ist bis dahin nur am Messrechner kalibriert).

## 2. Befunde

**P2-1 – Rington „mit dem Ringbild“ ist kein belegtes Originalverhalten, sondern Teil der Ausgleichsstrecke (Regel 2.7).**
[FramePacedSoundOutput.cs:15–20](https://github.com/kaaasi/bomb-redone/blob/e56f61701a7a0d541383359542e6c593c20fdb5f/src/BombRedone.Desktop/FramePacedSoundOutput.cs#L15-L20) behauptet
`[ORIGINAL] … the explosion tone sets in with the first red of the rings, sessions 11 and 12` und nennt das alte Verhalten
„one tick early“; ebenso [ton.md:367](https://github.com/kaaasi/bomb-redone/blob/e56f61701a7a0d541383359542e6c593c20fdb5f/docs/analyse/ton.md#L367) („Modell, 15 ms“) und der Testkommentar
[FramePacedSoundOutputTests.cs:133](https://github.com/kaaasi/bomb-redone/blob/e56f61701a7a0d541383359542e6c593c20fdb5f/tests/BombRedone.Desktop.Tests/FramePacedSoundOutputTests.cs#L133).
Beleg dagegen (im Programmablauf, ohne Ausgabeweg):
- [ton.md:306](https://github.com/kaaasi/bomb-redone/blob/e56f61701a7a0d541383359542e6c593c20fdb5f/docs/analyse/ton.md#L306) (§12.2): „Original: Explosionston 9–19 ms **vor** dem ersten Ringbild“;
  [ton.md:361](https://github.com/kaaasi/bomb-redone/blob/e56f61701a7a0d541383359542e6c593c20fdb5f/docs/analyse/ton.md#L361): „`Crt.Sound` vor dem Zeichnen der Ringe“ (`O6:0305` vor den Ringen).
- Probe (Head-Skript, Emulatorzeit): `ton_zeit.py messen s11_01..04 s11b_01 s11b_02 s11b_04` → −19, −14, −9, −17, −26, −36, −18 ms
  (Ton vor dem Bild, bei jeder Schwelle 10/40/100/160).
Das alte Modell (Ton ≤ 1 Takt vor dem Ringbild) entsprach also dem Original; erst über die Spielleiste liegt der Ton danach (DOSBox-
Mischpuffer). Die Verschiebung ist damit wie `PictureLatencyMs` ein geräte-/wegbedingter Ausgleich (zusammen 45 ms), kein
Modellfehler. Folge: Bei der Nachjustierung nach der Windows-Gegenprobe bleibt ein fester, als originaltreu geltender 15-ms-Anteil
stehen, der auf einem anderen Ausgabeweg falsch sein kann. Fix (eine Variante wählen, nicht beides): (a) Zurückhalten bis zum
nächsten Bild als `[APPROX]` (Teil des Ausgleichs, gemessen §12.4) umschreiben, `[ORIGINAL]`-Satz auf das belegte
„`Crt.Sound` vor dem Zeichnen“ zurückführen, §12.4 Punkt 1 und Testnamen/-kommentar anpassen; oder (b) altes Modell behalten und
`PictureLatencyMs = 45`. Gegenprobe: Kommentar/Doku-Diff; Verhalten von (a) ist durch die bestehenden Tests abgedeckt.

**P3-1 – Kalibriertest prüft die eigene Anpassung.**
[FramePacedSoundOutputTests.cs:232](https://github.com/kaaasi/bomb-redone/blob/e56f61701a7a0d541383359542e6c593c20fdb5f/tests/BombRedone.Desktop.Tests/FramePacedSoundOutputTests.cs#L232):
`Explosion_tone_follows_the_picture_as_in_the_original_of_session_12` rechnet aus denselben Messwerten zurück, aus denen
`PictureLatencyMs` gewählt wurde; er fängt nur das Verstellen der Konstante (Mutation `= 0` rot), belegt aber keine Treue.
Kein Fix nötig, wenn der Kommentar das sagt; die echte Abnahme ist die Windows-Gegenprobe.

**P3-2 – Ausgleich hängt von der Schwelle ab (Hinweis, kein Fehler).** Differenz Original − Remake (`s12`, zugeschnitten) je
`--rot`: 40 → 42 ms (Mittel +5,7 gegen −37,3), 100 → 33 ms (−16,3 gegen −48,7), 160 → 55 ms (−16,3 gegen −70,7); 10 ist bei
`s12_01/02`, `s11b_09/11` durch Rauschen am Clipanfang unbrauchbar (Werte 2806, 2713, 47, 1793). 45 ms liegen im Bereich;
die Gegenprobe sollte bei 40 **und** 100 ausgewertet werden, damit eine Nachjustierung nicht an einem Schwellenbild hängt.

## 3. Ausgeführte Prüfungen

Umgebung: `fetch-reference.sh` (Original, `bilder`, `ton`), `setup-workspace.sh`, SDK 10.0.402.

**Gegenbeispiele** (`python3 -I tools/reverse-engineering/ton_zeit.py …`, Referenz-Repo `bilder/runde-1`):
- `selbsttest`: `Ausschnitt 320:240:160:80 … Versatz 0 ms: ok`.
- `messen` (auto, Schwelle 40): `s12_01..06` +3, −6, +20, −40, −36, −36; `s11b_09..12` +14, −5, +7, +5; `s11b_01/02/04`
  −26, −36, −18; `s11b_03` kein Bild (–). Ausschnitte: Original `640:400:0:0`, Remake `320:240:160:80`, AVI `320:200:0:0`.
  **Alle Werte = §12.4.** `s11b_05..08`, `s11b_13` (Remake vor #402) −1066, −971, −862, −829, −1703 – erwartbar, nicht in §12.4.
- `--ausschnitt voll`: `s12_04..06` −40, −70, −69 (= „bisher“), Original unverändert (+3, −6, +20; `s11b` gleich) → Zuschnitt
  wirkt nur auf das Remake, wie begründet. Verläufe pro Bild wie dokumentiert (Rot springt in beiden Programmen über 2–3 Bilder).
- Schwellen 10/100/160 siehe P3-2 und P2-1.

**Mutationen** (je temporärer Worktree, `dotnet test --filter`):

| Mutation | rot |
|---|---|
| `PictureLatencyMs = 0` | `…as_in_the_original_of_session_12` |
| Tonwechsel nicht zurückhalten (`_held.Add` → `inner.Play`, = Rington ein Bild früher, Stand vor Fix) | `…does_not_sound_before_the_first_ring_picture`, `Tone_changes_after_the_last_delay…`, `…session_12` |
| `RoundPlay`: `_frames?.Frame(ShotFrame.Palette)` bei DeathStart entfernt (P3-3) | `Tone_of_an_exploding_tank…` (Desktop), `The_screen_shows_the_pictures_the_sound_output_waits_for` (UI) |
| `PlayfieldRoundScreen` nutzt `_timing.Tick` statt `Hold(frame)` (P3-2) | `The_screen_shows_the_pictures…` |
| `ShotTiming.Hold`: Fall → Tick | `A_picture_stands_for_the_delay_of_its_kind` (Bindungstest bleibt grün – gewollt, eine Quelle) |

**Architektur:** Core im Diff unverändert; `PictureLatencyMs` nur in `BombRedone.Desktop` (`GameFlow.cs:356`), keine Uhr/Stopwatch
im geänderten Code; `ShotTiming.Hold` liegt in UI und wird von Desktop genutzt (Pfeilrichtung Desktop → UI). Eine Zuordnung
der Haltezeiten für beide Bildschirme, Ton und Tests (`git grep "ShotFrame.Fall =>"` auf dem Head: nur `PlayfieldShotScreen.cs:25`).

**`tools/pruefen.sh --schnell`** auf dem Head (Bilder und Ton geladen; enthält `PlayfieldSoundS7/S8SessionTests`, S10, #402):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3421 | 0 | 0 |

Laut Auftrag nur `--schnell`; Läufe ohne Daten übernimmt die CI.

**Akzeptierte `[APPROX]`:** `PictureLatencyMs = 30` (geräteabhängig, Messrest, benannt, nur Desktop, Gegenprobe offen);
Vorlauf-`Delay` hält den Zustand vor der Wiedergabe (zwischen Zügen ist der Ton aus – nicht widerlegt).
**Annahmen (nicht geprüft):** Wirkung auf anderen Rechnern/Ausgabewegen; Verhalten unter Windows.
