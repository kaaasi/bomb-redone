# Bildvergleich Sitzung 8 und Reste aus Sitzung 7 (Spur `abgleich-s8`)

Vergleich der DOSBox-Aufnahmen mit dem Remake. Bilder und Spielstände liegen nur im Referenz-Repo (`bilder/runde-1/`,
`AGENTS.md` 2.1); die Tests lesen sie mit `[GameDataFact]` aus `~/referenz`.

**Stand 14.12.2026:** Sitzung 8 ist noch nicht aufgenommen. Dieser Stand deckt nur die Teile ohne Sitzung 8 ab (Go Nutzer
14.12.2026): #318 Nr. 2, soweit mit vorhandenen Bildern möglich (§2), und die Statistik eines Spielers gegen `s7_20` (§3).
Offen (§4): alles, was Sitzung 8 braucht.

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

## 4. Offen – wartet auf Sitzung 8

- Statistik eines Teams, Dialog „Add“, Tastenübersicht (F1) gegen die Bilder der Sitzung 8.
- #312: Ton Spiel 3 mit Rundenbild und Einkauf (Gegenprobe in `ton.md`).
- #318 Nr. 2, zweiter Teil: Vorlauf-Bilder `s7_17`–`s7_19`, `s7_49`–`s7_52`, `s7_82`, `s7_83`, `s7_109` (Stand ein Spiel vor dem
  Speichern fehlt; mit den Ständen der Sitzung 8).
