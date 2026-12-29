# Tastenübersicht „Control List“ und Meldungen beim Abbruch (Spur `tastenhilfe`, Runde 6)

Teil 1 der Spur: Probe und Analyse (R6-D1 = A). Grundlage: Disassembly von `BOMB.EXE` (`bombre.py listings`, nur im
Schutzordner) und die Probe `tools/reverse-engineering/tastenhilfe.py`, die den Originalcode im nachgebauten PC von
`feld_machine.py` ausführt. Adressen: Segment:Offset im Ladebild (`0431` = Einheit `U431`, Dateioffset `BOMB.EXE 0x059B0` +
Offset; `0C02` = `BOMB.EXE 0x0D6C0` + Offset), Overlays als `O<n>:<offset>`.

## 1. Ergebnis für die Leitstelle (Sitzung 8)

- **Taste:** **F1** (Scancode 3Bh, Tastentabelle `DS:452A` + 3Bh = `DS:4565`). Strg, Alt und Shift spielen keine Rolle; F1 wirkt
  auch, wenn zugleich Strg+Q gehalten ist (F1 wird vor allen Strg-Tasten geprüft), F10 hat Vorrang vor F1.
- **Wann sie wirkt:** nur bei `DS:4766` = 1. Gesetzt bei Rundenbeginn `O4:44AE` (erste Anweisung von `O4:44A7` nach dem Prolog,
  vor dem Aufbau des Felds) und gelöscht bei Rundenende `O4:4E6B` (nach der letzten Zugfolge, vor der Energieabrechnung und der
  Wertung). Also während der ganzen Runde: Feldaufbau, Züge von Tastatur-, Maus- und Computerspielern, Flug, Einschlag,
  Todesbilder, Blitze. **Nicht** in Titel, Menüs, Spielerauswahl, Wertung, Einkauf, Speicher-/Ladedialog, Boss-Bildschirm und in
  den Fenstern, die der Haken selbst öffnet (Statusfenster, Mass Kill, Beenden, Tastenübersicht selbst): dort ist `DS:4766` = 0.
- **Eigenheit des Originals:** Der Weg der Boss-Taste (F10) stellt `DS:4766` zwar zurück, ruft danach aber wie alle Wege
  `0431:0006` (`DS:4766` = 1). Wer **außerhalb** einer Runde F10 und dann die Leertaste drückt, hat danach F1, F3, F4 und die
  Strg-Tasten auch in Menüs, Wertung und Einkauf, bis zum nächsten Rundenende (Probe `hook`, Fall „F10 inaktiv“).
- **Zurück:** Esc, Enter, Leertaste oder linke bzw. rechte Maustaste (Maustasten nur mit Maustreiber); andere Tasten (geprüft:
  F1, A, Q, F10) schließen nicht. Danach wartet das Original, bis alle fünf losgelassen sind, stellt Bild und BGI-Einstellungen
  wieder her und läuft an der unterbrochenen Stelle weiter (die Übersicht läuft im Tastaturinterrupt).
- **Abbruch mit Meldung:** in der Runde **Strg+Q** (linke oder rechte Strg-Taste) → Fenster „ARE YOU SURE YOU“ / „WISH TO QUIT
  (Y/N)“ → **Y**: Textmodus, „`  Game Aborted......`“ in Zeile 1, Programmende mit Rückgabewert 1; **N**: zurück ins Spiel.
- **Programmende mit Meldung** (die in der Abdeckung so genannte Prozedur `0431:0241`): keine Meldung beim regulären Ende,
  sondern die Startabfrage des Befehlszeilenparameters **`DEBUG`** (`BOMB DEBUG`): vor acht Startschritten
  „`<SCHRITT> - Press any key to continue`“; **Esc** an dieser Abfrage beendet das Programm ohne weitere Meldung
  (Rückgabewert 10), jede andere Taste setzt fort (§5).

Vorschlag für die Aufnahme (Sitzung 8): F1 in einer Runde je einmal mit Tastatur-, Maus- und Computerspieler am Zug (drei
Bilder, Esc zum Schließen); Strg+Q, Bild der Abfrage, N; Strg+Q, Y, Bild des Textbildschirms; `BOMB DEBUG`, Bild der ersten
Abfrage, dann Enter bis zum Titel. In DOSBox F1 ohne Strg drücken (Strg+F1 ist der Keymapper von DOSBox).

## 2. Jederzeit-Haken `0C02:0349` (`BOMB.EXE 0x0DA09`)

Der Tastaturinterrupt `0C48:0000` (bzw. `0C48:008F`) setzt bei jedem Make-Code `DS:452A + Scancode` (+100h nach E0h) und ruft
danach mit freigegebenen Interrupts den Haken `DS:4734` = `0C02:0349` (eingetragen im Hauptprogramm `0000:0337`). Der Haken
prüft in dieser Reihenfolge (Probe `tastenhilfe.py hook`, 17 Fälle):

| Bedingung | Wirkung |
|---|---|
| F10 (`DS:456E`) | Eintrag löschen, `DS:4766` merken, `0431:0000`, Boss-Bildschirm `0C02:00BC` (`speichern.md` SP13), `DS:4766` zurück, dann wie unten `0431:0006` – **unabhängig von `DS:4766`** |
| `DS:4766` = 0 | sonst nichts (Einträge bleiben gesetzt bis zum Loslassen) |
| sonst zuerst | `0431:0000` (`DS:4766` = 0, keine Verschachtelung) |
| F1 (`DS:4565`) | Eintrag löschen, **Tastenübersicht `0431:1A63`** |
| F3 (`DS:4567`) | `DS:E8C2` + 1 bis höchstens 100, Kopie nach `DS:E8DD` („Decrease Background Speed“; umgesetzt, `GameFlow.AnyTime`) |
| F4 (`DS:4568`) | `DS:E8C2` − 1 bis 0, Kopie nach `DS:E8DD` („Increase Background Speed“; umgesetzt, `GameFlow.AnyTime`) |
| Strg (`DS:4547` oder rechts `DS:4647`) und S (`DS:4549`) | Effect-Ton `DS:E8B3` umschalten, beim Ausschalten `NoSound` (umgesetzt, `GameFlow.AnyTime`, `RoundPlay.Sound`) |
| … und M (`DS:455C`) | Mass-Kill-Abfrage `0431:0A6F` (umgesetzt, `PlayfieldMassKillQuery`) |
| … und Q (`DS:453A`) | Abfrage Beenden `0431:0C98` (§4; umgesetzt, `KeyHelpQuitScreen`) |
| … und P (`DS:4543`) | Statusfenster `0431:0F1B` (umgesetzt, `StatusWindow` über `KeyHelpKeyScreen`; Rotation läuft weiter) |
| … und R (`DS:453D`) | Hintergrundfarben neu `0431:000C`: neun `Random(64)`, DAC 30..59 und Puffer `DS:DFA6` der Rotation (umgesetzt, `Backgrounds.NewColors`) |
| am Ende | `0431:0006` (`DS:4766` = 1) |

Je Tastendruck höchstens eine Wirkung (else-Kette). Alle Zeilen sind im Remake verdrahtet (`KeyHelpKeyScreen`, Strg+M in
`PlayfieldRoundScreen`; Abschlussprüfung Runde 6, P1-1, Tests `GameFlowAnyTimeKeysTests`); Abweichungen A142–A145 der Restliste. F2 und Q ohne Strg wirken nicht. Die Freigabe `DS:4766` setzen nur
`0431:0006` (gerufen von `O4:44AE` und vom Haken) und löscht nur `0431:0000` (`O4:4E6B` und Haken).

**Abgleich mit DOSBox-Sitzung 10** (Spur `abgleich-s10`, `bildvergleich-s10.md`): Strg+P (Fenster, Schließen mit Enter), Strg+R
(neun `Random(64)` aus dem Spielgenerator: DAC 50..59 von `s10_09` exakt, der folgende Zug von Mr. Stupid nur mit diesen Zahlen
gleich), F3/F4 (Drehung alle 3 Ticks nach 3 × F3, jeden Tick nach 6 × F4 – F4 hält bei 0) und Strg+S (Schuss ohne Ton mit
stiller Tonspur, nach dem zweiten Strg+S mit Ton) stimmen mit dem Remake überein. Grenzen F3 = 100 und F4 = 0, Strg+S zurück
an und in der Folgerunde: `GameFlowAnyTimeKeysS10Tests`.

## 3. Tastenübersicht `0431:1A63` (`BOMB.EXE 0x07413`, 2.724 Byte)

Ablauf (Probe `tastenhilfe.py cases`, neun Fälle):

1. Palettenrotation aus (`0C79:001E`, `DS:E8D4` − 1; Probe: 1 → 0), Mauszeiger aus (`UE11:005A`, INT 33h AX = 2, nur mit
   Treiber `DS:E94E` = 1), `NoSound`.
2. Bildschirm `A000:0000` (64.000 Byte) nach `DS:E5BC` sichern; Farbe, Text-, Füll- und Fenstereinstellungen sichern
   (`GetColor`, `GetTextSettings`, `GetFillSettings`, `GetViewSettings`).
3. `SetViewPort(0, 0, 319, 199, ClipOn)`, `SetFillStyle(SolidFill, 0)`, `Bar(1, 1, 319, 199)`, Rechtecke `(1,1)–(319,199)` und
   `(3,3)–(317,197)` in Farbe 13 (`UCC8:0031`). Zeile 0 und Spalte 0 behalten das Bild darunter (Probe: unverändert).
4. Titel „Control List“ in Farbe 15, `SetTextJustify(CenterText, CenterText)`, `OutTextXY(160, 11)`; danach
   `SetTextJustify(LeftText, CenterText)`, je Zeile `MoveTo` und `OutText`: Bezeichnung Farbe 2, Taste Farbe 4 direkt dahinter
   (aktuelle Position), Überschriften Farbe 1. **Keine `SetTextStyle`:** es gilt die Schrift des Moments (§3.1).
5. Inhalt nach der Steuerart des Spielers am Zug (`DS:E5A6 + 2 · DS:47EE`), Zeilenabstand 10, Zeilen y = 21, 31, …:

   | Steuerart | Überschrift (11, 21) | Zeilen ab y = 31, x = | Inhalt |
   |---|---|---|---|
   | 1 Tastatur | „Keyboard:“ | 43 | Fire: Space Bar · Increase Power: Cursor Up · Decrease Power: Cursor Down · Fast Increase Power: Page Up · Fast Decrease Power: Page Down · Turret Left: Cursor Left · Turret Right: Cursor Right · Change Weapon: Tab/Shift-Tab · Activate Guidace System: H or V (Schreibweise des Originals) · Player Status: Press player number |
   | 2 Maus | „Mouse:“ | 19 | Fire: Both Buttons · Increase Power: Right Button on Power # · Decrease Power: Left Button on Power # · Fast Inc Power: Right Button on POWER · Fast Dec Power: Left Button on POWER · Turret Left: Left Button on Angle # · Turret Right: Right Button on Angle # · Weapon: Left/Right Button on Bar · Guidance System: Click on H or V · Player Status: Click on Desired Tank |
   | 3 Computer | „Computer:“ | 43 | You Have No Control |
   | andere | – | 43 | – |

   Danach immer „Any Time:“ bei (11, 131) und ab y = 141 mit dem x der Steuerart: BOSS Screen: F10 · Decrease Background Speed:
   F3 · Increase Background Speed: F4 · Quit Game: Ctrl-Q · Game Status/Pause Game: Ctrl-P · Randomize Background Colors: Ctrl-R
   · **Mass Kill: Ctrl-M bei y = 201** – außerhalb des Fensters 0..199, im Original also nicht sichtbar (abgeschnitten). Strg-S
   (Ton) und F1 selbst stehen nicht in der Liste.
6. Warten (`0431:2421`), bis linke oder rechte Maustaste (`UE11:0077` mit 1 bzw. 2), Leertaste (`DS:4563`), Enter (`DS:4546`)
   oder Esc (`DS:452B`) gedrückt ist; dann (`0431:2466`), bis alle losgelassen sind. Die Schleifen lesen die Tastentabelle, nicht
   den Tastaturpuffer.
7. Einstellungen und Bildschirm zurück, Mauszeiger an (`UE11:004D`), Rotation an (`0C79:0027`, höchstens 1).

Probe, Start mit dem Bild (x + 3y) mod 256 und der Palette nach dem Start: Bild der Übersicht (SHA-256 der 64.000 Palettenindizes)
Tastatur `1d7baeb1…`, Maus `9275518a…`, Computer `14679784…`, andere Steuerart `0e352d7d…`; gleich für alle fünf Schließwege.
Die Palette (DAC) ändert die Übersicht nicht; der Bildschirm ist danach bytegleich zum Start, die Rotation wieder auf 1. Im
Datensegment ändern sich außer der Tastentabelle nur vier Bytes im Bereich des BGI-Kerns (`DS:EBA8`, `EBA9`, `EBCF`, `EBF4`;
Bedeutung nicht geprüft). Zufall wird nicht benutzt.

### 3.1 Schrift, Palette und Ton im Spiel

- **Schrift:** In der Runde setzt `O4:44A7` bei `O4:44C2` DefaultFont 8×8, Richtung 0, Größe 1; `O8:0984` (Feldaufbau) setzt für die
  Wandbeschriftung bei `O8:0AD8` SmallFont senkrecht und bei `O8:0BC9` wieder DefaultFont. Die Übersicht erscheint also in
  DefaultFont 8×8 – außer bei F1 zwischen `O4:44AE` und `O4:44C2` (Schrift von vorher) oder zwischen `O8:0AD8` und `O8:0BC9`
  (SmallFont senkrecht). Die Probe läuft mit dem Stand nach dem Start (DefaultFont).
- **Palette:** Die Übersicht zeichnet in der Palette des Moments (Spielfeld), die Rotation steht still, solange sie offen ist.
- **Ton:** `NoSound` beim Öffnen; ein laufender Ton bleibt danach aus, bis das Spiel den nächsten Ton setzt.

### 3.2 Geänderte Tasten (nur Remake, `[APPROX]`)

Vorgabe des Nutzers vom 27.12.2026 (geht R9-D4 vor): Hat der Spieler in den Einstellungen Tasten geändert (`anforderungen/menue.md` §8), nennt die
Übersicht für Tastaturspieler in den betroffenen Zeilen die geltende Taste.

- Zeile zum Schuss: „F or Enter“ (Enter schießt immer). Waffenwechsel: „B/Shift-B“ bzw. „Tab/Q“. Lenkung: „Activate Guidance:“ mit beiden
  Tasten; die kürzere Bezeichnung schafft Platz für zwei Namen. Tastennamen haben höchstens fünf Zeichen (`TurnKeys.MaxNameLength`).
- Unveränderte Zeilen bleiben wie im Original; ohne Änderung ist das Bild bitgleich (Prüfsummen aus §3). Maus- und
  Computerspieler sehen das Bild des Originals.
- Die Taste I (Richtung) hat im Original keine Zeile. Nur wenn sie geändert ist, steht rechts neben „Keyboard:“ (y = 21, ab x = 91) „Change
  Direction: K“: Bezeichnung Farbe 2, Taste Farbe 4 wie in den Zeilen. Mit dem längsten Namen endet der Text bei x = 274.
- Aufzeichnung: Beim Öffnen fragt die Übersicht die Belegung ab; sie steht als eigener Satz in der Datei (`RecordKind.Bindings`,
  `RecordingFormat.Version` 2), damit Prüfpunkte auch ohne `settings.json` stimmen.

### 3.3 Gamepad-Spieler (nur Remake, `[APPROX]`)

Vorgabe des Nutzers vom 27.12.2026 (R9-D4, Ergänzung). Steuert das Gamepad den Spieler am Zug, steht statt „Keyboard:“ die Überschrift „Gamepad:“ mit zehn
Zeilen im Stil der Tastatur (x = 43, ab y = 31) und den Namen der geltenden Knöpfe; zuletzt „Change Direction“ statt der Spielernummer. Rechts neben der
Überschrift (ab x = 83) stehen die Knöpfe für die Übersicht und das Statusfenster. Der längste Text endet bei x = 282.

- Ohne angeschlossenes oder eingeschaltetes Gamepad steuert die Tastatur, dann zeigt die Übersicht deren Tasten (§3 bzw. §3.2).
- Im Zug eines Gamepad-Spielers öffnen zwei Knöpfe (anfangs Back und Start) Übersicht und Statusfenster; jeder Knopf außer dem Steuerkreuz schließt sie nach dem
  Loslassen. In den Abfragen mit Y/N gilt A als Y und B als N. Zielwahl und MIRV-Dialog haben feste Knöpfe (`PadDialogs.Buttons`: Steuerkreuz, A,
  im MIRV-Dialog auch B und X); liegt ein Fenster auf einem davon, öffnet es sich dort nicht, sonst ließe sich der Dialog nicht beenden.
- **In diesen beiden Dialogen** zeigt die Übersicht deren Knöpfe statt der Belegung des Zugs (#496), Tafel, Überschrift und „Any Time:“ bleiben. Zielwahl: „Previous Target: Left“,
  „Next Target: Right“, „Select Target: A“. MIRV-Dialog: „Previous Line: Up“, „Next Line: Down“, „Select Line: A or X“, auf der zweiten Seite auch „Go Back: B“. „Help“ und „Status“
  stehen neben der Überschrift nur, wenn ihr Knopf das Fenster dort öffnet.
- Aufzeichnung: Belegung und Schalter als eigener Satz (`RecordKind.Gamepad`, beim Öffnen von Spielerauswahl und Ladedialog), die gedrückten Knöpfe in jedem
  Update (`RecordingFormat.Version` 3). Die Wiedergabe braucht weder Gamepad noch `settings.json`.

## 4. Abfrage Beenden `0431:0C98` und Meldung `0431:0C38`

`0431:0C98` (`BOMB.EXE 0x06648`, Strg+Q): Mauszeiger aus, `NoSound`, Bildschirm nach `DS:E5BC`, Einstellungen sichern; Fenster
`SetViewPort(0, 0, 319, 199, ClipOn)`, Bar `(85,88)–(235,112)` Farbe 0 (`SetFillStyle(SolidFill, 0)`), Rechtecke `(85,88)–(235,112)`
und `(87,90)–(233,110)` Farbe 13; Farbe 15, zentriert „ARE YOU SURE YOU“ bei (160, 96) und „WISH TO QUIT (Y/N)“ bei (160, 105).
Die Palettenrotation läuft weiter (kein `0C79:001E`). Schleife `0431:0DBD` über die Tastentabelle: **Y** (`DS:453F`) → `0431:0C38`;
**N** (`DS:455B`) → Ende der Schleife, Einstellungen und Bildschirm zurück, Mauszeiger an. Andere Tasten (Probe: A) wirken nicht.
Probe: Bild der Abfrage `7392f96b…` (Startbild wie §3), N stellt den Bildschirm bytegleich wieder her.

`0431:0C38` (`BOMB.EXE 0x065E8`, 96 Byte): `CloseGraph`, `NoSound`, Tastaturhandler zurück (`0C48:0200`), `TextMode(3)` (80 × 25),
`Writeln` „`  Game Aborted......`“ (zwei Leerzeichen, sechs Punkte; Probe: Zeile 1 ab Spalte 1, Cursor danach Zeile 2), `Halt(1)`.
Die Prozedur hat keinen weiteren Aufrufer. Ein Spielstand wird nicht geschrieben (anders als Boss-Taste/Esc, SP13).

Hinweis zur Abdeckung: `farben.csv` führt `0431:0C98` als umgesetzt; deren Fundstellen beschreiben das Statusfenster
(`0431:0F1B`). Eine Abfrage Beenden gibt es im Remake nicht (kein Treffer für die Texte in `src/`) – Teil 3 baut sie als Auslöser
der Meldung mit.

## 5. Startabfrage `DEBUG` `0431:0241`

`0431:0241` (`BOMB.EXE 0x05BF1`, 102 Byte) schreibt sein Argument mit „` - Press any key to continue`“ per `Writeln(Output)`
(`DS:EC3A` dabei vorübergehend 0) und wartet mit `0DBD:016F` auf eine Taste (`KeyPressed`/`ReadKey`); **Esc** → `Halt(10)`.
Aufrufer: nur das Hauptprogramm, achtmal, jeweils nur bei `DS:E8C0` ≠ 0. `DS:E8C0` setzt allein die Befehlszeilenauswertung
`O2:7149` beim Parameter `DEBUG` (`konfiguration.md`). Schritte in dieser Reihenfolge: `EXITPROC INSTALL`, `REGISTER DRIVER`,
`REGISTER FONTS`, `INSTALL XKEY`, `MOUSE`, `INITGRAPH` (alle im Textmodus 3), `CYCLER`, `TITLE` (schon im Grafikmodus 13h; die Taste wird
abgewartet). Berichtigt nach DOSBox-Sitzung 8 (`s8_125`, `s8_126`, Spur `abgleich-s8`): auch diese beiden Zeilen **sind zu sehen**,
gelb in der 8 × 8-Schrift oben im Grafikbild (Zeile 1 bzw. 2, der Rest schwarz); die frühere Annahme „nicht zu sehen“ stimmte nicht.
Ohne Folge für den Code (`DEBUG` nicht nachgebaut, R6-B1 = C). Zwischen `INSTALL XKEY` und `MOUSE`
schreibt das Programm ohne Abfrage eine Speicherübersicht („Memory Usage Summery……“), zwischen `MOUSE` und `INITGRAPH`
„Checking for Microsoft Compatible Mouse....“; vor dem ersten Schritt warten zwei Abfragen einer anderen Prozedur (`ReadKey` aus
`0DBD:01C0`, Esc dort ebenfalls Rückgabewert 10) – beides gehört nicht zu `0431:0241`. Probe (Start mit `DEBUG`, Enter je
Abfrage): 8 Aufrufe von `0431:0241`, 10 `ReadKey` bis zum Hauptmenü (8 aus `0DBD:0183`); Esc an der ersten Abfrage →
Rückgabewert 10. `[APPROX]` der Probe: Vor jedem Aufruf setzt sie `InOutRes` auf 0 (wie `speichern.py`; eine vom Emulator
abgelehnte DOS-Funktion ließe sonst jedes `Write` ausfallen).

## 6. Folgerungen für Teil 2 und 3

- **Teil 2 (Bildschirm) – umgesetzt:** `UI/Screens/KeyHelpScreen`, `KeyHelpKeyScreen`, angebunden in `Desktop/GameFlow`
  (`anforderungen/bildschirme.md` B4a); alle vier Bilder bitgleich zur Probe. Plan war: über dem aktuellen Bild wie oben, Inhalt nach Steuerart des Spielers am
  Zug, Schrift DefaultFont (Ausnahmen §3.1 als `[APPROX]`), Rotation aus/an, Mauszeiger aus/an, `NoSound`; Schließen und Warten auf
  Loslassen; F1 nur in der Runde (zuständig: `PlayfieldRoundScreen` bzw. der Ort der übrigen Jederzeit-Tasten) und nach F10 wie im
  Original. Tests gegen die Prüfsummen der Probe (synthetisches Startbild, Ersatzschrift wie `StatusWindow`).
  Bei offener Mass-Kill-Abfrage wirken F1 und Strg+Q nicht (`DS:4766` = 0 während `0431:0A6F`, §2; Review T-1): `GameFlow`
  meldet die offene Abfrage an `KeyHelpKeyScreen`, F10 wirkt weiter.
- **Teil 3 (Meldungen) – Strg+Q umgesetzt:** `UI/Screens/KeyHelpQuitScreen` (Abfrage bitgleich zur Probe), Strg+Q in
  `KeyHelpKeyScreen` (Freigabe wie F1, F1 hat Vorrang), Y beendet mit „`  Game Aborted......`“ auf der Konsole (wie das
  Endergebnis `Results`, `TextMode(3)` löscht den Bildschirm) und Rückgabewert 1, N kehrt zurück (`bildschirme.md` B4b).
  Die Palettenrotation läuft in der Runde weiter, solange die Abfrage offen ist (`KeyHelpKeyScreen`, Parameter `rotate`;
  bestätigt durch DOSBox-Sitzung 8, Video `s8_104`, Spur `abgleich-s8`); `[APPROX]` nur noch außerhalb einer Runde (nach F10):
  dort steht sie. Farbe der Meldung 7 (hellgrau, DOSBox-Sitzung 8 `s8_109`; die Probe hatte nach dem Start das Textattribut
  8 gefunden).
- **`DEBUG` (`0431:0241`) – entschieden: R6-B1 = C** (Nutzer 14.12.2026): nicht nachgebaut; Beleg „nur mit `DEBUG`,
  Entwicklerfunktion“ und Grau in der Abdeckung übernimmt `marker-abschluss`. Vorgelegt war (`AGENTS.md` §2.9/§2.10): Problem: Die Meldung erscheint nur mit dem
  Befehlszeilenparameter `DEBUG` vor dem Grafikstart; das Remake hat weder diesen Parameter noch die Startschritte, die sie
  benennen (`EXITPROC INSTALL`, `INSTALL XKEY`, …), und der Parameter liegt in `Program.cs` (nicht in den Dateien der Spur).

  | Option | Vorteil | Nachteil |
  |---|---|---|
  | A: `DEBUG` als Parameter, die acht Abfragen als Textbildschirm 80 × 25 vor dem Titel (Schrift des Boss-Bildschirms), Esc beendet mit Rückgabewert 10 | Meldung mit Auslöser wie im Original | Schritte ohne Gegenstück im Remake; `Program.cs` minimal ändern |
  | B: wie A, dazu Speicherübersicht und Konfigurationsausgabe | ganzer `DEBUG`-Modus | DOS-Speicherzahlen ohne Bedeutung, eigene Probe nötig, viel Aufwand |
  | C: nicht nachbauen, `0431:0241` grau mit Beleg „nur mit `DEBUG`, Entwicklerfunktion“ (Liste `GREY`, `marker-abschluss`) | kein Aufwand, ehrlich in der Abdeckung | kleine Lücke bleibt (im normalen Spiel unsichtbar) |
  | D: die Abfragen auf der Konsole vor dem Fenster | nah am Textmodus | Konsole unter Windows meist unsichtbar, Eingabe über die Konsole |

  Empfehlung: **A** (kleiner Umfang, entspricht R6-D1 = A „Original vollständig“); C, falls Entwicklerfunktionen bewusst
  außen vor bleiben sollen.

## 7. Probe `tools/reverse-engineering/tastenhilfe.py`

| Aufruf | Ergebnis |
|---|---|
| `python3 -I tools/reverse-engineering/tastenhilfe.py befunde` | SHA-256 von `0C02:0349–044A`, `0431:0000–000B`, `0241–02A6`, `0C38–0C73`, `0C98–0E2F`, `1A63–2506`, `0DBD:016F–01A0`, `0C79:001E–003C`, `O4:44AE–44B2`, `O4:4E6B–4E6F`; 10/10 ok |
| `… hook` | Wirkung des Hakens je Tastenkombination und Freigabe (17 Fälle, §2) |
| `… cases [--png]` | Haken (17 Fälle), Übersicht (9), Abfrage Beenden (Y, N), Meldung, `DEBUG` (Enter, Esc) → `analyse/tastenhilfe/cases.json`, mit `--png` Bilder und Palette der Übersicht und der Abfrage (Schutzordner, nie committen) |

Die Probe startet wie `feld.py` bis vor das Hauptmenü und ruft die Prozeduren dann direkt; Tasten setzt sie an den
Abfragestellen in der Tastentabelle, die Maus über INT 33h AX = 3. Laufzeit etwa 20 s.
