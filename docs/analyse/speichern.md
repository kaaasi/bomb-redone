# Analyse `speichern` – Autosave, Sichern, Laden, Boss-Taste

Spur `speichern`, Runde 4 (Stand 11.12.2026, Claude Opus 5.5). Eigene Beschreibung mit Fundstellen, kein Produktcode. Adressen wie in
[re-grundlagen.md](re-grundlagen.md) (`On:Ofs` = Overlay n, `Seg:Ofs` = Segment des Ladebilds, `DS:xxxx` = Datensegment `14D5`);
Dateiaufbau und Variablen: [../formate/spielstand.md](../formate/spielstand.md) (T-Befunde), Spielfolge: [runde.md](runde.md) §1.

**Beleg für jede Aussage:** die Probe `tools/reverse-engineering/speichern.py` führt den Originalcode im Emulator von `feld.py`
aus (Kürzel SP1–SP14 unten; Fälle in `CASES` des Skripts, Nummern in eckigen Klammern):

```bash
python3 -I tools/reverse-engineering/speichern.py befunde          # 6 Codebereiche (SHA-256), Ergebnis zum Head: 6 von 6 ok
python3 -I tools/reverse-engineering/speichern.py cases            # 43 Fälle -> analyse/speichern/cases.json (etwa 40 s)
python3 -I tools/reverse-engineering/speichern.py stand <datei>    # einen Spielstand laden und wieder sichern (nur Ausgabe)
python3 -I tools/reverse-engineering/speichern.py csharp           # Testdaten (nur Werte) für Core.Tests/Save/SaveProbeData.cs
```

Die Spielstände kommen aus dem Referenz-Klon (`~/referenz/original/spielstaende`, Option `--saves`) und liegen nur in einem
virtuellen Verzeichnis der Probe (DOS-Aufrufe Create, Open, Close, Delete, FindFirst/Next, ChDir, GetDir für `*.TWS`); geschrieben
wird nur `analyse/speichern/cases.json` (Schutzordner). Eingaben: BIOS-Tasten (`Crt.ReadKey`) als Liste, gehaltene Tasten
(`DS:452A + Scancode`, gesetzt vom Tastaturinterrupt `0C48:0008`) an festen Abfragestellen wie in `zug.py`.

## Ablauf und Fundstellen

| Was | Prozedur | Datei | Befund |
|---|---|---|---|
| Sichern (Name ohne Endung) | `O3:3B54` | `BOMB.OVR 0x0C5E0` | SP1, T2 |
| Laden (Name ohne Endung) | `O3:3FE4` | `BOMB.OVR 0x0CA70` | SP2, SP3, T3 |
| Dialog „SAVE GAME“ | `O3:46DE`, Namenseingabe `O3:37FF` | `BOMB.OVR 0x0D16A`, `0x0C28B` | SP5–SP7 |
| Dialog „Select Game to Load:“ | `O3:4D97` | `BOMB.OVR 0x0D823` | SP8, SP9 |
| Spielfolge | `O3:7847` | `BOMB.OVR 0x102D3` | SP4, SP10, SP11 |
| Wertung: Energie aller Spieler 100 | `O3:5DAC` (in `O3:5AEF`) → `O10:0171` | `BOMB.OVR 0x0E838` | SP12 |
| Boss-Taste: Haken des Tastaturinterrupts, F10 | `0C02:0349`, eingetragen in `0000:0337` | `BOMB.EXE 0x0DA09` | SP13 |
| Boss-Bildschirm und Notsicherung | `0C02:00BC` | `BOMB.EXE 0x0D77C` | SP13, SP14 |

## Befunde

- **SP1 – Sichern ist bytegleich.** Jeder der 14 Originalstände, im Original geladen und mit `O3:3B54` wieder gesichert, ergibt
  dieselbe Datei [0–17]. Sichern schreibt nur den Speicherinhalt (T2); was die Datei nicht enthält, bleibt auch beim Sichern ohne
  Wirkung. Der Name bekommt `.TWS` angehängt, ein Pfad im Namen bleibt (Boss-Taste, SP13).
- **SP2 – Laden setzt alles aus der Datei,** auch Fremdtext in `DS:47E6`/`DS:47E8` und die Teamtabelle [0–17]. Die Intelligenz
  wird neu angelegt (Konstruktor der Art, `Init`) und dann mit den drei Feldern der Datei überschrieben (T3e); im Objekt bleiben
  +02h..+0Ah = 0 und +0Ch = FFFFh aus `Init`, +12h ist der VMT-Zeiger der Art.
- **SP3 – `RandSeed` nach dem Laden.** `RandSeed` steht nicht in der Datei; Laden ruft je Computer die Auswahl `Random(4) + 1`,
  wiederholt bis in der Menge der Art (T5c), und verwirft das Ergebnis. Zahl der Aufrufe und Endwert hängen vom Startwert ab:
  `s6-3` (8 Computer) mit `RandSeed` 12345678h → 8 Aufrufe, CA4744F0h; 0 → 9; DEADBEEFh und 9E3779B9h → 11 [12, 14–16]; `s6-4`
  (3 Computer) 3 bzw. 4 [13, 17]; Stände ohne Computer lassen `RandSeed` unverändert. Im Hauptmenü kommt davor ein `Random(2)`
  für den Rahmen (`runde.md` §4) [36–39].
- **SP4 – Wiedereinstieg nach dem Laden.** Hauptmenü „L“ setzt `DS:4817`, das Menü `O2:3D49` ruft `O3:4D97` und überspringt
  Spielerauswahl und Teams (`O2:3F03`–`3F99`); danach ruft das Hauptprogramm `O3:7847`. Dort springt `DS:4817` ≠ 0 direkt nach
  `O3:796B`: **kein Mischen, keine Runde, kein Teambonus**; `DS:4817` wird 0, dann wie nach jedem Spiel Autosave (aus, SP10),
  **Wertung des gesicherten Spiels**, Dialog, Teamwertung, Einkauf (außer `DS:47E2` = `DS:E8A6`), Wischen, `DS:47E2` + 1 und das
  nächste Spiel mit Mischen [35–39]. Deshalb ist das erste Bild nach dem Laden die Wertung (`s5_04`, `s5_14` „2 Games Played“
  bei `BOSS.TWS` mitten in Spiel 2: die unterbrochene Runde zählt, weil `DS:47E2` schon 2 war). Fall [35] (`s5-5`, Spiel 14 von 15):
  Wertung, Einkauf (Computer kauft, `Random`), Spiel 15, Wertung, Ende; `RandSeed` beim Eintritt 79FFB5BEh (Start 12345678h,
  zwei Aufrufe: Menü, Computer).
- **SP5 – Vorschlag im Dialog.** `DS:4822` (Name, `String[20]`) ist zu Programmbeginn `QWERTYUI` (`O2:3DBA`, auch `O2:666D`).
  Steht dort `QWERTYUI`, sucht der Dialog `GAME1.TWS`, `GAME2.TWS`, … per FindFirst und setzt den ersten freien Namen ein, sonst
  bleibt der Name (nach dem Laden der geladene, SP9) [25–30]. Der Vorschlag wird schon beim Öffnen gespeichert, auch bei Cancel [27].
- **SP6 – Tasten des Dialogs** (`O3:4AAB`, Großbuchstaben über `UpCase`): **S** sichert unter dem Namen und schließt; **N** öffnet die
  Namenseingabe (`O3:37FF`, höchstens 8 Zeichen, Rücktaste löscht, Enter übernimmt) und bleibt im Dialog; **A** schaltet
  `DS:4818` um und bleibt; **C** schließt ohne Datei; **Q** sichert, schaltet in den Textmodus und beendet mit `Halt(0)` [25–30].
  Gleiches per Maus über die Felder. Danach setzt der Dialog `DS:4816` = 0.
- **SP7 – Dialog über die Wertung.** In der Wertung setzt **S** `DS:4816` (`O3:624A`); der Dialog folgt nach der Einzelwertung
  und – nur wenn in der Teamwertung erneut S gewählt wurde – nach der Teamwertung (`O3:799A`), weil der erste Dialog `DS:4816` löscht
  [41].
- **SP8 – Ladeauswahl.** FindFirst `*.TWS`, Namen ohne Endung, **alphabetisch sortiert** (unabhängig von der Reihenfolge im
  Verzeichnis), Anfang auf dem ersten; Rechts (`DS:452A+4Dh`, auch E0) weiter, Links zurück, jeweils mit Umlauf; Enter, Enter
  des Ziffernblocks oder Leertaste nimmt den Eintrag [18–22]. Keine Datei: „No Save Files Found“, „Press Any Key...“, Taste oder
  Maus, `Halt(0)` [23]. Falscher Kopf: „Save File is not valid!“, Taste, `Halt(0)` (T3d) [24].
- **SP9 – Laden setzt den Autosave-Namen.** `O3:5428` kopiert den gewählten Namen nach `DS:4822` und lädt dann; Autosave bleibt
  aus (`DS:4818` = 0 seit Menübeginn) [18–24, 35–39].
- **SP10 – Autosave.** Bei `DS:4818` ≠ 0 sichert `O3:7977` nach jedem Spiel unter `DS:4822` **vor** der Wertung (T6a) [40, 42]; in [42] steht der Sieger nach dem Mischen auf
  Platz 2, der Autosave hält also die Reihenfolge vor der Sortierung der Wertung.
- **SP11 – Ende der Schlacht löscht die Datei.** Nach dem letzten Spiel (`O3:7A1E`) wird `DS:4822` + `.tws` per DOS-Funktion
  41h gelöscht, wenn der Name nicht `QWERTYUI` ist – unabhängig von `DS:4818`. Betroffen ist also der zuletzt per Autosave, Dialog
  oder Laden benutzte Name: ein geladener Stand ist nach dem regulären Ende der Schlacht fort [35, 40, 41]. Wer mit Q, Boss-Taste
  oder Strg+Q aufhört, behält die Datei.
- **SP12 – Energie nach der Wertung.** Die Wertung setzt bei allen Spielern Energie (+21h) über `O10:0171` auf 100 (`O3:5DAC`).
  Das erklärt den Unterschied Autosave/Dialog in `s5-2` (`spielstand.md` Teil 4: 99 vs. 100); Probe: Energie 50/60 im Autosave,
  100/100 im Dialog-Stand derselben Schlacht (Fall per `cases --case`, Abschnitt „Befehle“ unten). Fall [42]: Energie Player 1 = 50, Player 2 = 60
  vor Spiel 1; der Autosave von Spiel 1 hält diese Werte, der von Spiel 2 beide 100.
- **SP13 – Boss-Taste.** Der Tastaturinterrupt ruft nach jedem Tastendruck den Haken `0C02:0349`; bei F10 (`DS:456E`) ruft er
  `0C02:00BC` – also jederzeit, auch mitten in einer Runde. Ablauf: Bild in den Heap retten, falls `MaxAvail − 128 > DS:4778`
  (Bildgröße), Ton aus, Textmodus, aktuelles Verzeichnis merken (`GetDir(0)`), `ChDir('/')`, Eingabe „`C:\>`“ (Laufwerk aus
  `GetDir`, Pfad danach Wurzel). Schleife: **Esc** → sichern unter gemerktem Verzeichnis + `\BOSS` (also `BOSS.TWS` im
  Spielordner, README Sitzung 5) und `Halt(0)`; **Leertaste** → `ChDir` zurück, Modus 13h, Bild und Palette zurück, Tastaturpuffer
  leeren, weiter im Spiel ohne Datei [31, 32]. Beide Wege lassen `RandSeed` unverändert.
- **SP14 – Notsicherung bei Speichermangel.** Ließ sich das Bild nicht retten, schreibt die Leertaste drei Zeilen („There was not
  enough free memory to save your current playing board.“, „Your game has thus been saved as 'BOSS' and Tank Wars has been
  removed from memory.“, „Sorry....“), sichert als `BOSS` und beendet mit `Halt(0)`; Esc wie SP13 ohne Meldung [33, 34].
- **SP15 – Datei beim Laden nicht lesbar (#278).** `O3:3FE4` öffnet mit `Reset(f, 1)` (`O3:402F`, `BOMB.OVR 0x0CABB`) im Modus
  `{$I-}`: weder danach noch sonst in der Prozedur folgt eine I/O-Prüfung oder `IOResult`. Schlägt das Öffnen fehl (Datei zwischen
  Auswahl und Lesen verschwunden: DOS-Fehler 2; gesperrt: 5 – ungeprüft, also gleich behandelt), entfallen alle `BlockRead`; der Kopfvergleich (`O3:4126`,
  `BOMB.OVR 0x0CBB2`) vergleicht dann die vorbelegte Soll-Kennung mit sich selbst und besteht, `Halt` (`O3:41CF`) wird nicht
  erreicht. Ergebnis in der Probe (Menü „L“, Datei gelistet, aber nicht zu öffnen; Option `vanish`, Befehl unten): **keine
  Meldung, kein Abbruch**; `DS:4822` = gewählter Name, `DS:4817` = 1, Sätze und globale Werte bleiben, wie sie im Speicher stehen
  (hier die Vorbelegung nach dem Start: Player 1, Player 2), und die Spielfolge `O3:7847` beginnt mit der Wertung dieses Stands.
  Das Original meldet den Lesefehler also nicht, sondern spielt mit dem alten Speicherinhalt weiter.
  Umsetzung nach R4-B4 (Nutzer 11.12.2026, `[APPROX]`): `SaveSession.Load` meldet `SaveReadException`, der Desktop zeigt
  „Save File is not valid!“ wie beim falschen Kopf und kehrt ins Hauptmenü zurück.

## Folgen für die Umsetzung

- `RandSeed` beim Wiedereinstieg = Startwert + Menü-`Random(2)` + Auswahl je Computer (SP3); die Probe liefert Endwert und Zahl der
  Aufrufe je Stand und Startwert.
- Nach dem Laden zuerst die Wertung des gesicherten Spiels, danach normaler Ablauf (SP4); das Gelände der Runde ist nicht
  gespeichert, eine unterbrochene Runde (`BOSS.TWS`) wird also nicht fortgesetzt, sondern zählt als gespielt.
- Dateiablage braucht Anlegen, Lesen, Auflisten (`*.TWS`) und Löschen (SP11); Namen ohne Endung, höchstens 8 Zeichen.
- Die Energie aller Spieler wird in der Wertung 100 (SP12) – ein Spielstand aus dem Dialog hat deshalb stets 100.

## Dialoge in der Umsetzung (Teil 5)

Aus der Disassembly (`ovl_O3` der Listings von `runde.py`), mit den Bildern geprüft (`UI.Tests/Screens/SaveDialogPictureTests`,
`LoadDialogPictureTests`, `LoadResumePictureTests`: alle Pixel gleich bis auf den Mauszeiger):

- **Dialog „SAVE GAME“** (`O3:46DE`): Kasten (100, 65)–(220, 95), SmallFont mit `SetUserCharSize(1, 1, 1, 1)`, Knöpfe Save,
  Autosave, Save & Quit, New Name, Cancel; Text braun (6), Tastenbuchstabe gelb (14) als zweiter Text mit Leerzeichen darüber.
  Er steht auf dem Hintergrund der Wertung (`DS:E5BC`), weil die Wertung beim Verlassen dorthin zurückwischt (`O3:65C8`–`6614`).
  Tasten über `UpCase(ReadKey)`: eine erweiterte Taste liefert 0 und dann ihren Scancode, so sichert z. B. Entf (53h = „S“) wie
  S. Bilder `s3_13`, `s5_03`, `s5_05`, `s5_08`, `s6_06`, `s6_18`.
- **Namenseingabe** (`O3:37FF`): nimmt nur Buchstaben und Ziffern (Menge `O3:37BC`), in Großbuchstaben, höchstens 8; Rücktaste
  löscht das Zeichen vor dem Cursor **und** das unter ihm; Enter und Esc übernehmen beide; Pos1, Entf, Ende, ←/→ wie die
  Teamnamen (`O2:31A8`). Der Cursor ist ein Stück Hintergrund (`DS:E5BC`, Zeilen 109–110). Bilder `s3_14`–`s3_16`.
- **Ladeauswahl** (`O3:4D97`): Kasten (100, 89)–(220, 111) auf dem Sicherungspuffer des Menüs; Tasten aus der Tabelle der
  gehaltenen Tasten `DS:452A` (je Schritt bis zum Loslassen); Maus: Namensfeld links zurück, rechts vor, „<-“, „->“, „OK“.
  Bilder `s2_36`, `s2_37`, `s3_19`, `s6_07`, `s6_20`.
- **Erstes Bild nach dem Laden** (SP4): die Wertung des gesicherten Spiels, gleich `s5_04`, `s5_09`, `s5_14`, `s5_15`, `s5_21`,
  `s5_25`, `s5_32`, `s6_08`, `s6_21`.

- **Boss-Bildschirm** (`0C02:00BC`, SP13): Textmodus 80 × 25 (640 × 400), „`C:\>`“ hellgrau (Attribut 7) in Zeile 2 ab Spalte 1,
  Cursor dahinter auf den Zeilen 13–14 der Zeichenzelle; 8×16-Schrift `int10_font_16` von DOSBox 0.74-3 aus dem Referenz-Repo
  (`schriften/dosbox-0.74-3-vga-8x16.bin`). Pixelgleich zu `s5_13` samt Palette (`UI.Tests/Screens/BossScreenPictureTests`).
  Esc vor Leertaste; andere Tasten wirkungslos. Umsetzung `UI/Screens/BossScreen`, `BossKeyScreen` (über allen Bildschirmen),
  `BossFont`.

## Entscheidungen zum Boss-Bildschirm (Nutzer 11.12.2026)

- **B1 = A:** F10 ist die Boss-Taste wie im Original; die 4:3-Korrektur des Desktops liegt auf F12.
- **B2 = A:** Die Leitstelle hat die 8×16-Schrift ins Referenz-Repo gelegt (kaaasi/bomb-referenz#19); ohne sie nimmt der Desktop
  die 8×8-Schrift mit verdoppelten Zeilen (`[APPROX]`, `BossFont.FromBitmapFont`).

Weitere Abweichungen (`[APPROX]` im Code): Cursor blinkt mit 8 Bildern an, 8 aus bei 70,086 Hz (DOSBox-Quelle des Blinkens nicht
im Referenz-Repo); Esc/Leertaste als getippte statt gehaltene Tasten; Laufwerksbuchstabe aus dem aktuellen Verzeichnis des
Prozesses („C“ ohne Laufwerksbuchstaben); vor der ersten Schlacht des Programmlaufs sichert Esc nichts (das Original schriebe seine
Variablen nach dem Programmstart). SP14 (Speichermangel) tritt im Remake nicht auf. Die Rundenreste (Panzer, Wind, Wände:
`SaveImage.TakeRound`) übernimmt der Desktop am Ende jeder Runde vor dem Autosave und beim Sichern per Boss-Taste mitten in der
Runde; `DS:47D8`, `DS:47EA`, `DS:47EE` (Einschlag, Durchgang, Spieler am Zug) führt die Runde des Remakes nicht und bleiben wie
geladen bzw. neu (`[APPROX]`).

## Befehle

Einzelfall mit Details (Dateiereignisse, Abfragen mit Bildschirm-Hash, Text im Textmodus, Phasen der Spielfolge):

```bash
python3 -I tools/reverse-engineering/speichern.py cases --case '{"kind":"boss","stand":"s5-7-boss","steps":["","Esc"]}'
python3 -I tools/reverse-engineering/speichern.py cases --case '{"kind":"sequence","stand":"s5-1-grundfall","seed":305419896,
  "name":"AUTO","set":[[18456,1,1],[59558,2,1],[18402,2,1],[16579,2,50],[16695,2,60]],"keys":["S","S","Enter"],
  "rounds":[{"winner":2,"players":{"Player 2":[1,1500,1]}}]}'   # SP12: Energie im Autosave und im Dialog-Stand
python3 -I tools/reverse-engineering/speichern.py cases --case '{"kind":"menu","seed":305419896,"files":{},"vanish":["GAME1"],
  "keys":["L"],"steps":["Enter"]}'                                # SP15: gelistete Datei lässt sich nicht öffnen
```

Arten: `load`, `save` (mit `stand`), `dialog`, `load_dialog`, `boss` (`short`: `MaxAvail` klein), `menu` (ab Hauptmenü bis
`O3:7847`, mit `rounds` weiter bis zum Ende der Schlacht), `sequence` (`O3:7847` mit Testdouble der Runde wie `folge.py`).
Option `vanish` (Namen ohne Endung): FindFirst/FindNext listen sie, `Reset` findet sie nicht (SP15).
Einschränkung der Probe: `feld.py` hinterlässt nach dem Start `InOutRes` = 5 (abgelehnter DOS-Aufruf); die Probe setzt es auf 0,
sonst entfiele jede Textausgabe des Boss-Bildschirms.
