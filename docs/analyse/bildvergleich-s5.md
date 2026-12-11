# Bildvergleich Sitzung 5, Blöcke C und D (Spur `bilder-s5`)

Vergleich der Aufnahmen `s5_36`–`s5_124` (Referenz-Repo `bilder/runde-1/`, README „Sitzung 5, Blöcke C und D“) mit dem Remake,
Punkte 6–12 der Sitzung 4. Bilder und Videos liegen nur im Referenz-Repo (`AGENTS.md` 2.1); die Tests lesen sie mit
`[GameDataFact]` aus `~/referenz/bilder/runde-1`.

## 1. Vorgehen

- **Runde nachstellen** (`tests/BombRedone.UI.Tests/Screens/PlayfieldS5Session.cs`, `S5Round`/`S5Session`): Optionen
  `standard.CFG` (= Voreinstellungen von `BOMBCFG.EXE`), Sätze in der Reihenfolge der Runde (Kontonummern von links), Waffe je
  Satz zu Rundenbeginn, Startzähler +72h, Bestände der Schummeltaste (W, G, D: Waffen 999, Herb/Vick 10, Abwehr 1000) und – wo
  die Bilder es eingrenzen – der Rest des Schilds aus früheren Runden; `RandSeed` vor `O8:0984`. Frühere Runden werden nicht
  nachgespielt. Die Züge laufen wie in `S4Session` über Tasten durch `TurnSession` und `RoundPlay`.
- **Startwert aus dem Bild:** Bei Hintergrund RND und Stars liefern die Sterne `RandSeed`: Suche über alle 2^32 Werte vor
  `Random(500)`, je Wert die ersten vier Sterne, die im Himmel liegen (Pixel muss die Sternfarbe haben). Wie bei `s4_15`
  ([feld.md](feld.md) §11) trifft die Suche zuerst falsche Anfänge, deren `Random(500)` die Farbe eines echten Sterns ist; den echten
  Anfang legen das Ende der Sterne (dort folgen `Random:Real`, `Random(2)` und `Random(150)` = Randhöhe) und `Random(9)` = 1 davor
  fest. Danach `Playfield.Build` gegen das Feld (8, 28)–(312, 192).
- **Schüsse aus den Spuren:** Je Schuss alle 91 Winkel × 2 Richtungen × 11 Kräfte (0..1000 in 100er-Schritten; die Kraft ändert
  sich in der Aufnahme nur um 100, README) mit `BallisticShot.Fire` auf frischem Feld fliegen lassen und die Flugpunkte gegen die
  Spurfarben 98/99 des Bildes zählen; neue Spuren gegenüber dem vorigen Bild bestimmen den Schuss. Die gefundene Folge wird dann
  im Test über Tasten gespielt und mit dem ganzen Bild verglichen.
- **Vergleich:** alle 64 000 Bildindizes und der DAC aller benutzten Farben; DAC 30..49 (Stars rotieren) nur als Drehung des
  Remake-Puffers, weil das Bild die Stellung des Rotors nicht festlegt.

## 2. C6 Krater (`s5_53`–`s5_60`), Teil 1

Partie A, Runde 2, zwei Menschen. Satz 1 = „Player 2“ (links, grün), Satz 2 = „Player 1“ (rechts, rot).

- **Startwert:** `RandSeed` vor `O8:0984` = **`9809F9FE`**: Hintergrund RND → `Random(9)` = 1 (Stars, **nicht Static** wie im
  README vermerkt), 701 Sterne, Randhöhe 55, Panzer x = 37 und 278, Wind 12 →, Startspieler Satz 1 (Startzähler: Player 1 begann
  Runde 1). `s5_53` ist damit **pixelgleich** (ganzer Bildschirm, DAC).
- **Bestände:** Beide Spieler haben in Runde 1 geschummelt (W, G, D). Belege: Ohne Repulser bei Player 1 biegt die 45°/400-Spur
  von Player 2 nahe Player 1 nicht ab (29 Pixel in `s5_54`), ohne Schild verliert Player 1 einen Punkt Men (Selbsttreffer
  `O4:01BD`, Kopfzeile von `s5_54` zeigt 100). Player 2 hält noch CRI 20/D (Feld 11) aus Runde 1, Player 1 den Incinerator.
- **Schüsse** (alle mit Incinerator außer Hand Grenade): Player 2 45° → 200 (Krater, `s5_54` „Zielversuch 45/200“), Player 1
  45° ← 300, Player 2 45° → 300, Player 1 60° ← 300, Player 2 45° → 400 (`s5_54`); Player 1 70° ← 300, Player 2 70° → 300 (Krater
  neben sich, `s5_55`); Player 1 zielt 88° ← 100 (`s5_56`) und schießt neben sich (`s5_57`, Men 100: der Schild nimmt den
  Treffer); Player 2 Hand Grenade 88° → 100 neben sich (`s5_58`); Player 1 zielt die 20 Kiloton Nuke (`s5_59`). **`s5_54` bis
  `s5_59` pixelgleich** (ganzer Bildschirm, DAC). Die Reihenfolge 300 vor 400 legt `s5_54` fest (spätere Spur überdeckt die frühere).
- **Schild von Player 1:** unbekannter Rest aus Runde 1, von den Bildern auf **401..808** eingegrenzt (≥ 401: Men 100 nach dem
  Incinerator in `s5_57`; ≤ 808: die Nuke tötet, `s5_60`/`s5_61`). Test `The_shield_of_Player_1_is_bounded_by_the_pictures`.
- **`s5_60` (Video, nur außerhalb der Tests geprüft):** Die Bilder des Videos lassen sich mit `ffmpeg` (ZMBV → `pal8`, Indizes
  unverändert; Bild 0 = `s5_59`) entnehmen. 20 Videobilder während Flug und Explosion der Nuke stimmen **exakt** mit Bildern des
  Remakes überein (Rahmen `ShotFrame`), die übrigen fallen zwischen zwei Rahmen. Der Tod von Player 1 kommt wie im Original; das
  **Bild nach dem Tod weicht ab** (180 Pixel in x 237..308, y 91..132: im Original bleiben Erdbrocken der Todesexplosion stehen).
  Ursache offen: Die Todesexplosion (`Random(7)`) und der Erdrutsch danach hängen am `RandSeed`, und der hängt an der Zahl der
  `Random:Real` in `Damage.Apply` (Repulser-Probe bei aufgebrauchtem Schild) und damit an den unbekannten Resten von Schild und
  Repulser aus Runde 1. Schild 601..807 gibt 180 Pixel, 401..599 rund 860; eine Suche über Repulser 1..400 (Schild 700) fand
  höchstens 28 Pixel Abstand, keinen Gleichstand. Kein Befund am Remake belegt; Restlücke.

## 3. C7 Erdrutsch (`s5_102`–`s5_112`), Teil 1

Partie B, Runde 1, zehn Menschen (KEYBOARD, `s5_103`), Optionen `standard.CFG` mit Crumble 100 % (`s5_102`; Tanks Fall YES ist
Voreinstellung). Test `PlayfieldLandslideS5SessionTests`.

- **Sätze:** Reihenfolge aus den Farben DAC 20..29 von `s5_104` (19 + n = 63 div Teiler des Spielers, `Playfield.ColorDivisors`):
  Player 4, 5, 10, 9, 3, 8, 7, 2, 1, 6. Neue Partie: kein Schummeln, Startzähler 0, Waffe je Satz Standard Incinerator
  (`RoundGame.InitializeRecords`; im Bild rot = Feld 2, Lead Ball und Hand Grenade weiß).
- **Startwert:** Hintergrund mit Farbverlauf (RND → `Random(9)` = 2): die neun Stützwerte aus DAC 30..59 geben über
  `SeedSearch.GradientSeeds` die unteren 22 Bit von `RandSeed` vor U431:000C; einen Schritt zurück und mit Randhöhe (x = 11) und
  ganzem Feld gefiltert bleibt genau **`518A395D`** vor `O8:0984`. Wind 35 ←, Player 4 beginnt, Winkel 75 und Kraft 200 wie im Bild.
- **Züge:** Player 4 zielt 88° → 100 (`s5_105`) und schießt unter sich (Video `s5_106`, Tod); Player 5 ebenso (`s5_107`, Video
  `s5_108`: der Hang rutscht, Player 5 und Player 10 sterben, Player 9 fällt auf Men 92); `s5_109` ist der Zugbeginn von Player 9;
  Player 9 zielt 10° → 920 (`s5_110`, höchste Kraft = 10 × Men). **`s5_104`–`s5_110` pixelgleich** (ganzer Bildschirm, DAC;
  DAC 30..59 als Fenster des Rotorpuffers).
- **`s5_112`:** Das Bild entstand mit dem Ende des Videos `s5_111` **mitten in der Todesschleife**: Nach dem Schuss rutscht das
  Plateau, Player 3, Player 8 und Player 7 (Sätze 5, 6, 7) sterben in Satzreihenfolge, jeweils mit Namen in der Kopfzeile
  (`O4:4BB8`). Das Bild ist **pixelgleich** zum Bildschirm nach dem Tod von Player 7 (Kopfzeile „Player 7“, Men 92 aus dem Zug
  von Player 9). Player 9 (Satz 4, unten am Boden) stirbt im Remake erst im zweiten Durchgang der Schleife, nach dem Video; das
  Video belegt das nicht mehr. Kein Befund am Remake.
- **`s5_102`, `s5_103`:** nur Belege für Optionen und Spielerauswahl (Mauszeiger im Bild), nicht verglichen; die Bildschirme
  selbst prüfen `OptionsScreenOriginalTests` und `PlayerSelectScreenOriginalTests`.
- **Videos `s5_106`, `s5_108`, `s5_111`:** noch nicht als Test (ZMBV-Leser, siehe unten).

## 4. Offen (folgende Teile)

- `s5_60` als Test: braucht einen ZMBV-Leser für die Tests (die CI hat kein `ffmpeg`, Bilder nur lokal); mit ihm auch die Videos
  von C7, C8 (CRI, Sonic) und D12.
- C8–C10, D11, D12.
