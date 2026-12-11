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
- **Videos** (`tests/BombRedone.UI.Tests/Screens/S5Video.cs`): eigener Leser für AVI/ZMBV (8 Bit, zlib, ein Strom je
  Schlüsselbild, Palette als XOR-Delta, leerer Block = Bild wiederholt), geprüft gegen `ffmpeg -i <avi> -pix_fmt pal8` an allen
  903 Bildern von `s5_111` (Indizes und Palette gleich); synthetischer Test ohne Originaldaten `S5VideoTests`. Vergleich
  (`S5VideoMatch`): Rahmen und Feld (8..312 × 28..192, nur Indizes) jedes Videobilds gegen die Bildschirme, die das Remake an
  jedem Bildpunkt von Core (`ShotFrame`) und jedem Punkt der Rundenschleife durchläuft, in Reihenfolge. Videobilder ohne Partner
  entstanden, während das Original zwischen zwei solchen Punkten zeichnete (Teilschritte eines Flugtakts, Todesbilder, die
  zwischen zwei Bildpunkten viel zeichnen).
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
  Incinerator in `s5_57`; ≤ 808: die Nuke tötet, `s5_60`/`s5_61`). Test `The_shield_of_Player_1_is_bounded_by_the_pictures`;
  das Todesbild im Video engt auf **601..808** ein (nächster Punkt). Die Tests der Standbilder laufen mit 700 (alle Bilder bis
  `s5_59` sind für 401..808 gleich).
- **`s5_60` (Video, Test `Video_s5_60_shows_the_death_picture_for_a_shield_of_601_to_808`):** Bild 0 = `s5_59`. Flug,
  Explosion und **Todesbild** von Player 1 gleichen dem Remake (343 Videobilder mit Partner, das letzte am Ende des Todesbilds),
  aber nur mit einem Schildrest **≥ 601**: darunter verschieben die `Random:Real` der Repulser-Probe in `Damage.Apply` den
  `RandSeed`, `Random(7)` wählt ein anderes Todesbild. Der Schild ist damit auf **601..808** eingegrenzt. Das **Feld nach dem
  Todesbild weicht ab** (Videobild 435, letztes vor der Wertung: 180 Pixel in x 237..308, y 91..132; im Original bleiben Erdbrocken
  der Todesexplosion stehen).
  Ursache offen: Crumble und Fallen danach hängen am `RandSeed`, und der hängt an der Zahl der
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
- **Videos** (`PlayfieldVideoS5SessionTests`): jedes beginnt mit dem Bild davor (`s5_105`, `s5_107`, `s5_110`), `s5_108` endet
  mit `s5_109`. `s5_106`: 736 von 762 Videobildern gleichen Bildschirmen des Remakes in Reihenfolge, bis zum letzten (Flug,
  Krater, Todesbild von Player 4). `s5_108`: 465 von 902 (Flug, Erdrutsch, Todesbilder von Player 5 und Player 10, Ende =
  Zugbeginn Player 9). `s5_111`: 348 von 903 (Flug, Todesbilder von Player 3 und Player 8, Video endet im Todesbild von Player 7).
  Videobilder ohne Partner liegen zwischen zwei Bildpunkten (Abschnitt 1). Kein Befund.

## 4. C8 Waffen 2–18 (`s5_36`–`s5_50`, `s5_58`, `s5_62`–`s5_70`), Teil 2

Test `PlayfieldWeaponsS5SessionTests`; `s5_58` (Hand Grenade) gehört zu C6 (Abschnitt 2).

- **Partie A, Runde 1:** Startwert **`A248AF77`** aus dem Farbverlauf von `s5_37` (RND → `Random(9)` = 7, Rectangles; Feld bis auf
  Krater und Spur gleich). Neue Partie: beide mit Standard Incinerator, Startzähler 0, Player 1 (Satz 2, rechts) beginnt, Wind 21 →.
- **Schummeln im Zug** (`S5Session.Cheat`: Einfg + Entf, W, G, D, Einfg + Entf): Player 1 vor seinem ersten Schuss (`s5_36`,
  Panzerinfo mit Taste 2), Player 2 erst in seinem ersten Zug – die Waffenleiste von `s5_37` (Zug Player 2) zeigt noch den Bestand
  ohne Schummeln, mit Schummeln von Anfang an weichen DAC 102..119 ab.
- **Schüsse** (alle 75°, Feld n = Waffe n − 1): Player 1 Incinerator ← 200 (`s5_37`), Player 2 Mark II → 200 (`s5_38`), Player 1
  20 Kiloton Nuke ← 300 (`s5_39`; `s5_40` Panzerinfo Player 1: 998), Player 2 5 Megaton Nuke → 300 (`s5_41`), CRI 4/D ← 300
  (`s5_43`), CRI 8/D → 300 (`s5_45`), CRI 20/ND ← 300 (`s5_47`), CRI 20/D → 300 (`s5_49`), Player 1 Hand Grenade ← 300
  (`s5_50`, README „unsicher“: Winkel und Kraft wie zuvor, das Bild bestätigt es). **`s5_36`–`s5_50` pixelgleich** (ganzer
  Bildschirm, DAC; Men bleibt 100, die Schilde nehmen alles).
- **Videos der CRI** (`s5_42`, `s5_44`, `s5_46`, `s5_48`): 779 von 923, 616 von 1131, 1666 von 1895, 1852 von 1946 Videobildern
  gleichen Bildschirmen des Remakes in Reihenfolge, jeweils bis zum letzten.
- **Partie A, Runde 3:** Startwert **`FE2353D8`** aus `s5_62` (Circles); jetzt Player 1 Satz 1 (links, DAC 20 rot) und am Zug, Wind
  44 ←, Waffe je Satz die zuletzt geschossene (Player 1 20 Kiloton Nuke: rotes Feld 4; Player 2 Hand Grenade), Startzähler je 1.
  Schild Player 1 = 0 (in Runde 2 durch die Nuke aufgebraucht), Player 2 unbekannt (kein Schuss trifft einen Panzer).
- **Schüsse** (alle 75° mit 200): Sonic Blaster → (`s5_64`, Video `s5_63`: 859 von 923 Videobildern mit Partner, bis zum letzten),
  Ball o Dirt ← (`s5_65`), Mark II → (`s5_66`), Compressed ← (`s5_67`), Super-Compressed → (`s5_68`), Explosive Dirt gewählt
  (`s5_69`) und ← geschossen (`s5_70`). **`s5_62`–`s5_70` pixelgleich.** Kein Befund.
- **`s5_51` (Mass Kill, Strg+M):** Dem Remake fehlte Mass Kill – **Befund, in Teil 4 behoben** (Abschnitt 6).

## 5. C9 Laser, C10 MIRV (`s5_71`–`s5_90`), Teil 3

Test `PlayfieldLaserMirvS5SessionTests`; Partie A, Runde 3 nach den Schüssen von C8. Reihenfolge der Aufnahme nach Uhrzeit: `s5_71`–`s5_73`,
`s5_76`–`s5_78`, `s5_74`, `s5_75`, `s5_79`, `s5_80`, dann die übrigen.

- **Laser 200** (Player 1, 15° →): `s5_71` pixelgleich; `s5_72` (nur Funke am Rohr) ist ein Bild der Ladefarbfolge, in dem Farbe
  254 = (63, 45, 0) ist – pixelgleich samt DAC; `s5_73` (Erdkugel rutscht, Zug Player 2) pixelgleich. Laserbestand danach 799.
- **MIRV-Dialog:** `S5Session.NextMirv` fährt den Dialog `O4:13D4` mit ↓ und Enter. **Befund (behoben):** Solange ein Fenster das
  Feld deckt, übernahm `PlayfieldTurnView.Refresh` auch den DAC nicht; die Markierung der gewählten Zeile (DAC 130..134 =
  (63, 22, 22) bzw. (0, 0, 44)) blieb schwarz. Roter Test `PlayfieldWindowDacS5Tests` (synthetisch), Fix: `PlayfieldScreen.RefreshDac`
  auch bei offenem Fenster. Danach `s5_76`, `s5_77` (Random, Impact) und `s5_78` (Einschlag) pixelgleich samt DAC.
- **Laser 799** (Rest): Strahl durchs Gelände auf Player 2. **Schild von Player 2** (Rest aus Runden 1 und 2) = **797**: 281
  Schritte des Strahls am Panzer nehmen je 3, Men 100 → 54 (`s5_75`) lässt 843 − 46 (Test mit 796/797/798). `s5_74` entstand
  während des Erdrutschs nach dem Strahl: alle Spalten, die der Erdrutsch nicht berührt, gleich dem Remake, Kopfzeile und DAC gleich;
  `s5_75` pixelgleich.
- **MIRV Horizontal:** `s5_79` (Auswahl) pixelgleich; `s5_80` bis auf **ein Pixel** gleich: (227, 3) im „i“ von „Direction“ ist im
  Original schwarz. **Ursache belegt (Teil 4):** Ein MIRV-Teil, der über dem Feld endet, wird in `O4:2D0D–2E3A` (Zweig „Punkt
  zurücknehmen“, `0 < x < 320`, `0 < y < 200`) aus dem Hintergrundpuffer `DS:E5C0` als Kreuz zurückgeschrieben; der Puffer ist in der
  Kopfzeile schwarz. Core (`MirvShot`, gleicher Zweig) schreibt das Kreuz um (228, 3) in seinen Puffer – mit einer Markierung in den
  Zeilen 0..27 nachgewiesen: genau (228, 2), (227..229, 3), (228, 4) werden 0; im Original weichen davon nur (227, 3) ab, die übrigen
  sind dort ohnehin schwarz. Das UI übernimmt aber aus Core nur das Feld (`PlayfieldScreen.RefreshField`), die Kopfzeile zeichnet es
  selbst. Optionen waren (A) Core meldet Schreibzugriffe außerhalb des Felds, (B) Kopfzeile in Core's Puffer zeichnen, (C) `[APPROX]`.
  **Entscheidung Nutzer B (R4-B3), umgesetzt (Fortsetzung 3):** `PlayfieldScreen` zeichnet Kopfzeile, Waffenleiste, Wandbeschriftung
  und Fenster in `Playfield.Screen` (ein gemeinsamer Bildschirmspeicher wie A000h; der Hintergrundpuffer bleibt ohne BGI-Texte),
  `RefreshField` übernimmt nur noch den DAC. **`s5_80` pixelgleich** (roter Test 3ba1d61). Folgen: Pixel, die Core bei offenem
  Fenster schreibt, erscheinen über dem Fenster (wie auf der VGA; `PlayfieldWindowDacS5Tests`); die Sichtlinien der Computer
  (`PlayfieldComputerSicht`) werden vor jedem Weiterlaufen von Core vollständig zurückgeschrieben (Runde mit Riflemen endet wie
  Core allein, `PlayfieldRoundScreenTests`).
- **`s5_81`–`s5_90`:** Vor `s5_81` liegen nicht aufgenommene Schüsse (README: `bomb_088`–`094`, darunter zwei CRI 8/D statt MIRV);
  das Feld ist nicht nachstellbar. Verglichen wird nur der Dialog: Kasten 100..220 × 65..135 und DAC 130..134 von `s5_81` (Vertical),
  `s5_83` (+ 4 Way), `s5_85` (X 4 Way), `s5_87` (Simultaneous), `s5_89` (None) gleich. Die Einschläge `s5_82`, `s5_84`, `s5_86`,
  `s5_88`, `s5_90` sind nicht verglichen (Gelände unbekannt).
- **Laser ohne Schild** (Test `PlayfieldLaserB3S5SessionTests`): Partie B, Runde 3 nach den zwei Mass-Kill-Runden. Startwert
  **`ED8D14C0`** aus dem Farbverlauf von `s5_121` (RND → `Random(9)` = 4, Spreading; nur das Rohr von Player 5 weicht vom frischen
  Feld ab). Sätze aus DAC 20..29: Player 10, 2, 5, 4, 3, 8, 7, 1, 6, 9. Vorgeschichte ohne Mass Kill nachgestellt: Punkte aus `s5_118`
  (nichts ausgegeben, Cash = Score in `s5_119`/`s5_120`), Incinerator 29 bei Player 4, 5, 9 (je ein Schuss in Runde 1), Waffe aller
  Sätze Incinerator, Startzähler Player 6 = 1 aus Runde 1; wer Runde 2 begann, ist unbekannt, ändert den Start aber für jeden
  Satz außer Player 5 nicht (Theorie im Test). Wind 18 →, Player 5 beginnt. Player 5 schummelt im Zug nur W. **`s5_119`–`s5_121`,
  `s5_123`, `s5_124` pixelgleich** (Panzerinfo Player 5 und 4, Laser 49° → 900, nach dem Strahl: Player 4 tot, linker Hang
  abgerutscht, Player 3 am Zug; Panzerinfo Player 4 „Men: XXX“). Video `s5_122`: beginnt mit `s5_121`, endet mit `s5_123`, 502
  von 700 Videobildern gleichen Bildschirmen des Remakes in Reihenfolge, bis zum Ende des Todesbilds von Player 4. Was Player 9
  in `s5_115` kaufte, zeigen diese Bilder nicht. Kein Befund.

## 6. D11 Lenkung, D12 Blitz, Mass Kill, Wertung (`s5_51`, `s5_52`, `s5_61`, `s5_91`–`s5_101`, `s5_113`–`s5_118`), Teil 4

- **Befund Mass Kill (behoben):** Strg+M fehlte. Original: Der Tastaturhandler ruft für jede Taste `UC02:0349` (eingetragen bei
  `BOMB.EXE 0x019D7`); `UC02:03F9` (`0x0DAB9`) löscht bei gehaltener Strg das M der Tastentabelle (`DS:455C`) und ruft die Abfrage
  `U431:0A6F` (`0x0641F`): Bildschirm nach `DS:E5BC`, Bar (85, 75)–(235, 125) schwarz, Rahmen (85, 75)–(235, 125) und
  (87, 77)–(233, 123) in Farbe 13, drei Zeilen in Farbe 15 mittig bei y 84, 100, 116 (Schrift der Runde, die mittlere Zeile ragt
  über den Kasten), dann warten auf Y (`DS:453F`) oder N (`DS:455B`); Y ruft `U431:0A04` (`0x063B4`): +23h := 0 für die Sätze
  1..`DS:47DA`. Sonst ändert sich nichts: Der Zug läuft weiter, nach dem nächsten Schuss nimmt niemand Flächenschaden, die
  Todesschleife findet niemanden, `CheckEnd` beendet die Runde ohne Sieger. Roter Test `PlayfieldMassKillS5Tests` (synthetisch,
  2caa710), Fix: `RoundPlay.MassKill`, `PlayfieldMassKillQuery`, `PlayfieldTurnView.ShowMassKill`/`CloseMassKill`, Abfrage in
  `PlayfieldRoundScreen` (Scancodes `Ctrl`, `RightCtrl`, `M`, `Y`, `N` in `Scancode`). `[APPROX]`: nur während eines Zugs (zwischen
  zwei Zügen hat Core die Schleife schon durchgerechnet), nicht in Menüs und Einkauf; ausgelöst beim Drücken statt über die
  gelöschte Tabellenstelle. **Desktop** (Fortsetzung 3, nach Merge von #273): `DesktopGame` meldet linke und rechte Strg, M, Y und
  N als gehaltene Tasten; wie die übrigen Buchstaben nach Tastencode (deutsche Belegung: Y ist die mit Y beschriftete Taste, im
  Original Scancode 15h = beschriftet Z).
- **`s5_51`** (Abfrage über dem Zug von Player 2 nach den Schüssen von C8) **pixelgleich** samt DAC; mit Y und einem Schuss endet die
  Runde ohne Tod, **`s5_52`** (Status nach Spiel 1: 0 Wins, Score 0) **pixelgleich** bis auf den Mauszeiger.
- **`s5_61`:** Runde 2 von Partie A (C6) bis zum Ende: die Nuke tötet Player 1 (−1000), Player 2 gewinnt (+2000, 1 Win);
  **pixelgleich** bis auf den Mauszeiger.
- **Partie B, Runde 1 zu Ende (`s5_113`, `s5_114`, `s5_115`):** Nach `s5_112` stirbt Player 9 im zweiten Durchgang der Todesschleife,
  dann ist Player 2 am Zug (Men 89, wie im ersten Videobild). Strg+M, Y, Schuss 12° ← 200: **erstes Videobild pixelgleich**, die
  Bilder bis zum Statusbildschirm gleichen den Bildschirmen des Remakes in Reihenfolge bis zum Rundenende, das letzte Videobild ist
  `s5_114`. **`s5_114` pixelgleich** bis auf den Mauszeiger: Player 9 4500 (drei Abschüsse), Player 5 500 (ein Abschuss, selbst tot;
  README „1500“ ist verlesen), Player 4 −1000, Gleichstände in Satzreihenfolge. **`s5_115`** (Einkauf Player 9, nach der Sortierung
  Satz 1, Farbindex 20) **pixelgleich** samt DAC.
- **Partie B, Runde 2 (`s5_116`, `s5_117`, `s5_118`):** Startwert **`9499A0CD`** aus dem Farbverlauf des ersten Videobilds (RND →
  `Random(9)` = 2), Sätze Player 7, 1, 4, 2, 9, 3, 10, 8, 5, 6; Player 3 beginnt, Wind 38 →. **Erstes Videobild pixelgleich**; Strg+M,
  Y, Schuss 90° → 200, Runde zu Ende; Videobilder bis zum Status gleich den Bildschirmen des Remakes; `s5_117` zeigt nur den Status,
  sein letztes Bild ist `s5_118`. **`s5_118` pixelgleich** bis auf den Mauszeiger (Player 3 +1000 aus der Runde). Damit ist auch
  der Startzähler von Runde 3 belegt (Player 9, Satz vor Player 3).
- **D11 Lenkung (`s5_91`–`s5_97`):** Partie A, Runde 3 nach nicht aufgenommenen Schüssen (README `bomb_088`–`094`); Feld und Men der
  Bilder sind nicht erreichbar. Verglichen werden die **Zielwahlleisten** `s5_92` (Player 1, Guidance Type 1, Ziel Player 2), `s5_94`
  (Player 2, Type 2, Ziel Player 1), `s5_96` (Player 1, Type 3): Zeilen 0..28 **pixelgleich**, DAC bis auf die Spielerfarben 20, 21, die
  vom Men der Aufnahme abhängen (geprüft: Form (63 · Men div 100) div Teiler). Für `s5_96` genügt V: Herb bleibt nach dem Schuss an
  (`s5_97`: V von Player 2 noch rot). Kopfzeilen, Lenkspuren und Men 54 → 47 nicht verglichen (Feld und Men unbekannt).
- **D12 Blitz (`s5_98`–`s5_101`):** nach mehr als 20 Durchgängen mit nicht aufgenommenen Schüssen (11 Videos nicht abgelegt); der
  Blitz hängt am `RandSeed` dieser Vorgeschichte. Nicht nachstellbar, nicht verglichen.
- **Offene Punkte aus #260:** Zielwahl per Maus ist in Sitzung 5 nicht aufgenommen (README); die Zuordnung der Todesexplosionen zu
  den Fällen ist nicht erfasst, die Videos `s5_106`, `s5_108`, `s5_111` zeigen aber die Todesbilder in der Reihenfolge des Remakes
  (Abschnitt 3).

## 7. Offen

- `s5_60`: Feld nach dem Todesbild (Crumble/Fallen, 180 Pixel) – Restlücke, siehe Abschnitt 2.
