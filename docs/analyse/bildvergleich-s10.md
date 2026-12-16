# Bildvergleich Sitzung 10 – Jederzeit-Tasten und Programmende (Spur `abgleich-s10`)

Vergleich der Aufnahmen `s10_01`–`s10_22` (Referenz-Repo, README „Sitzung 10“, bomb-referenz#27, Issue #379) mit dem Remake.
Bilder und Videos liegen nur im Referenz-Repo (`AGENTS.md` 2.1); die Tests lesen sie mit `[GameDataFact]`.

**Ergebnis:** Keine Abweichung. Die Runde Player 1 gegen Mr. Stupid läuft im Remake mit den Jederzeit-Tasten der Aufnahme
**bitgleich** zum Original: Menüs, erstes Rundenbild, Statusfenster und das Bild nach dem Schließen, die Farben nach Strg+R, die
Bilder vor beiden Schüssen (mit dem Zug von Mr. Stupid dazwischen), die Schlusswertung (Player 1 1 Sieg 4490, Mr. Stupid 0) und
der Endtext. Das Drehtempo nach F3/F4 und die Tonspuren nach Strg+S stimmen. Am Programmende zeigt das Original **kein
Titelbild**; `anforderungen/bildschirme.md` B1 ist damit geklärt. Die Testlücken P3-1, P3-2 und P3-4 der Nachprüfung sind
geschlossen, A143 ist als E eingestuft (P3-3).

## 1. Vorgehen

- **Eine Runde, ein Zufallsgenerator** (`tests/BombRedone.UI.Tests/Screens/S10Battle.cs`), wie `S9Battle`
  (`bildvergleich-s9.md` §1): Player 1 (Tastatur) links, Mr. Stupid rechts, ein Spiel, `standard.CFG` mit Background Stars. Die
  Jederzeit-Tasten ruft der Treiber so auf wie `GameFlow`: Strg+P → `StatusWindow` über dem Bildschirm, Strg+R →
  `Backgrounds.NewColors` auf dem Spielgenerator, Strg+S → `RoundPlay.Sound` (beim Ausschalten `NoSound`). Die Palettenrotation
  läuft wie mit `BOMB PT` (INT 1Ch), die Töne gehen in einen `SoundRecorder`.
- **Startwert aus den Sternen** (wie `bildvergleich-s8.md` §4): Suche über alle 2^32 Werte nach fünf Sternen in Folge (94 Treffer,
  alle in derselben Kette), dann rückwärts bis zu dem Wert, dessen `Random(500) + 250` Sterne den ganzen Himmel ergeben: genau ein
  Kandidat, **`FEB15D5B`** (651 Sterne). Test `Stars_give_RandSeed_before_the_playfield`. Daraus Wind 45 ← und Player 1 beginnt,
  wie im Bild.
- **Eingaben:** Das README nennt je Zug nur Angle und Power. Der Treiber drückt Pfeiltasten Schritt für Schritt bis zu diesen
  Werten (Rohr bei 44°, auf flachem Boden ohne Erde im Schwenkbereich). Vor Zug 3 wurden 1 (Spielerstatus), Enter und Tab
  gedrückt. Sie ziehen keinen Zufall und ändern nichts: Die Waffe bleibt Feld 2, der Treiber lässt sie weg. Die Schlusswertung
  bestätigt das.
- **Vergleich** wie Sitzung 9: alle 64 000 Indizes, DAC der benutzten Farben. Nach Strg+R prüft der Test DAC 30..49 als Fenster
  des neuen Rotationspuffers (30 Einträge, doppelt) an einer der Positionen 0..19, die übrigen benutzten Farben exakt. Videos
  (`S5VideoMatch`): Feld jedes Bilds gegen die Bildschirme des Remakes an jedem Bildpunkt, Rundenpunkt und Warten eines
  Computerzugs.

## 2. Vorspann (`s10_01`–`s10_04`)

Hauptmenü (Players 2, Games 1, Rahmen `Random(2)` = 0, Marke auf „Games“), Game Options (Background Stars) und Spielerauswahl
(Player 1 KEYBOARD, Player 2 COMPUTER „Mr. Stupid“, Marke auf Player 2) **pixelgleich** bis auf den Zeiger bei (160, 100)
(`MenuScreensS10Tests`). Erstes Rundenbild `s10_04` und `s10_05` gleich (`Round_start_matches_s10_04_and_s10_05`).

## 3. Block A – Jederzeit-Tasten

- **a) Strg+P** (`s10_05`–`s10_07`): Das Fenster „Game Status“ (Effect YES, Fly NO, Background Stars, Game 1 of 1, Walls und Wind
  der Runde) ist pixelgleich, DAC gleich. Es nennt keine Taste und schließt sich nicht selbst: `U431:1660` wartet auf Esc, Enter,
  Leertaste oder eine Maustaste (`StatusWindow`). Nach Enter steht der Bildschirm wie vorher (`s10_07`).
- **b) Strg+R** (`s10_08`, `s10_09`): Pixel unverändert. DAC 50..59 von `s10_09` sind **exakt** der Verlauf aus den neun
  `Random(64)` ab RandSeed `C1A0E642`, dem Stand im Zug von Player 1. DAC 30..49 ist ein Fenster des neuen Puffers (Position 10).
  `s10_08` zeigt noch den Sternpuffer (Position 0). Die Zahlen kommen also aus dem **Spielgenerator**. Ohne sie fällt der Zug von
  Mr. Stupid nach Schuss 1 anders aus: 640 Pixel weichen von `s10_14` ab (`Without_Ctrl_R_the_turn_of_Mr_Stupid_differs_from_s10_14`).
- **c) F3/F4** (`s10_10`, `s10_11`, je 841 Bilder zu 14 268 µs): Die Fensterposition der Sternfarben wird je Videobild bestimmt.
  Nach 3 × F3 rückt sie alle 164,9 ms weiter (73 Schritte) = **3,00 Ticks** zu 54,9 ms. Nach 6 × F4 rückt sie alle 55,2 ms weiter
  (217 Schritte) = **1,00 Tick**. Das passt zu `DS:E8C2` 0 → 3 → 0: Cycle Delay 0 aus `standard.CFG`, F4 hält bei 0. Ohne diese
  Grenze stünde nach 6 × F4 der Wert 253 im Byte `DS:E8DD`, und die Rotation stünde fast still. Speed 0 und 1 sind im Video
  nicht unterscheidbar, weil beide jeden Tick schalten (`0C79:00E3`: Zähler ≥ Ticks). Die obere Grenze 100 ist nicht aufgenommen.
  Sie ist aus `UC02:0394` belegt und mit `GameFlowAnyTimeKeysS10Tests.F3_stops_at_100_and_F4_at_0` geprüft.
- **d) Strg+S** (`s10_12`–`s10_15`): Die Bilder vor beiden Schüssen sind gleich, auch nach dem Zug von Mr. Stupid. Videos ab dem
  Bild vor dem Schuss bis zum Beginn des Zugs von Mr. Stupid:

  | Video | Bilder | mit Partner | ohne Partner | Tonspur | Remake |
  |---|---:|---:|---|---|---|
  | `s10_13` (nach dem 1. Strg+S) | 244 | 168 | Kugel und ihre Randmarken | alle 152 895 Werte 0 | kein `Sound`, nur `NoSound` und Delays |
  | `s10_15` (nach dem 2. Strg+S) | 230 | 148 | Kugel und ihre Randmarken | Anstieg 400 → 2100 Hz in etwa 90 ms, danach Töne 250–1000 Hz | `S111` … `S2111` (103 ms Delays), dann 209 Töne 4–988 Hz (Einschlag `O6:0305` ff.) |

  Die Bilder **ohne Partner** zeigen die Kugel (Farbe 19) und ihre Marken auf den inneren Rahmenlinien (Farbe 13 bei x = 9/311
  bzw. y = 29/191). Die Kugel steht dabei zwischen zwei Bildpunkten des Remakes. Am Ende zeigen sie das Rohr von Mr. Stupid beim
  Schwenken (Farbe 21). Je Bild sind es höchstens 9 Pixel, die kein Bildschirm des Remakes in diesem Abschnitt hat. Das sind
  Zwischenstände wie in Sitzung 9, keine Abweichung. Erstes Videobild = Bild vor dem Schuss; das letzte Bild hat einen Partner.
  Tonspur: Die Frequenz wird je 5 ms aus den Nulldurchgängen geschätzt. Vor dem Abschuss steht in `s10_15` ein Gleichanteil
  (Spitzenwert 5000), kein Ton. Nach dem Anstieg hört man Einschlagtöne, obwohl im Bild kein Einschlag zu sehen ist (README Nr. 1);
  das Remake ruft an derselben Stelle `Impact` mit Ton. Den Zeitverlauf der Töne vergleicht der Test nicht: Das Remake spielt die
  vorausberechneten Töne nach eigenem Takt (A111, A142).

Zug 3 (44/200) trifft nicht, Zug 4 (44/248, vom README aus den Tasten berechnet) beendet die Runde. Beide sind im Remake ebenso.

## 4. Block B – Programmende (`s10_16`–`s10_22`)

- **`s10_16`** Schlusswertung „1 Game Played out of 1“ mit Add, Exit, Save: pixelgleich bis auf den Zeiger bei (159, 99), DAC der
  Linien und Texte gleich.
- **`s10_17`** (186 Bilder): Die ersten 143 Bilder gleichen `s10_16` (außerhalb des Zeigers), die letzten 4 sind schwarz
  (Index 0). Dazwischen liegt die Schlussblende `O3:79B2` (`s10_18`: Wertung schräg weggezogen, `s10_19`: dunkle Fläche aus der
  Mitte). Sie ist im Remake wie nach jedem Spiel nicht animiert (A134) und wird nicht verglichen. `s10_20` ist ganz schwarz.
- **`s10_22`** (Textbild 640 × 400): Die Zeilen von `ScoreResults` (1 Game Played; Player 1 4490/1, Mr. Stupid 0/0) stehen mit
  ihren Farben im Bild (`S9Pictures.AssertTextScreen`).
- **Kein Titelbild:** Nach der Blende folgen ein schwarzes Bild und der Textmodus. DOSBox beginnt beim Moduswechsel eine neue Datei
  (`s10_21`), aber `s10_17` reicht bis zum Ende des Grafikmodus. Ein Titelbild bräuchte Grafikmodus und stünde dort. Das stimmt
  mit dem Hauptprogramm überein (`0000:04DB–052C`: nach `O3[0]` kein Aufruf von `O1`, `bildvergleich-s9.md` §7). Das Remake endet
  ebenso (`GameFlow`, `GameFlowEndS9Tests`). `anforderungen/bildschirme.md` B1 ist berichtigt.

## 5. P3 der Nachprüfung (`docs/reviews/2026-12-16-abschlusspruefung-nachpruefung.md`)

| Befund | Erledigt | Gegenprobe (Mutation in `GameFlow.cs` → rot) |
|---|---|---|
| P3-1 Strg+S nur „aus“ geprüft | `Ctrl_S_twice_turns_the_sound_on_again` (zweimal Strg+S, der Schuss hat Töne); `Ctrl_S_holds_for_the_next_round` (`s9-1`, Strg+S, Runde per Mass Kill beendet, Folgerunde ohne Ton) | `effect.Set(true)` → `Set(false)`; `effect` → `options.SoundEffects` in `options.Round` |
| P3-2 F3/F4-Grenzen | `F3_stops_at_100_and_F4_at_0`; Original: §3 c | `< 100` → `< 99`; ohne `!= 0` |
| P3-3 Klasse A143 | `restliste-v1-klassen.csv`: A143 **E** statt K. Strg+R beim Abspielen verschiebt den Zufallsverlauf der Partie (Spielwirkung, Ursache wie A142); Sitzung 10 belegt, dass die neun Zahlen aus dem Spielgenerator kommen (§3 b) | – |
| P3-4 Aufrufe in `PlayRound` | `The_turn_waits_the_TS_of_BOMB_CFG_after_every_poll`: BOMB.CFG mit TS 23, der Zug wartet `Delay(23)` nach jeder Abfrage | `options.Turn(cfg, effect)` → `new TurnSettings(Sound: effect)` |

Alle in `tests/BombRedone.Desktop.Tests/GameFlowAnyTimeKeysS10Tests.cs`. Dafür nimmt `FlowRun` optional einen eigenen Ordner
der Originaldateien (Verknüpfungen in einem temporären Ordner, `standard.CFG` mit geändertem TS); nichts davon liegt im Repo.
Nicht gebunden bleibt TeamPlay aus `options.Turn`: Dafür bräuchte es einen Spielstand mit Team Play, der nicht aufgenommen ist.
Die Zählung in `restliste-v1.md` (K/E) erzeugt die Leitstelle neu.

## 6. Offene Punkte des Issues #379

| Punkt | Stand |
|---|---|
| 1. Strg+S: Tonspur Schuss 1 null, Schuss 2 nicht null, kein Einschlag im Bild | §3 d: wie das Remake; Schuss 2 hat Einschlagtöne in Tonspur und Remake |
| 2. Strg+P: keine Schließtaste, mit Enter geschlossen | §3 a: Esc, Enter, Leertaste oder Maustaste schließen (`U431:1660`), wie das Remake |
| 3. Kein Titelbild am Ende, Video geteilt | §4: geklärt, kein Titelbild; die Teilung fällt auf den Moduswechsel, `s10_17` deckt den Grafikmodus ganz |
| 4. Blendenbilder aus dem Video exportiert | §4: nicht verglichen (A134); Endbild schwarz gleich |
| 5. Waffe Feld 2, Name nicht im Bild | nicht nötig: Feld 2 ist die Waffe neuer Sätze; die Schlusswertung stimmt |
| 6. Background Stars | Startwert aus den Sternen (§1) |
| 7. Tempo F3/F4 nicht bewertet | §3 c: aus den Videos gemessen, 3 bzw. 1 Tick je Schritt |

## 7. Tests

| Test | Inhalt |
|---|---|
| `MenuScreensS10Tests` | `s10_01`–`s10_03` |
| `AcceptanceS10Tests.Stars_give_RandSeed_before_the_playfield` | Sterne von `s10_04` → `FEB15D5B` |
| `AcceptanceS10Tests.Round_start_matches_s10_04_and_s10_05` | erstes Rundenbild |
| `AcceptanceS10Tests.Ctrl_P_window_and_closing_match_s10_06_and_s10_07` | Statusfenster, Schließen mit Enter |
| `AcceptanceS10Tests.Ctrl_R_colours_match_s10_08_and_s10_09` | neue Farben aus dem Spielgenerator |
| `AcceptanceS10Tests.Without_Ctrl_R_the_turn_of_Mr_Stupid_differs_from_s10_14` | Gegenprobe zu Strg+R |
| `AcceptanceS10Tests.F3_and_F4_rotation_speed_matches_s10_10_and_s10_11` | Drehtempo 3 bzw. 1 Tick |
| `AcceptanceS10Tests.Shots_without_and_with_sound_match_s10_12_to_s10_15` | Bilder, Videos und Tonspuren der Schüsse |
| `AcceptanceS10Tests.Final_rating_exit_and_end_result_match_s10_16_to_s10_22` | Schlusswertung, Exit-Video, schwarzes Bild, Endtext |
| `GameFlowAnyTimeKeysS10Tests` (Desktop) | P3-1, P3-2, P3-4 (§5) |

Werkzeug der Sternensuche: wie Sitzung 8/9 (Suche über 2^32 Werte in C, außerhalb des Repos).
