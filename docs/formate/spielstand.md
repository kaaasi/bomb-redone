# `*.TWS` – Spielstände (Release 3.2)

Spur `tws-format`, Runde 1 (GR1-1 = C: nur Analyse und Doku, R1-D3 = A: Ziel ist Lesen). Stand 11.11.2026, Claude Opus 5.5.
Leser: `BombRedone.Formats.SavedGame` (Spur `tws-leser`, Runde 2), Ausgabe `bombtool tws <datei>`. Abgleich mit den vier
Originalständen von Sitzung 3 und den zehn Ständen der Sitzungen 5 und 6 (Nr. 1–8, Spur `tws-abgleich`, Runde 4): Abschnitte
„Abgleich mit Originalständen“ unten.

**Beleg für jede Aussage:** `python3 tools/reverse-engineering/tws.py befunde` leitet den Aufbau aus der Schreib- und der
Leseroutine ab und prüft die Befunde T1–T7 gegen `gamedata/` (Ergebnis zum Head: **29 von 29 bestätigt**). Die Nummer steht hinter
jeder Aussage; „unbelegt“ heißt: nicht aus dem Code bestimmt. Weitere Aufrufe: `… aufbau --spieler N --computer 2,5` (Tabelle mit
Dateioffsets), `… satz` (Zugriffe auf die Spielersätze), `… xref <adresse>` (Zugriffe auf eine Variable), `… lesen <datei>`
(Spielstand zerlegen, Ausgabe nur auf dem Bildschirm), `… selbsttest` (synthetische Dateien, ohne Originaldaten). Werkzeuge:
Python 3, `ndisasm` (Paket `nasm`); Zwischendateien nur in `analyse/tws/`.

**Adressen** wie in [`../analyse/re-grundlagen.md`](../analyse/re-grundlagen.md): `On:Ofs` = Overlay n, `Seg:Ofs` = Segment des
Ladebilds von `BOMB.EXE`, `DS:xxxx` = Datensegment `14D5`, `U129` = Spieleinheit `0129`. Die Befundliste nennt die Dateioffsets.

## Quellen

| Was | Prozedur | Datei | Befund |
|---|---|---|---|
| Sichern | `O3:3B54` (O3[3]) | `BOMB.OVR 0x0C5E0` | T2 |
| Laden | `O3:3FE4` | `BOMB.OVR 0x0CA70` | T3 |
| Dialog „SAVE GAME“ | `O3:46DE` | `BOMB.OVR 0x0D16A` | T6b |
| Dialog „Select Game to Load:“ | `O3:4D97` (O3[2]) | `BOMB.OVR 0x0D823` | T6d |
| Intelligenz sichern / laden | `U129:00C6` / `U129:0135` | `BOMB.EXE 0x029F6` / `0x02A65` | T5a |
| Laufzeit: Assign, Reset, Rewrite, BlockRead, BlockWrite, Close, Halt | `12CE:1C74`, `1CA2`, `1CAB`, `1D8D`, `1D94`, `1D23`, `00E9` | `BOMB.EXE 0x15FF4` ff. | T1 |

## Aufbau

Ungetypte Datei mit Satzgröße 1 (`Rewrite(f, 1)` / `Reset(f, 1)`), geschrieben als Folge von `BlockWrite` direkt aus den globalen
Variablen, gelesen mit `BlockRead` in derselben Reihenfolge und Größe (T2a, T2b, T3a, T3b). Keine Prüfsumme, kein Längenfeld;
Zahlen Little Endian; 1-Byte-Felder sind Turbo-Pascal-`Boolean` oder `Byte`, 2-Byte-Felder `Integer`/`Word` (Vorzeichen nur wo
genannt belegt).

**Länge** = 654 + 118 × Spielerzahl + 7 × Computerspieler Byte (30 Kopf + 41 global + je Spieler 118 [+ 7] + 583 Teams;
`… aufbau`, `… selbsttest`). Beispiel: 2 Spieler ohne Computer 890 Byte, 10 Computer 1.904 Byte.

### Kopf (Offset 0, 30 Byte)

Text ohne Längenbyte: `Tank Wars Saved Game`, CR LF, `V`, die Versionskennung `DS:0056`, CR LF, ^Z (1Ah) (T4). Die Kennung ist
derselbe `string[4]` „3.2“ + NUL wie in `BOMB.CFG` ([konfiguration.md](konfiguration.md)), wird zur Laufzeit nur gelesen (T4b) und
steht hier **ohne** ihr Längenbyte, also als 4 Zeichen `3.2` + NUL.

### Globale Werte (Offset 30, 41 Byte)

| Offset | Byte | Variable | Bedeutung | Beleg |
|---:|---:|---|---|---|
| 30 | 2 | `DS:47D8` | Größe des letzten Einschlags (O6): Explosionsradius, Radius der Erdkugeln oder Zweige der CRI; nach einer CRI im Gelände 0 (`O6:0E2A–0E38` zählt bis 0, #267); nur in O6 benutzt | `xref 47D8`, `analyse/runde.md` §5.6, §5.7 (`O6:01A4`, `O6:0FE2`, `O6:0942`); Stände: Teil 4 |
| 32 | 2 | `DS:47DA` | Spielerzahl, Obergrenze der Spielerschleife | T2c |
| 34 | 2 | `DS:47E2` | laufendes Spiel der Schlacht; Einkauf nur, solange ≠ `DS:E8A6` | T6a (`O3:79A5`), `wertung-einkauf.md` |
| 36 | 2 | `DS:47E4` | Wind dieser Runde: Option `DS:E8A8`, bei 5 (Random) `Random(5)` | T7a |
| 38 | 2 | `DS:47E6` | Spielernummer, Hilfswert der Runde (Satz +28h eines Spielers, danach Satzindex) | T7f |
| 40 | 2 | `DS:47E8` | unbelegt; im Code kein direkter Zugriff | `xref 47E8` (0 Stellen) |
| 42 | 2 | `DS:47EA` | Durchgangszähler der Runde: 1, +1 bei jedem Umlauf über alle Spieler; Vergleich mit 10 (`O4:4D73`) | T7c |
| 44 | 2 | `DS:47EC` | Wände dieser Runde: Option `DS:E8AA`, bei 5 (Random) `Random(5)` | T7b |
| 46 | 1 | `DS:47EE` | Spieler am Zug (nächster Satz mit +23h ≠ 0) | T7c |
| 47 | 1 | `DS:4812` | alle Spieler Computer (START der Spielerauswahl) | `spielerauswahl.md` §3 |
| 48 | 1 | `DS:4814` | Wände dieser Runde in {1, 2, 3} (Sticky, Elastic, Accel) | T7b |
| 49 | 1 | `DS:4815` | Wände dieser Runde = 4 (Warp) | T7b |
| 50 | 2 | `DS:E8A2` | Windwert der Runde, `Integer` mit Vorzeichen, begrenzt auf −30000..30000; nicht in `BOMB.CFG` | T7a, T7d |
| 52 | 2 | `DS:E8A4` | Crumble Percent | T7d |
| 54 | 2 | `DS:E8A6` | Spiele je Schlacht (GamesToPlay) | T7d |
| 56 | 2 | `DS:E8A8` | Wind (Option) 0..5 | T7d |
| 58 | 2 | `DS:E8AA` | Wände (Option) 0..5 | T7d |
| 60 | 2 | `DS:E8AC` | Hintergrund (Option) 0..10 | T7d |
| 62 | 2 | `DS:E8AE` | Hintergrundmaske (Bit n = Hintergrund n) | T7d |
| 64 | 1 | `DS:E8B2` | Fluggeräusch | T7d |
| 65 | 1 | `DS:E8B3` | Toneffekte | T7d |
| 66 | 1 | `DS:E8B4` | Schuss unsichtbar (Inviso) | T7d |
| 67 | 1 | `DS:E8B5` | Spur sichtbar (Trail) | T7d |
| 68 | 1 | `DS:E8B8` | Panzer fallen (FallDown) | T7d |
| 69 | 1 | `DS:E8BA` | Computer kaufen (CompuBuy) | T7d |
| 70 | 1 | `DS:E8BC` | Team Play | T7d |

T7d: Die Variablen ab `DS:E8A4` sind genau die, die der Leser von `BOMB.CFG` (`O2:6611`) füllt; Werte und Namen stehen in
[konfiguration.md](konfiguration.md). Ein geladener Spielstand überschreibt also diese Optionen aus `BOMB.CFG`.

### Je Spieler i = 1..Spielerzahl (ab Offset 71)

| Byte | Variable | Inhalt | Beleg |
|---:|---|---|---|
| 116 | `DS:402E + 74h·i` | Spielersatz i (unten) | T2b, T2c |
| 2 | `DS:E5A6 + 2i` | Steuerart: 1 Tastatur, 2 Maus, 3 Computer (`Core/Setup/PlayerControl`); nur das Remake schreibt 4 = Gamepad (R9-D5 = C), solche Stände passen nicht zum Original | T2c, `spielerauswahl.md` |
| 7 | Intelligenz | **nur bei Steuerart 3**: Objekt der Tabelle `DS:3BE8 + 4i` (unten) | T2c, T5a |

Satz 0 (Tauschpuffer der Wertung) und die Sätze über der Spielerzahl werden nicht gespeichert. Höchstens 10 Spieler: Laden leert
11 Zeiger `DS:3BE8` (Spieler 0..10, T3c).

**Intelligenz (7 Byte).** Turbo-Pascal-Objekt aus `U129` (VMT-Feld bei Self+12h, T5b); gespeichert werden vier Felder (T5a):

| Byte | Feld | Inhalt | Beleg |
|---:|---|---|---|
| 2 | Self+00h | Art 1..7: Mr. Stupid, Lobber, Rifleman, Lob & Shoot, Windless Wit, Twanger, Wind Master | T5b, T5d |
| 1 | Self+0Bh | unbelegt (Init setzt 0) | T5a |
| 2 | Self+0Eh | Entscheidung für den Einkauf; beim Anlegen `Random(4)+1`, wiederholt bis in der Menge der Art (Art 3 und 6: {1..4}, sonst {1, 2, 4}) | T5c, `U129:018D` → `O3:0E1F` (`analyse/computer.md`) |
| 2 | Self+10h | Spielernummer (Index des Satzes, den die Intelligenz liest) | T5b |

Laden liest zuerst die Art in eine lokale Variable, ruft den Konstruktor der Art (dieser ruft `Init` und verbraucht dabei
`Random`) und dann `U129:0135`, das die übrigen drei Felder überschreibt (T3b, T3e, T5c). Andere Felder (+02h..+0Ah, +0Ch) setzt
`Init` neu, sie stehen nicht in der Datei. **Folge:** Laden ändert `RandSeed` (je Computer mindestens ein `Random(4)`); `RandSeed`
selbst wird nicht gespeichert. Eine Art außerhalb 1..7 lässt den Zeiger nil, `Load` wird trotzdem gerufen (T3e).

### Teamtabelle (am Ende, 583 Byte)

`DS:4838`, 11 Sätze zu 53 Byte (Team 0..10; T7e): Name `String[13]`, +0Eh „alle Computer“, +0Fh Mitgliederzahl
(`spielerauswahl.md` §8). Wird immer gespeichert, auch ohne Team Play.

## Spielersatz (0x74 Byte)

Belegte Felder aus anderen Spuren und Zugriffe nach `… satz` (Offset im Satz; Breite ist die des Zugriffs, ein LongInt erscheint
als zwei Wörter). Alles andere: unbelegt.

| Satz+ | Typ | Inhalt | Beleg |
|---|---|---|---|
| 00h | Byte | Spielernummer | `spielerauswahl.md` §1 (`O2:0216`) |
| 01h | `String[13]` | Name; bei Computern zugleich Name der Intelligenz (`O2:0078`) | `spielerauswahl.md` §1, T5d |
| 0Fh, 11h | Word | Panzer: x der Mitte und y der unteren Zeile | `analyse/runde.md` §3.6 P11–P13 (`O8:0984`); `s5_01` |
| 13h | LongInt | Punkte | `wertung-einkauf.md` §2 |
| 17h | LongInt | ausgegebenes Geld (Geld = Punkte − ausgegeben) | `wertung-einkauf.md` §2 |
| 1Bh | Word | Kraft (200 beim Aufbau, höchstens 10 · Energie, im Schussprotokoll) | `analyse/runde.md` §3.6, §6.1 Z1 (`O4:479A`), §5.9 (`O4:4A0B`); `s3_05`, README `s5-1`, `s5-2` |
| 1Dh, 1Fh | Word | Rohrwinkel und Richtungsfaktor (Zeichnen des Panzers) | `spielerauswahl.md` §7 |
| 21h | Word | Energie in Prozent („Men“) | `O10:0171`, `analyse/runde.md` §3.6, §5.5 |
| 23h | Byte | ≠ 0: Spieler kommt an die Reihe (im Spiel) | T7c |
| 24h | Word | gewählte Waffe (`ItemCatalog.WeaponTable`; 1 bei neuem Satz) | `analyse/runde.md` §5 (`O4:01B7`), `O2:02AB` schreibt ein Word (#266) |
| 26h | Word | Lenkung: Bit 0 Herb, Bit 1 Vick | `analyse/runde.md` §5, §5.12, `O7:069C` |
| 28h | Word | Ziel der Lenkung (Nummer eines anderen Spielers) | T7f, `analyse/runde.md` §6.4 I2 (`O9:092E`) |
| 2Ah | Word[2] | Lenksysteme (Reihenfolge `Core/Economy/ItemCatalog.GuidanceTable`) | `wertung-einkauf.md` §2 |
| 2Eh | Word[18] | Waffen (`ItemCatalog.WeaponTable`) | `wertung-einkauf.md` §2 |
| 52h | LongInt[3] | Abwehr (`ItemCatalog.DefenseTable`) | `wertung-einkauf.md` §2 |
| 5Eh | Word | Schüsse in dieser Runde (0 beim Aufbau, +1 je Zugbeginn; Index ins Schussprotokoll) | `analyse/runde.md` §3.6, §6.1 Z1 (`O4:479A`), §5.9 |
| 60h, 62h, 64h | Word | Farbteiler der Spielerfarbe | `spielerauswahl.md` §1–2 |
| 66h | Word | Team | `spielerauswahl.md` §6 |
| 68h | Word | Summe je Runde von 100 − Energie am Rundenende (100 außerhalb 0..100) | `O4:4E6B`, `analyse/runde.md` §5.9; Teamwertung `O3:6713` |
| 6Ah | Word | gewonnene Spiele | `Core/Economy/PlayerAccount` |
| 6Ch | Word | Treffer auf Panzer anderer Teams | `analyse/runde.md` §5.4 (`O4:01B7`), §5.10 |
| 6Eh | Word | getötete Panzer anderer Teams (+1500 Punkte) | `analyse/runde.md` §5.9 K11 (`O4:4CEF`) |
| 70h | Word | Züge in der Schlacht (+1 je Zugbeginn, nicht je Runde zurückgesetzt) | `analyse/runde.md` §6.1 Z1 (`O4:479A`) |
| 72h | Word | Runden als Startspieler | `analyse/runde.md` §2 R4 (`O4:44A7`) |

Bezug zu #71: Die Wertung sortiert die Sätze dauerhaft um (`O3:0000`). Das Autosave schreibt **vor** der Wertung, der Dialog
**danach** (T6a) – die Satzreihenfolge der beiden Stände kann sich also unterscheiden (bestätigt an `s5-2`, unten). `O3:0000`
tauscht Steuerart `DS:E5A6` und Zeiger `DS:3BE8` mit und setzt +00h und Self+10h auf den neuen Index (`analyse/runde.md`
„Satzreihenfolge“, S4); Steuerart und Intelligenz bleiben also beim Satz (an den Ständen bestätigt, Teil 3 unten).

## Verhalten

- **Wann gesichert wird** (T6a–T6c): nach jedem Spiel einer Schlacht (`O3:796B`): mit Autosave (`DS:4818`) unter dem Namen
  `DS:4822`, danach Wertung; ist „Save“ in der Wertung gewählt (`DS:4816`), Dialog `O3:46DE` nach der Einzel- und nach der
  Teamwertung. Dialog: **S** Sichern, **N** neuer Name, **C** Abbruch, **A** Autosave umschalten, **Q** Sichern und Programmende;
  Vorschlag `GAMEn` mit dem ersten n ohne Datei. Boss-Taste (`UC02`): Sichern unter dem beim Drücken von F10 aktuellen Verzeichnis + `\BOSS` (also `BOSS.TWS` im Spielordner), dann `Halt(0)` (`analyse/speichern.md` SP13, SP14).
  Dialog und Autosave sichern damit **zwischen zwei Spielen**; die Boss-Taste sichert jederzeit, also auch mitten in einer
  Runde (`BOMB.DOC` „Boss Key“). Gelände und Panzerlage der Runde stehen in keinem Fall in der Datei.
- **Laden** (T6d): nur über „Load Game“ im Hauptmenü (`DS:4817`); Auswahl aus `*.TWS` im aktuellen Verzeichnis (Namen bis 10
  Zeichen), danach ohne Spielerauswahl und Teams weiter in der Spielfolge. Keine Datei: „No Save Files Found“, Taste, `Halt(0)`.
  Nach dem Laden setzt `O3:7847` ohne Mischen und Runde bei der Wertung des gesicherten Spiels ein, dann wie nach jedem Spiel
  (`analyse/speichern.md` SP4); der gewählte Name wird Autosave-Name `DS:4822` (SP9), und am regulären Ende der Schlacht löscht das
  Spiel die Datei dieses Namens (SP11).
- **Prüfung** (T3d): nur der Kopf (Pascal-Vergleich über die 30 Byte); ungleich → „Save File is not valid!“, Taste, `Halt(0)`.
  Sonst keine Prüfung: kein E/A-Fehlertest (`{$I-}`, T2d); eine zu kurze Datei lässt die übrigen Variablen teilweise unverändert
  (`BlockRead` ohne Ergebnisvariable setzt nur `InOutRes`, T1c), zusätzliche Byte werden nicht gelesen.
- **Nicht gespeichert:** `RandSeed`, die Geschwindigkeits- und Anzeigeoptionen aus `BOMB.CFG` (TS, FS, ES, SS, LS, Maus,
  Palette, Video, Boss-Speicher), Sätze und Steuerarten über der Spielerzahl, Laufwerte der Runde außer den globalen Werten oben.

## Leser (Runde 2)

`SavedGame.Read` vergleicht den Kopf exakt, liest die 26 globalen Werte, je Spieler Satz und Steuerart, bei Steuerart 3 die 7 Byte
der Intelligenz, dann die Teamtabelle; Byte dahinter bleiben als `TrailingBytes` erhalten (das Original liest sie nicht). Jeder Teil
behält seine Rohbytes, `ToBytes()` setzt sie bytegleich zusammen. Typisiert sind nur die oben belegten Felder, alles andere bleibt
roh. Abweichungen vom Original, je `[APPROX]` im Code: zu kurze Datei und Spielerzahl außerhalb 1..10 werden abgelehnt (das Original
prüft beides nicht; beim Laden im Spiel führt die zu kurze Datei wie R4-B4 mit Meldung ins Hauptmenü, die falsche Spielerzahl
beendet wie der falsche Kopf); ein Längenbyte über der Kapazität eines `String[13]` wird gekürzt; `RandSeed`-Verbrauch des Ladens (T5c) ist
nicht nachgebildet.

**Abbildung in Core (Runde 4, Spur `speichern`):** `Core/Save/SaveImage` baut aus einem Stand die Sätze der Schlacht
(`BattleRecords`) und die globalen Werte (`SaveGlobals`) und verbraucht dabei `Random` wie das Original (je Computer die Auswahl
der Art, SP3 in `analyse/speichern.md`); Sichern schreibt die Werte der Schlacht über die geladenen Bytes je Satz, unbelegte Bytes
bleiben erhalten. Alle 14 Originalstände werden nach dem Laden bytegleich gesichert, `RandSeed` danach wie in der Probe
(`SaveImageOriginalTests`).

## Abgleich mit Originalständen (Sitzung 3, R2-D10 = A)

Vier Stände im Referenz-Repo (`original/spielstaende/`), alle 2 Menschen ohne Team Play, 890 Byte, Länge nach der Formel, keine Byte
hinter der Teamtabelle; Rundreise bytegleich (`SavedGameOriginalTests`). Werte gegen die Bilder `bilder/runde-1/`:

| Stand | Bild | Übereinstimmung |
|---|---|---|
| `ablauf1-GAME1` | `s3_08`, `s3_20` | `DS:47E2` = 1 („1 Game Played out of 10“), `DS:E8A6` = 10; Satz 1 „Player 2“, +6Ah = 1, +13h = 4490; Satz 2 „Player 1“, 0, 50 |
| `ablauf1-GAME1` | `s3_09` | Geld (+13h − +17h) 4490, Incinerator (Waffe 1) 28 |
| `ablauf1-GAME1` | `s3_02`, `s3_05` | `DS:E8A2` = −92 zu „Wind: 92 ←“; +1Fh = 1 zu „Direction (→)“ (Player 2), −1 zu „(←)“ (Player 1) |
| `ablauf1-GAME2` | `s3_12` | `DS:47E2` = 2; „Player 2“ 1 Sieg, 4830; „Player 1“ 1 Sieg, 4540 |
| `ablauf1-GAME2` | `s3_10`, `s3_17` | „Player 2“ +17h = 4000 und Ball 'O' Dirt (Waffe 13) = 10; „Player 1“ Geld 4540, Incinerator 25 |

Die Optionen ab `DS:E8A4` entsprechen in allen vier Ständen den Voreinstellungen von `BOMBCFG.EXE`; Wind- und Wandwert der Runde
gleich der Option (Normal, keine Wand).

**Beobachtungen (nicht typisiert, ohne Codebeleg):**

- **Satzreihenfolge (#71):** In allen vier Ständen steht „Player 2“ (höhere Punkte) vorn. Satz +00h ist dabei die Position in der
  Datei (1, 2), nicht die Nummer im Namen; Teamwort +66h (Anfangswert Spielernummer n, `spielerauswahl.md` §6) und Farbteiler +60h..+64h
  sind mit dem Spieler mitgewandert. Die Wertung tauscht die Sätze also; +00h setzt `O3:0000` auf den neuen Index (`analyse/runde.md`, S4).
- **+1Bh** = 272 bei „Player 2“ in `ablauf1-GAME1` gleich „Power: 272“ in `s3_05` – Kraft, inzwischen belegt (Satztabelle oben).
- **+23h** ist nach dem Spiel beim Sieger ≠ 0 (`ablauf1-GAME1`: „Player 2“ 1, „Player 1“ 0; `ablauf1-GAME2` umgekehrt, passend zu den
  Siegen in `s3_12`).
- **Fremdtext:** In `ablauf1-*` stehen nicht nur in der Teamtabelle (ab Offset 307) Speicherreste eines anderen Programms, sondern
  auch in `DS:47E6`/`DS:47E8` (Offset 38–41, Text statt Zahl); diese beiden Variablen wurden in der Schlacht also nicht beschrieben.
  In `frisch-*` sind sie 0, die Teamtabelle ist dort ganz 0.
- `DS:47D8` = 10 in drei Ständen, 2 in `frisch-GAME2`; Bedeutung weiter unbelegt.

## Abgleich mit Originalständen (Sitzungen 5 und 6, Spur `tws-abgleich`)

Zehn Stände im Referenz-Repo (`original/spielstaende/`, README dort; Bilder `bilder/runde-1/`), Nr. wie in der Liste unten.
Tests: `SavedGameSessionTests`.

**Rundreise und Länge (Teil 1).** Alle zehn Stände lesen sich mit der in der README notierten Spieler- und Computerzahl, haben
die Länge nach der Formel, keine Byte hinter der Teamtabelle und werden bytegleich zurückgeschrieben. Menschen haben Steuerart 1
(Tastatur), Computer 3 mit Intelligenzblock.

| Stand | Nr. | Spieler | Computer | Team Play | Länge |
|---|---:|---:|---:|---|---:|
| `s5-1-grundfall` | 1 | 2 | 0 | nein | 890 |
| `s5-2-autosave`, `s5-2-dialog` | 2 | 2 | 0 | nein | 890 |
| `s5-3-computer` (ersetzt), `s6-3-computer` | 3 | 10 | 8 | nein | 1.890 |
| `s5-4-teams` (ersetzt), `s6-4-teams` | 4 | 6 | 3 | ja | 1.383 |
| `s5-5-einkauf` | 5 | 2 | 1 | nein | 897 |
| `s5-6-optionen` | 6 | 2 | 0 | nein | 890 |
| `s5-7-boss` (`BOSS.TWS`) | 7 | 2 | 0 | nein | 890 |

**Werte gegen Bilder (Teil 2, Nr. 1, 2, 5, 6, 7).** Bilder `bilder/runde-1/s5_*`, Spielverlauf aus der README der Aufnahme:

| Stand | Bild | Übereinstimmung |
|---|---|---|
| `s5-1-grundfall` | `s5_02` | `DS:47E2` = 1, `DS:E8A6` = 10; Satz 1 „Player 1“ 1 Sieg, 4500; Satz 2 „Player 2“ 0, 0 |
| `s5-1-grundfall` | `s5_01`, README | `DS:E8A2` = 37 zu „Wind: 37 →“; „Player 1“ +1Fh = −1 zu „Direction (←)“, +1Dh = 44 und +1Bh = 271 zum Treffer (Winkel 44, Kraft 271) |
| `s5-2-dialog`, `s5-2-autosave` | `s5_07`, `s5_09`, `s5_06`, README | `DS:47E2` = 2, `DS:E8A2` = 45 („Wind: 45 →“); „Player 1“ 1 Sieg, 4490, +1Dh = 45, +1Bh = 239 (Treffer 45, 239); „Player 2“ 0, 0. Reihenfolge wie `s5_07` nur im Dialog-Stand, im Autosave „Player 2“ vorn |
| `s5-5-einkauf` | `s5_21`, `s5_16` | `DS:47E2` = 14, `DS:E8A6` = 15 (Add +5); „Player 1“ 10 Siege, 37480; „Mr. Stupid“ 1 Sieg, 1500 (README der Aufnahme nennt bei `s5_16` 1900, das Bild zeigt 1500) |
| `s5-5-einkauf` | `s5_22`, `s5_19` | Geld 3480 (+13h 37480 − +17h 34000); Incinerator (Waffe 1) 0, Mark II (Waffe 2) 10, Herb's Guide (Lenksystem 0) 5, Inertia Damp. (Abwehr 1) 100 |
| `s5-6-optionen` | `s5_11` | Crumble 30, Wände 5 (RND), Trail aus, Inviso an („Ball Visible: NO“), Tanks Fall an, Computer kaufen an, Hintergrund 0 (None), Wind 5 (RND), Team Play aus |
| `s5-6-optionen` | `s5_12`, `s5_15` | `DS:47EC` = 2 (ELASTIC), `DS:4814` = 1, `DS:4815` = 0; `DS:E8A2` = 45; `DS:47EE` = 2 → Satz 2 „Player 2“ am Zug, +1Fh = −1 („Direction (←)“); `DS:47E2` = 1, beide 0, 0 |
| `s5-7-boss` | `s5_14` | `DS:47E2` = 2 („2 Games Played“, die unterbrochene Runde zählt); „Player 2“ vor „Player 1“, beide 0, 0; Optionen ab `DS:E8A4` gleich `s5-6`; +23h bei beiden ≠ 0 (mitten in der Runde) |

`s5-1` und `s5-2` haben die Voreinstellungen von `BOMBCFG.EXE` (`BOMB.CFG` der Aufnahme: `standard.CFG`).

**Computer und Teams (Teil 3, Nr. 3, 4, 7).**

| Stand | Bild | Übereinstimmung |
|---|---|---|
| `s6-3-computer` | `s6_05`, `s6_08`, `s6_02` | `DS:47E2` = 1; Reihenfolge und Werte wie die Wertung: „Player 1“ 1 Sieg, 10100; Rifleman 5830; Wind Master 5790; Windless Wit 2870; „Player 2“ 2280 (README der Aufnahme: 2200); Lob & Shoot 370; Lob & Shoot, Lobber, Mr. Stupid, Twanger 0; `DS:E8A2` = −38 („Wind: 38 ←“). Random wurde ein zweiter Lob & Shoot; alle Arten 1..7 kommen vor |
| `s6-4-teams` | `s6_17`, `s6_21`, `s6_15` | Einzelwertung: „Player 2“ 1 Sieg, 9410; Lobber 0, 3000 (README: „Lobber 1 Win“, das Bild zeigt 0); „Player 3“ 2470; „Player 1“ 2290; Rifleman 30; Mr. Stupid 0; `DS:E8A2` = −46 („Wind: 46 ←“) |
| `s6-4-teams` | `s6_11`–`s6_14`, `s6_19` | Satz +66h: Team 1 = „Player 1“ + Mr. Stupid, Team 2 = „Player 2“ + Lobber, Team 3 = „Player 3“ + Rifleman; Teamtabelle Einträge 1–3 „Team 1“ … „Team 3“, +0Eh = 0, +0Fh = 2; Teamwertung = Summen der Mitglieder: Team 2 12410 und 1 Sieg / 2 = 0.50, Team 3 2500, Team 1 2290 |

- **Intelligenz gehört zum Satz** (alle Stände mit Computern, auch die ersetzten `s5-3`, `s5-4`): die Art nennt den Namen des
  Satzes, Self+10h ist die Position in der Datei wie +00h, +0Bh ist 0, +0Eh liegt in der Menge der Art (T5c). Steuerart und
  Intelligenz stehen also beim Satz – wie `O3:0000` sie tauscht (`analyse/runde.md` „Satzreihenfolge“; #71 damit auch am Stand
  bestätigt).
- **Teamtabelle** (`s6-4`, `s5-4`): genau wie der Aufbau `O2:35D6–374C` (`spielerauswahl.md` §8, `Core/Setup/TeamPlay.CreateTeams`):
  gelöscht, dann für t = 1..Spielerzahl Mitglieder gezählt, „alle Computer“ aus den Steuerarten, Name „Team “ + Zahl der Teams mit
  Mitgliedern bis t. Teams 4–6 ohne Mitglied behalten daher „alle Computer“ = 1 und den Namen „Team 3“; Team 0 und 7–10 bleiben 0,
  ebenso +11h..+34h jedes Eintrags.
- **Satzreihenfolge:** Autosave (`s5-2-autosave`) und Boss-Taste (`s5-7-boss`) haben die Reihenfolge des Spielfelds (links … rechts,
  gemischt von `O3:2417` vor jeder Runde; `s5_06`: „Player 2“ links), der Dialog (`s5-2-dialog`) die der Wertung (`O3:5AEF`).
- **`BOSS.TWS`** (mitten in Spiel 2, Optionen Wind und Wände RND): Wind der Runde 0 (None) mit `DS:E8A2` = 0, Wand der Runde 2
  (Elastic) mit `DS:4814` = 1, `DS:47EA` = 2, `DS:47EE` = 1, +23h bei beiden ≠ 0 – stimmig mit T7a–T7c; ein Bild des Spielfelds
  fehlt (der Boss-Bildschirm verdeckt es).

**Beobachtungen (Teil 4).** Typisiert sind jetzt die Satzfelder, die die Analyse der Runde (`analyse/runde.md`) mit Fundstelle
belegt (Satztabelle oben), und `DS:47D8`; die Stände bestätigen sie:

- **Zähler:** `s5-1` (11 Schüsse, „Player 1“ beginnt, trifft und tötet mit Schuss 11): +5Eh und +70h 6 / 5, +72h 1 / 0, +6Ch und +6Eh
  bei „Player 1“ 1 / 1. `s5-2` (Vorrunde mit Strg+M, dann 8 Schüsse, „Player 2“ beginnt): +5Eh 4 / 4, +70h „Player 1“ 5 (einer aus der
  Vorrunde), „Player 2“ 4, +72h je 1. `s6-4`: +70h und +5Eh der drei Menschen ergeben je 26 (README: 26 Schüsse der Menschen).
- **Panzer:** „Player 1“ in `s5-1` +0Fh = 292, +11h = 112 – gemessen in `s5_01` (Mitte der unteren Zeile des roten Panzers).
- **Energie +21h und +68h:** Das Autosave `s5-2` hat bei „Player 1“ noch die Energie des Rundenendes (99, +68h = 1), der Dialog-Stand
  100 bei beiden; zwischen Autosave und Dialog wird die Energie also zurückgesetzt – wo, ist nicht untersucht (Beobachtung).
- **`DS:47D8`:** 10 (Radius der Incinerator-Explosion) in allen Ständen, in denen alle Spieler Waffe 1 gewählt haben; 2 (Hand
  Grenade) in `s5-5`, wo beide +24h = 11 haben. In `frisch-GAME2` 2, sonst 10 (Sitzung 3).
- **Nicht belegt, bleiben roh:** `DS:47E6` (0 in allen neuen Ständen, Fremdtext in `ablauf1-*`), `DS:47E8` (kein Zugriff im Code;
  0 bzw. Fremdtext), Satz +0Bh der Intelligenz (immer 0). +1Dh/+1Fh (Rohrwinkel, Richtung) und +23h (im Spiel) waren schon typisiert;
  die Stände passen dazu (Treffer-Winkel 44 und 45, „Direction“ der Bilder, +23h ≠ 0 beim Sieger bzw. in `BOSS.TWS` bei beiden).

**Laden (Nr. 8, nur zugeordnet; Verhalten nach dem Laden `O3:7847` gehört in die Speichern-Spur).** Erstes Bild nach dem Laden:
`s5_04` → `s5-1`; `s5_09` → `s5-2-dialog` (beide hießen `GAME2`, der Dialog schrieb zuletzt); `s5_25` → `s5-3`, `s6_07`/`s6_08` →
`s6-3`; `s5_32` → `s5-4`, `s6_20`/`s6_21` → `s6-4`; `s5_21`, `s5_22` → `s5-5`; `s5_15` → `s5-6`; `s5_14` → `s5-7-boss`. Jedes zeigt
die Wertung in der Reihenfolge der Sätze im Stand mit dessen Werten (Tests der Teile 2 und 3 nutzen diese Bilder).

## Benötigte Originalstände (DOSBox-Aufnahme)

Vorhanden: vier Stände von Sitzung 3 (oben), sie decken Nr. 1 ab. Nr. 1–8 aufgenommen in den Sitzungen 5 und 6 (10.12.2026,
Nr. 3 und 4 aus Sitzung 6); Abgleich in Spur `tws-abgleich` (Runde 4). Je Stand die Einstellungen und den Spielverlauf notieren (`docs/vorlagen/dosbox-aufnahme.md`):

1. **Zwei Menschen, kein Team Play**, Voreinstellungen, nach Spiel 1 mit dem Dialog gesichert (Name merken) – Grundfall, Länge 890.
2. **Derselbe Spielverlauf mit Autosave** – Vergleich Autosave (vor der Wertung) und Dialog (danach): Satzreihenfolge (#71).
3. **Zehn Spieler, davon Computer jeder Art** (Mr. Stupid … Wind Master, dazu Random) – Intelligenzblöcke, Länge, Arten 1..7.
4. **Team Play mit drei Teams**, gemischt Mensch/Computer – Teamtabelle, Satz +66h.
5. **Nach einem Einkauf** mit Waffen, Lenksystem und Abwehr – Satz +2Ah..+5Dh, +13h/+17h.
6. **Optionen abweichend** von `BOMB.CFG` (Wind Random, Wände Random, Hintergrund Auswahl, Crumble ≠ 10, Inviso, Trail aus) –
   globale Werte, `DS:47E4`/`DS:47EC` gegen die Optionen.
7. **Boss-Taste** während einer Runde – `BOSS.TWS`: welche Rundenwerte (`DS:47EA`, `DS:47EE`, `DS:E8A2`) mitten im Spiel stehen.
   Bedienung (`BOMB.DOC` „Boss Key“): **F10** zeigt eine Schein-DOS-Eingabe, erst **ESC** beendet und sichert als `BOSS`;
   die **Leertaste** kehrt ohne Sichern ins Spiel zurück. Nach der Aufnahme im DOSBox-Verzeichnis nachsehen und notieren,
   wo `BOSS.TWS` liegt (Herkunft des Pfads ist nicht untersucht).
8. Danach je Stand **Laden** und ein Bildschirmfoto der ersten Wertung bzw. Runde – Verhalten nach dem Laden (`O3:7847`).
