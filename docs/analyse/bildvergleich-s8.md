# Bildvergleich Sitzung 8 und Reste aus Sitzung 7 (Spur `abgleich-s8`)

Vergleich der DOSBox-Aufnahmen mit dem Remake. Bilder und Spielstände liegen nur im Referenz-Repo (`bilder/runde-1/`,
`AGENTS.md` 2.1); die Tests lesen sie mit `[GameDataFact]` aus `~/referenz`.

**Stand 15.12.2026:** Sitzung 8 ist abgelegt (kaaasi/bomb-referenz#25, Issue #357) und verglichen (§4–§9). §2 und §3 sind der
Teil ohne Sitzung 8 vom 14.12.2026. Vier Befunde gegen den Code sind mit rotem Test behoben, einer in der Doku berichtigt (§8); offen bleiben nur Bilder, für
die kein Stand vorliegt (§9).

## 1. Vorgehen

- Wie die Bilder der Sitzung 2 in `SoundOptionsPictureTests`: das Hauptmenü mit beiden Rahmen von `Random(2)`, der Test nennt
  den Rahmen der Aufnahme. Erlaubt ist nur der Mauszeiger: erster abweichender Pixel genau an seinem Platz (160, 100), Kasten
  12 × 19 wie `SaveDialogPictureTests`. Dazu der DAC aller benutzten Farben außerhalb der rotierenden 30..59.
- Optionen: `standard.CFG` = Vorgaben von `BOMBCFG.EXE` (`GameConfig.BombCfgDefaults`, Hintergrund RND), wie in Sitzung 7
  (`ton.md` §10.2); im Bild steht Background „Stars“ mit den Markern auf dieser Zeile.

## 2. Game Options und Spielerauswahl (#318 Nr. 2)

Tests: `tests/BombRedone.UI.Tests/Screens/OptionsSelectS7Tests.cs`.

| Bild | Bildschirm | Nachbau | Ergebnis |
|---|---|---|---|
| `s7_16` | Game Options, Block B | Menü Rahmen 0; Down, Enter („Game Options“); 6 × Down; Left bis „Stars“ | pixelgleich bis auf den Zeiger, DAC gleich |
| `s7_48` | Game Options, Block C | wie `s7_16`, Rahmen 1 | pixelgleich bis auf den Zeiger, DAC gleich |
| `s7_81` | Game Options, Block D | wie `s7_16`, Rahmen 1 | pixelgleich bis auf den Zeiger, DAC gleich |
| `s7_107` | Game Options, Block E | wie `s7_16`, Rahmen 0 | pixelgleich bis auf den Zeiger, DAC gleich |
| `s7_108` | Spielerauswahl, Block E | 8 Spieler, Player 3–8 „Mr. Stupid“/COMPUTER, Marker auf Player 8 (7 × Right), Rahmen 0 | pixelgleich bis auf den Zeiger, DAC gleich |

Befund beim Nachbau: Wird „Background“ nur als Wert gesetzt (ohne Tastendruck), fehlen dem Remake zwei Pixel – der Balken, der
den Wert beim Ändern löscht (O2:1B13–1B58 mit Bar), schneidet im Original die Unterlänge des „y“ von „Computer Can Buy:“ ab
(x 191–192, y 108). Mit dem Ändern per Taste stimmt das Remake; kein Fehler, nur die Bedingung des Nachbaus. Ob im Original
Left oder Space benutzt wurde, zeigt das Bild nicht.

Folge für bestehende Tests: `OptionsScreenOriginalTests` und `PlayerSelectScreenOriginalTests` sagen noch „No DOSBox image of
the options/screen yet“ (Prüfsummen als `[APPROX]`). Die Bilder liegen jetzt vor und sind hier geprüft; die Kommentare liegen
außerhalb der Dateien dieser Spur und bleiben für `marker-abschluss` bzw. `p3-runde-6`.

## 3. Statistik eines Spielers (`s7_20`)

Bereits durch Spur `statistik` geprüft (`StatisticS7Tests.Statistics_of_player_1_match_s7_20`, Review
`docs/reviews/2026-12-14-statistik.md`): Wertung aus `s7-2-schild-vorlauf`, Statistik von Zeile 1; hier mit Originaldaten erneut
ausgeführt – erster Unterschied (160, 100) = Zeiger, 0 Pixel außerhalb. Bestätigt, kein neuer Test.

## 4. Sitzung 8: Vorgehen

- **Wertung, Statistik, Add, Einkauf, SAVE GAME:** der Spielstand wird wie „Load Game“ geladen (`BattleSequence.FromSave`), die
  Bildschirme kommen aus `ScoreBattleFlow` und werden mit Tasten bzw. Klicks wie aufgenommen bedient
  (`tests/BombRedone.UI.Tests/Screens/S8Pictures.cs`). Der Stand hält die Wertung, an der gesichert wurde; da `S` die Wertung
  sofort verlässt (#357 A, im Remake ebenso: `ScoreChoice.Save` → weiter), sind Statistik und Add im Original am geladenen Stand
  aufgenommen – das Remake vergleicht genau diesen Weg. Erlaubt ist nur der Mauszeiger (11 × 16 ab seinem ersten Pixel).
- **Runden:** `RandSeed` vor `O8:0984` aus den Sternen des ersten Rundenbilds (Suche über alle 2^32 Werte nach vier bis fünf
  Sternen in Folge, dann rückwärts bis zum Startwert, dessen `Random(500) + 250` Sterne den ganzen Himmel ergeben – genau ein
  Kandidat je Bild), Reihenfolge, Wind und Startspieler aus dem Bild; die Sätze aus dem Stand davor (`S7Saves.Round`) oder neu.
  Vergleich wie Sitzung 7: alle 64 000 Indizes, DAC der benutzten Farben, Videos mit `S7Pictures.Video`.
- **Ton:** wie `ton.md` §10 (`SoundS7Recording`), mit bekanntem `RandSeed` die ganze Folge (`ton.md` §11).

| Runde | `RandSeed` | Reihenfolge (links → rechts) | Wind | beginnt |
|---|---|---|---|---|
| A Spiel 1 (`s8_02`) | `6C31DA80` | 3, 1, 2 | 56 ← | Player 3 |
| A Spiel 2 (`s8_04`) | `4E169A39` | 3, 1, 2 | 76 ← | Player 2 |
| A Spiel 3 (`s8_05`) | `914E653D` | 2, 1, 3 | 20 → | Player 1 |
| B Spiel 1 (`s8_31`) | `011B3CE6` | 4, 2, 3, 1 | 0 | Player 1 |
| B Spiel 2 (`s8_34`) | `0086DE8E` | 1, 2, 3, 4 | 0 | Player 4 |
| D1 (`s8_46`, `s7-1-ton`) | `48D0BC39` | 2, 1 | 47 → | Player 1 |
| D2 (`s8_59`, `s7-2-schild-vorlauf`) | `A926DEA5` | 1, 2 | 14 ← | Player 1 |
| nach D2 (`s8_64`) | `37907940` | 1, 2 | 180 → | Player 2 |
| E Spiel 1 (`s8_68`) | `FBB3247B` | 2, 1 | 29 → | Player 2 |
| E Spiel 2 (`s8_73`, `s8-3-vorlauf-a`) | `16D871F5` | 2, 1 | 34 ← | Player 1 |
| E Spiel 3 (`s8_83`, `s8-4-vorlauf-b`) | `1DF092FD` | 1, 2 | 33 ← | Player 1 |

## 5. Blöcke A und B – Statistik, Teamstatistik, Add

Tests: `StatisticS8Tests`, `StatusS8Tests`, `MenuScreensS8Tests`, `TeamSetupS8Tests`, `PlayfieldVorlaufS8SessionTests` (Rundenbilder).

- Wertung `s8_06`/`s8_08` (vor dem Sichern und geladen), SAVE GAME `s8_07` nach `S`; Statistik per Taste 1–3 (`s8_09`, `s8_11`,
  `s8_12`) und per Mausklick auf Zeile 1–3 (`s8_13`–`s8_15`, Klick an der Stelle des Zeigers), Wertung nach dem Schließen
  (`s8_10`): pixelgleich bis auf den Zeiger. Treffer und Abschüsse 0, Fatalities 200 stimmen (#357 A: der Stand hat keine
  Treffer, kein Befund).
- Dialog „# TO ADD:“ (`s8_16`–`s8_26`): leer, 1 → 16, 5 → 21, leer → 21, „1 2 3 ← Entf“ → 21, 7 + Esc → 28; Dialog ohne Zeiger
  (Maus aus), Wertung danach mit Zeiger: pixelgleich.
- Teams: Game Options `s8_27`, Menü `s8_28`, Spielerauswahl `s8_29`, Teamaufstellung `s8_30` (Befund §8 Nr. 3), Rundenbilder
  `s8_31`, `s8_34`, Wertung und Teamwertung `s8_35`, `s8_36`, SAVE GAME `s8_37`, nach dem Laden `s8_38`, `s8_39`, Teamstatistik
  Platz 1–4 (`s8_40`–`s8_43`, auch die leeren Plätze 3 und 4 mit „Team 2“, Players 0, Computer YES, „Undefined“), Teamwertung
  danach `s8_44`: pixelgleich. #357 B (Wind None) ändert nichts am Vergleich.
- Spielerauswahl `s8_01`, Rundenbilder `s8_02`, `s8_04`, `s8_05`: pixelgleich.

## 6. Block D – Ton Spiel 2 nach Laden, Einkauf (#312)

Tests: `PlayfieldSoundS8SessionTests`, `ShopS8Tests`, `StatusS8Tests`, `PlayfieldVorlaufS8SessionTests`.

- **D1:** Wertung `s8_45`, Rundenbild `s8_46`, die Bilder vor jedem Schuss (`s8_47`–`s8_55`) pixelgleich; die fünf Videos
  (`s8_48`–`s8_56`) in Reihenfolge, das letzte endet mit dem Todesbild von Player 1 und der Wertung `s8_57`. Ton je Schuss: alle
  gefundenen Töne der fünf WAV in Reihenfolge, kein unerwarteter (Einzelheiten `ton.md` §11). #357 D1 (eine WAV je Schuss)
  ist damit kein Hindernis: Flug, Explosion, Tod und Wertung liegen in der WAV ihres Schusses.
- **D2:** Wertung `s8_58`, Rundenbild `s8_59`, Wertung nach dem Sieg `s8_60` (bis auf die Punkte von Player 2: −23000 statt
  −22000 – der Verlauf der Runde ist nicht aufgenommen, das Remake nimmt sie ohne weitere Änderung als gewonnen), Einkauf
  `s8_61`–`s8_63` pixelgleich, nächstes Rundenbild `s8_64`. **Kauf und Done stumm** (#357 D2): im Original gibt es im Einkauf
  keine Tonstelle (`ton.md` §3, 108 Stellen der Probe), `ShopScreen` hat keine Tonausgabe – gleich, kein Befund.
- #312 „Spiel 3“ der Sitzung 7 bleibt ohne Bild des Felds; seine Lücke (Flugton, Explosion, Tod, Wertung) schließt D1.

## 7. Block E – Vorlauf (#318 Nr. 2) und Menüs

Tests: `PlayfieldVorlaufS8SessionTests`, `StatusS8Tests`, `MenuScreensS8Tests`.

- Game Options `s8_65`, Menü `s8_66`, Spielerauswahl `s8_67`; Rundenbilder `s8_68`, `s8_73`, `s8_83`; Bilder vor den Schüssen
  `s8_69`, `s8_74`, `s8_76` und die Videos `s8_70`, `s8_75`, `s8_77` (Todesbild, letzte Rahmen = Wertung `s8_71` bzw. `s8_78`);
  Wertungen und SAVE GAME `s8_71`, `s8_72`, `s8_78`, `s8_79` aus `s8-3`/`s8-4`; Einkauf `s8_80`–`s8_82`: pixelgleich.
- Die Vorlauf-Bilder der Sitzung 7 (`s7_17`–`s7_19`, `s7_49`–`s7_52`, `s7_82`, `s7_83`, `s7_109`) haben weiterhin keinen Stand
  ein Spiel vor dem Speichern; geprüft ist dafür derselbe Ablauf (neuer Spielstart, Wertung, Speichern, Einkauf, nächste Runde)
  mit den Ständen der Sitzung 8. Rest von #318 Nr. 2 damit begründet.

## 8. Block C – Tastenübersicht, Strg+Q, `BOMB DEBUG`; Befunde

Tests: `KeyHelpS8Tests`, `KeyHelpQuitRotationS8Tests`, `GameFlowQuitRotationS8Tests` (Desktop), `MenuScreensS8Tests`,
`TeamSetupS8Tests`.

- Übersicht für Maus-, Tastatur- und Computerspieler (`s8_91`, `s8_95`, `s8_100`) über dem Bild davor (`s8_90`, `s8_94`,
  `s8_99`) bitgleich, F1 in der Übersicht ändert nichts (`s8_96`), Schließen gibt das Bild davor zurück (`s8_93`, `s8_98`
  gleich `s8_90`, `s8_94`); beim Computer ist Zeile 0 (Kopfzeile, von der Übersicht nicht bedeckt) neuer als `s8_99`. In den
  Videos `s8_92`, `s8_97`, `s8_101` bleibt die Palette, solange die Übersicht steht (Rotation aus).
- Menü vor/nach F1 (`s8_86`, `s8_87`) gleich und pixelgleich; F1 in der Wertung wirkt wie jede Taste (`s8_107` → `s8_108`).
- Strg+Q: Abfrage `s8_105` über `s8_103` bitgleich, N gibt `s8_106` zurück; im Video `s8_104` wechselt die Palette (20
  verschiedene in 392 Rahmen).

**Befunde (Code ↔ Aufnahme, belegt; 1–4 mit rotem Test behoben, 5 nur Doku):**

1. **Palettenrotation in der Strg+Q-Abfrage läuft weiter** (#357 C; Video `s8_104`; `U431:0C98` ohne `UC79:001E`,
   `tastenhilfe.md` §4). Vorher stand sie (`[APPROX]`). Fix: `KeyHelpKeyScreen` (Parameter `rotate`), `GameFlow` gibt die
   Rotation der Runde weiter. Außerhalb einer Runde (Strg+Q nach F10) steht sie weiter (`[APPROX]`).
2. **„Game Aborted......“ hellgrau** (`s8_109`: Farbe 170, 170, 170 = Attribut 7); vorher Farbe 8 nach der Probe. Fix:
   `KeyHelpQuitScreen.AbortMessage`.
3. **Teamaufstellung auf dem Menüpuffer** (`s8_30`): außerhalb der Tafel steht der Puffer `DS:E5BC`, nicht die Kästen der
   Spielerauswahl. Fix: `PlayerSelectScreen` kopiert den Puffer vor der Teamaufstellung (welche Stelle des Originals das tut,
   ist nicht untersucht, `[APPROX]`).
4. **Rohr der Panzer in der Teamaufstellung 7 Pixel** (`s8_30`): Real48 wie `Playfield.BarrelOffset`, vorher `double` mit 8
   (`[APPROX]`). Fix: `PlayerSelectTeamScreen.DrawTank`; Prüfsummen in `PlayerSelectTeamScreenOriginalTests` und die Form in
   `PlayerSelectTeamScreenTests` angepasst.
5. **`CYCLER`/`TITLE` bei `BOMB DEBUG` zeigen Text** (#357 C, `s8_125`, `s8_126`): nur die Beschreibung in `tastenhilfe.md` §5
   war falsch; `DEBUG` ist nicht nachgebaut (R6-B1 = C), kein Code.

## 9. Nicht verglichen (begründet)

| Bild | Grund |
|---|---|
| `s8_03`, `s8_32`, `s8_33` | Wertung nach Spiel 1 ohne Stand; der Rundenverlauf ist nicht aufgenommen |
| `s8_84`, `s8_85` | Titel vor/nach F1: im Original gleich; im Remake sind die Jederzeit-Tasten außerhalb der Runde aus (`KeyHelpKeyScreenTests`) |
| `s8_89` | Rundenbild Block C: der Computer hat das Rohr vor dem Bild schon gedreht (Kopfzeile „Angle 57“); Intelligenz nicht nachgestellt |
| `s8_90`, `s8_94`, `s8_99`, `s8_103` | nur als Bild unter der Übersicht bzw. Abfrage benutzt (Runde nach Zügen ohne Aufzeichnung) |
| `s8_110`–`s8_127` | DOS-Prompt und `BOMB DEBUG` (nicht nachgebaut, R6-B1 = C); Texte in `tastenhilfe.md` §5 |

Für eine Teilsitzung 9 bleibt nichts zwingend offen; wünschenswert wären nur: Wertung nach Spiel 1 mit Stand (je ein `S` nach
der ersten Runde in A/B) und ein Rundenbild einer Computerrunde vor dem ersten Zug des Computers.
