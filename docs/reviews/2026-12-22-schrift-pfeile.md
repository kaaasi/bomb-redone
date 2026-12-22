# Review: schrift-pfeile (PR #414) – Erstreview

- **Reviewer:** Claude Code (Opus 5.6), geplanter Lauf „Bomb R7 schrift-pfeile – Erstreview“, ohne Mitarbeit am PR
- **Geprüfter Stand:** Base `c88f3ef014ca7470b4892657e8668d02bb2cd580` · Head `303a7049672d2b38888c4e155c6db2dcf3e6df90`
  (Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer)

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Der Fehler aus #412 ist behoben: Mit der Ersatzschrift sind die Pfeile für Wind und Schussrichtung
sichtbar und zeigen in die richtige Richtung. Die Zeichen 26/27 sind nicht mit denen der DOSBox-Schrift identisch, weitere Codes
außerhalb 32–126 zeichnet das Spiel mit dieser Schrift nicht. Alle drei Läufe sind bestanden. Zwei P3, nicht blockierend.

## 2. Befunde

**P3-1 Kein Test bindet die Richtung der eigenen Zeichen.**
[`PlayfieldScreenTests.cs` Z. 82–90](https://github.com/kaaasi/bomb-redone/blob/303a7049672d2b38888c4e155c6db2dcf3e6df90/tests/BombRedone.UI.Tests/Screens/PlayfieldScreenTests.cs#L82-L90)
prüft nur „sichtbar“ und „verschieden“. Beleg: Zeilen 0x1A und 0x1B in `BitmapFontSubstitute.cs` vertauscht und `Sha256` angepasst,
dann `dotnet test` für `Formats.Tests` und `UI.Tests` mit `BOMB_REQUIRE_GAMEDATA=1`: 236 und 991 bestanden, 0 fehlgeschlagen. Die
Pfeile zeigen dann falsch herum. Vorschlag: Lage der Spitze prüfen (Punkte der Zeilen 1 und 6 bei 26 rechts, bei 27 links der Mitte).

**P3-2 `BOMB.CFG` steht zu Unrecht in der Liste der Restlücken.**
[`docs/formate/schriften.md` Z. 108–112](https://github.com/kaaasi/bomb-redone/blob/303a7049672d2b38888c4e155c6db2dcf3e6df90/docs/formate/schriften.md#L108-L112)
und PR-Text nennen eine von Hand veränderte `BOMB.CFG` als Quelle anderer Zeichen. Beleg: `grep -n string
src/BombRedone.Formats/GameConfig.cs` findet als Text der 45 Byte großen Datei nur die Versionskennung, und die wird nur verglichen.
Betroffen sind nur Spieler- und Teamnamen aus veränderten Spielständen. Reine Doku.

## 3. Ausgeführte Prüfungen

| Lauf (`tools/pruefen.sh`, SDK 10.0.402) | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3424 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2837 | 0 | 275 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2837 | 587 | 0 |

**Gegenbeispiel #412 und Mutationen** (temporäre Kopie, Tests von `Formats` und `UI` mit Originaldaten):

| Eingriff | Ergebnis |
|---|---|
| Zeichen 26/27 leeren, Prüfsumme angepasst | rot: `EveryDrawnCodeOutsidePrintableAsciiHasPixels` (26, 27), `Wind_arrows_of_the_substitute_font_are_visible_and_differ` |
| `WindLeft`/`WindRight` vertauschen | rot: Referenzbildtests, u. a. `Screen_with_header_and_weapon_bar_matches_the_original` |
| Zeichen 26/27 vertauschen, Prüfsumme angepasst | **grün** (P3-1) |

**(1) Herkunft.** Bytevergleich mit `dosbox-0.74-3-vga-8x8.bin`: 26 ist dort `00180cfe0c180000`, hier `00080cfefe0c0800`; 27 dort
`003060fe60300000`, hier `002060fefe602000`. Kein Zeichen der DOSBox-Schrift hat eine dieser Bitfolgen. Der Diff ändert
in der Tabelle nur diese zwei Zeilen; der Satz in `THIRD-PARTY-NOTICES.txt` passt dazu. Dass nicht nachgezeichnet wurde, ist eine
Angabe des Bearbeiters.

**(2) Gezeichnete Codes.** `GraphText.DrawBitmap` ist die einzige Stelle, die `BitmapFont` auf den Bildschirm bringt; `BossFont`
bildet daraus nur `C:\>`. Probe: jeden dort gezeichneten Code mitgeschrieben, alle `UI.Tests` mit Originaldaten, rund 162 000
Zeichen: außerhalb 32–126 nur 26 und 27, Aufrufer `PlayfieldScreen.DrawHeader`, `PlayfieldTurnView.TurnStarted` und `DrawDirection`;
`Desktop.Tests` ebenso. Dazu alle Aufrufer gelesen: Spieler- und Teamnamen nehmen nur 32–125 an, Spielstandnamen nur Ziffern und
Buchstaben, die Startprüfung ersetzt anderes durch `?`. Die Linie `─` in `ScoreResults` ist Konsolentext ohne diese Schrift.

**(3) Richtung.** Gerendert mit der Ersatzschrift: `Arrow(−1)` zeigt nach links, `Arrow(+1)` nach rechts. `BOMB.EXE 0x16454`
(`DS:0064`) enthält `1B 18 1A`, also 27 für −1 und 26 für +1. Das passt zum Spielkern: Rohr nach `X + dx · Direction`
(`Playfield.cs` Z. 364), Wind > 0 erhöht `vx` (`BallisticShot.cs` Z. 172). Wind 0 → Pfeil rechts wie im Original (`O4:468A`:
`cmp [E8A2], 0`, `jl`).

**CI** auf dem Head: `build` erfolgreich. **Nicht geprüft:** Darstellung im fertigen Release-Paket unter Windows.
**Akzeptierte `[APPROX]`:** eigene Zeichen 26/27 weichen von der DOSBox-Schrift ab (erwartet offen, bestätigt).
