# Analyse `ton` – Tonfolgen (Runde 5)

Spur `ton` (R5-D2 = B), Teil 1: Probe und Verzeichnis. Grundlage: [re-grundlagen.md](re-grundlagen.md) §5 (Ton nur über
`Crt.Sound`/`NoSound`, PIT-Kanal 2), [runde.md](runde.md) §5 und §6 (Schuss, Bilder, Zug), [feld.md](feld.md) §9 (Todesbilder).
Hier stehen nur eigene Beschreibungen mit Dateioffsets; Folgen und Listen der Probe liegen in `analyse/ton/` (Schutzordner).

## 1. Ton im Original

- **Befehle:** `Crt.Sound(Hz)` `11F8:02C7` (PIT-Teiler `1234DDh / Hz`, Lautsprecher an), `Crt.NoSound` `11F8:02F4` (Lautsprecher
  aus), `Crt.Delay(ms)` `11F8:029C`. Ein Ton ist kein Paar aus Frequenz und Dauer: er klingt von `Sound` bis zum nächsten `Sound`
  oder `NoSound`; dazwischen liegen `Delay` und die Rechen- und Zeichenzeit (Flugton, Explosionsringe ohne `Delay`).
- **Zahl der Aufrufe** (`ton.py befunde` T1, T5, eigene Disassembly mit `ndisasm`): **108** `Sound` (O4 57, O5 30, O6 11, O7 10),
  43 `NoSound` (O4 12, O5 12, O6 6, O7 6, `U431` 5, `UC02` 2), 84 `Delay`. **Korrektur zu `re-grundlagen.md` §5 (H4: bis #306 105):**
  die Bytesuche von `bombre.py` las das Muster `9A` in `mov ax,029Ah` (666 Hz) vor `O4:0253`, `O4:1B6B` und `O4:38FB` als
  Fernaufruf und übersprang dabei den echten Aufruf dahinter; seit #306 sucht sie mit Überlappung und findet 108 (H4). Die Probe trifft alle drei Stellen (§4). Außerhalb von O4–O7 gibt es keinen
  `Sound` (im Titel O1 kein Ton, wie in Sitzung 1 gehört).
- **Bedingung** (T2, T3): **jeder** `Sound`-Aufruf liegt hinter `cmp byte [DS:E8B3],0` mit Sprung über den Aufruf („Effect“,
  `RoundSettings.Sound`/`TurnSettings.Sound`). Nur die beiden Flugtöne `O4:0C2F` und `O4:24C5` hängen zusätzlich an
  `DS:E8B2` („Flying“): Flugton nur bei **beiden** an. Die Annahme der Spurbeschreibung ist damit belegt. Die Probe bestätigt es
  (§4): ohne Effect kein `Sound`, auch nicht bei Flying an.
- **Ohne Ton** bleiben die `NoSound`-Aufrufe und die `Delay(ES/FS/TS/LS)` der Bilder (ungeprüft durch `DS:E8B3`); die `Delay`
  **innerhalb** der Tonblöcke (Abschuss, Zug, Laser) entfallen mit dem Ton. Ausnahme Aufladen des Lasers: dort steht
  `Delay(LS div [DS:4742])` **vor** der Effect-Prüfung (`O4:3789` vor `O4:378E`, ebenso `O4:37F9` vor `O4:37FE`) und bleibt auch
  ohne Ton (#305). Der Zufall ändert sich: viele Frequenzen ziehen
  `Random` (§3), mit Ton ist `RandSeed` nach Schuss oder Bild ein anderer (`folgen.tsv` 1 und 34: `78E86653` mit, `DD9548FA` ohne
  Ton). Core bildet diese Zufallsaufrufe schon nach (`settings.Sound` in `Core/Shot`, `Core/Round`).

## 2. Probe `tools/reverse-engineering/ton.py`

| Aufruf | Ergebnis |
|---|---|
| `python3 -I tools/reverse-engineering/ton.py befunde` | SHA-256 von Crt `029C–02FA` und O4–O7 ganz; Behauptungen T1–T5 (Zahl, Bedingung, Ereignis je Stelle); 10/10 ok |
| `… verzeichnis` | `analyse/ton/verzeichnis.tsv`: je `Sound`-Aufruf Block, Prozedur, Stelle, Dateioffset, Bedingung, Argument, Ereignis, Treffer der Probe |
| `… folgen [--only I …] [--jobs N]` | feste Fallliste → `analyse/ton/folgen.tsv` (Zahl der Befehle, SHA-256 der Folge, `RandSeed`, Treffer je Stelle) und `analyse/ton/folgen/<nr>.txt` (ganze Folge) |
| `… run --case I` | ein Fall, Befehle mit Aufrufstelle |

Die Probe startet die Fälle von `feld_schuss.py` (Schuss), `tod.py` (Runde mit Todesbildern und Blitz) und `zug.py` (Zug) und
schreibt jeden Aufruf von `Sound`, `NoSound` und `Delay` mit Rücksprungstelle mit (Fallen an den Einsprüngen in `11F8`; `Delay` wird
übersprungen, `Sound`/`NoSound` laufen). Effect und Flying setzt sie an den Waffeneinsprüngen `O4:01B7`, `O4:13D4`, `O4:3426` und
am Zug `O7:040C` (die anderen Proben schalten Flying fest aus). **Folge als Text:** `S<Hz>`, `N`, `D<ms>` dezimal, mit einem
Leerzeichen getrennt; die C#-Tests (Teil 2) vergleichen Länge und SHA-256 (UTF-8) dieses Texts.

Fall 24, 25 und 28 („oben aus dem Feld“): `iy < −5000` ist vom Feld aus nicht erreichbar (|vy| ≤ 30 erlaubt höchstens 4500 Pixel
Höhe, §5.4 `runde.md`); die Probe stellt den Schützen dafür auf y = −4980 (Satz +11h, beim Waffeneinsprung geschrieben).

## 3. Verzeichnis der 108 Tonstellen

Alle Stellen: Bedingung Effect (Flugton: Effect und Flying). Frequenzen ohne Einheit in Hz, `Random(n)` = `System.Random(Word)`,
`Delay` in ms. Treffer = Zahl der `Sound`-Aufrufe an diesen Stellen in allen Fällen von `folgen.tsv` (jede Stelle ≥ 1).

| Ereignis | Stellen (`BOMB.OVR`) | Töne | Fälle |
|---|---|---|---|
| Abschuss ballistisch | `O4:01F9–02D1` (`0x10EFE–0x10FD6`), 13 Stellen | 111, 222, 333, 444, 555, 666, 777, 888, 999, 1111, 1333, 1777, 2111 mit `Delay` 3, 3, 5, 5, 5, 5, 5, 5, 5, 9, 13, 17, 20, dann `NoSound` | 0–4, 6, 8–25, 35–43 |
| Flugton ballistisch | `O4:0C2F` (`0x11934`), Effect + Flying | `600 − 2·iy` je Teilschritt (`runde.md` §5.3), ohne `Delay` | 18, 25 |
| Schuss oben aus dem Feld | `O4:1194–11CA` (`0x11E99–0x11ECF`), 4 | 1525/15, 4674/5, 222/10, 121/14 (Hz/`Delay`), `NoSound`; nur Wand 0 und Warp (`DS:4814` = 0), iy < −5000 | 24, 25 |
| Abschuss MIRV | `O4:1B11–1BE9` (`0x12816–0x128EE`), 13 | wie ballistisch | 7, 26–28 |
| Flugton MIRV | `O4:24C5` (`0x131CA`), Effect + Flying | wie ballistisch | 27 |
| MIRV oben aus dem Feld | `O4:2C94–2CCA` (`0x13999–0x139CF`), 4 | wie ballistisch, je Teil | 28 |
| Laser: Aufladen | `O4:371E`, `379D`, `380D`, `3879` (`0x14423–0x1457E`) | `50 · DS:4740` in vier Schleifen über den Zähler `DS:4740` (100, 200, 200, 100 Töne), teils mit `Delay` | 5, 29–32 |
| Abschuss Laser | `O4:38A1–3979` (`0x145A6–0x1467E`), 13 | wie ballistisch | 5, 29–32 |
| Laser: Strahl | `O4:3D24`, `3F3D`, `3FDA` (Funken: `Random(500·k) + 500`, k = `DS:4742`), `O4:40F1` (je Schritt `Random(12·E) + 100`, E Strahlenergie) | – | 5, 29–32 |
| Todesbild 0 `O5:001F` | `O5:009C–07F7` (`0x161D8–0x16933`), 11 | `Random(500)` je Splitter, Real-Formel (`O5:043A`), `Random(2500)` in den Ringen, `Random(1300 − 40·n)`, `Random(100·i + 600)` | 35 |
| Todesbilder 1, 3 `O5:0DA0` | `O5:0A1F`, `0AFA`, `0CAC` | `Random(500·k) + 100` je Teilchen | 36, 38 |
| Todesbild 2 `O5:1BDE` | `O5:1C5C–246F`, 11 | wie Bild 0, zuletzt `Random(200)` | 37 |
| Todesbild 4 `O5:2662` | `O5:288A` | `Random(1000) + 100·DS:474C` (LongInt) je Ring | 39, 43 |
| Todesbild 5 `O5:28DE` | `O5:291D`, `2962` | `100·i + 2000` | 40 |
| Todesbild 6 `O5:29A0` | `O5:2A02`, `2A4C` | `100·i + 2000` (Flackern) | 41 |
| Explosion: Ringe | `O6:0305` (`0x19231`) | `Random(500) + 500` je Ring (`runde.md` §5.6 K1) | 1–4, 7, 11, 19, 26–28, 35–43 |
| Explosion: Palettenläufe | `O6:03AF`, `0442`, `04D7` | `Random(500) + 250`, `Random(500) + 3`, `Random(250) + 3` je Schritt mit `Delay(ES)` | wie Ringe |
| CRI: Sirene | `O6:090C`, `0925` | jeder Wert 1000 → 30000 und 30000 → 1000 einzeln (58.002 Töne), dann `NoSound`; 522 ms, §12.10 | 20–23 |
| CRI: Gelände | `O6:0D42` | `Random(500) + 1` je Ast und Schritt (`runde.md` §5.7 K5) | 6, 8–10 |
| Sonic Blaster | `O6:0EBF`, `0F38` | `Random(…) + 3000` (100 Takte) und `Random(…) + 3500` (100 Takte), je `Delay(ES)` | 12 |
| Xplosive Dirt | `O6:140B` | `Random(200) + 100·i` je Korn (`runde.md` §5.7 K8) | 17 |
| Blitz `O6:14C5` | `O6:181F` | `Random(600) + 600` je Bahnpunkt (`runde.md` §5.9 K13) | 42, 43 |
| Zug: Winkel | `O7:0A3E` 1750 (+), `0A57` 2000 (−) | Ton, `Delay(10)`, `NoSound` | 45, 48 |
| Zug: Kraft | `O7:0B7F` 1500 (−), `0B98` 2500 (+) | wie Winkel | 46, 47 |
| Zug: Laserkraft begrenzt | `O7:0C59` 1500, `0C6B` 2500 | je `Delay(10)`, `NoSound` | 47 |
| Zug: Richtung | `O7:0DDF–0E15` | 1750, 2000, 1500, 1250 je `Delay(5)`, `NoSound` | 45, 49 |

`[APPROX]` Die Formeln der Todesbilder 0, 2 und des Lasers sind aus den Argumentrechnungen vor dem Aufruf gelesen, nicht im
Einzelnen geprüft; belegt ist die Folge je Fall (Länge und SHA-256 der Probe). Teil 2 vergleicht dagegen (§5).

## 4. Folgen der Probe (Stand 11.12.2026)

51 Fälle (`ton.py` `CASES`): jede Waffe 0..17 mit Ton ins Gelände neben Panzer 2, Flugton, Volltreffer, CRI auf Panzer 2, „oben aus
dem Feld“, MIRV (auch mit Flugton), Laser (Panzer, Gelände, Schild, Elastic), jedes Todesbild 0..6 (`tod.py` Runden 1..7), Blitz
(Runden 17 und 18), Zugbefehle (`zug.py` Züge 3, 8, 10, 16, 39) und Gegenfälle ohne Ton. Ergebnis:

- **Alle 108 Stellen getroffen** (`verzeichnis.tsv`, keine Stelle mit 0 Treffern).
- **Ohne Effect kein `Sound`**, auch bei Flying an (Fall 33: nur `N N`); Baby Missile ohne Ton (34) und Todesbild 0 ohne Ton
  (44): nur `NoSound` und `Delay`; Zug ohne Ton (50): nur `Delay(TS)`.
- Dirt 13..16 und Lead Ball ohne Treffer klingen nur beim Abschuss (29 Befehle); Lead Ball hat kein Einschlaggeräusch.
- Nach dem Schuss ruft O4 immer `NoSound` (`O4:1303`, `O4:136E`), auch ohne Ton.

## 5. Befehlsfolgen in Core (Teil 2)

`Core/Sound`: `SoundCommand` (`Sound`/`NoSound`/`Delay`), `ISoundOutput`, `SoundRecorder`, `SpeedOptions` (TS, FS, ES, LS; Voreinstellung
der Beispielkonfiguration 8, 5, 8, 5). `ShotSettings` und `RoundSettings` haben `Output`, `FlySound` und `Speeds`; der Zug gibt seine
Töne wie bisher als `TurnWait` aus. Alle 51 Fälle von `folgen.tsv` sind bitgleich (Länge, SHA-256, `RandSeed`;
`tests/BombRedone.Core.Tests/Sound/SoundProbeTests.cs`, Daten aus `ton.py csharp`). Belege, die dabei dazukamen:

- **MIRV:** `O4:13DB–13EB` setzt ES für die Dauer des MIRV auf ES div 5 und `O4:3419` zurück; die Explosionen der Teile warten
  kürzer (`Delay(1)` bei ES 8).
- **Laser:** das Aufladen spielt schon in der Rampenrechnung `O4:35E4–372A` je Stufe `50·i`, dann je Schritt `SetRGB`,
  `Delay(LS div k)`, Ton; im letzten Lauf Ton vor `Delay(LS div 2)`. Funken am Panzer je `Delay(LS)` (`O4:3F46`), je Strahlschritt
  `Delay(LS)` (`O4:40C9`) vor dem Ton `Random(12·E) + 100`.
- **Todesbilder:** Flugton der Splitter `5·(y_Satz − y) + 1500` (`O5:043A`, `O5:20FB`); Teilchen und Funken je `Sound`, sofort
  `NoSound`; Bild 6 wartet je Schritt ES oder 0 (`Random(2)`).
- **Rundenschleife:** `NoSound` nach dem Schussprotokoll (`O4:4B52`) und nach jedem Durchgang der Todesschleife (`O4:4D67`); Fallen
  je Zeile `Delay(FS)` (`O7:030C`).
- Fall 28 der Probe („MIRV oben aus dem Feld“) läuft mit Detonation 2 (keine Explosion): mit Explosion zeichnet der MIRV alle Panzer
  neu, auch den Schützen bei y = −4980 außerhalb des Bildschirmspeichers.

## 6. Synthese (Teil 3)

`BombRedone.Audio.SpeakerSynth` (Projektreferenz `Audio → Core`; `Core` kennt `Audio` nicht) setzt die Befehle in PCM um (16 Bit,
mono, Abtastrate frei, Voreinstellung 44.100 Hz): `[ORIGINAL]` `Crt.Sound` `11F8:02C7` teilt `1234DDh div Hz` und ändert für
Hz ≤ 18 nichts (`cmp dx,bx` mit DX = 12h), `NoSound` schaltet aus. `[APPROX]` ideale Rechteckwelle (⌈Teiler/2⌉ Takte hoch,
⌊Teiler/2⌋ tief), Zeit vergeht nur mit `Delay` (Bruchteile eines Samples werden mitgezählt), neuer Teiler sofort mit fortlaufender
Phase. Töne mit `Delay` über 2500 Hz sind seit #440 bandbegrenzt (`[APPROX]` A163, §12.13). Seit #418 kann der Aufrufer einem Ton eine eigene Dauer geben, auch unter einem Sample; solche Töne sind bandbegrenzt (§12.10).
Der frühere Platzhalter `Tone` (Frequenz und Dauer) entfällt. Tests: `tests/BombRedone.Audio.Tests/SpeakerSynthTests.cs`
(feste Folgen, erwartete Samples von Hand gerechnet).

## 7. Desktop und „Sound Options“ (Teil 4)

- **Menü:** `SoundOptionsScreen` nach `O2:09E7` (`anforderungen/menue.md` §7), pixelgleich zu `s2_02`–`s2_04`; Werte in
  `SoundOptionsSettings` (aus `BOMB.CFG`, ohne Datei Effect ON, Flying OFF).
- **Weitergabe:** der Zugtreiber (`PlayfieldTurnDriver.Output`) reicht die `TurnWait` `Sound`/`NoSound`/`Delay` des Zugs weiter,
  die Runde ihre Befehle über `RoundSettings.Output`; Reihenfolge wie Core allein (`PlayfieldRoundScreenTests`).
- **Desktop:** `SpeakerOutput` (`DynamicSoundEffectInstance`, 44,1 kHz mono) spielt die Samples von `SpeakerSynth`; Effect/Flying aus
  dem Menü gehen in `RoundSettings`, `TurnSettings` und den Spielstand (`SaveGlobals.FlySound`); Delays TS/FS/ES/LS aus `BOMB.CFG`.
  Die Befehle eines Schusses entstehen beim Rechnen, die Bilder folgen danach: Seit #400 setzt `FramePacedSoundOutput` die
  Befehle auf die Zeitachse der Bilder (§12), seit #411 gibt `SampleQueue` die Samples nach der Zeit des gezeigten Bilds aus
  (§12.5); über 20 s Rückstand werden weitere
  Delays verworfen, während einer Wiedergabe seit #440 erst über 120 s (10,6 MB Samples, belegt 16,8 MB; reicht auch für lange Blitzfolgen aus `RoundPlay.DeathLoop`, gemessen 74,8 s; Reviews #441 P3-2, #445 P3-2). Ohne Audiogerät bleibt das Spiel stumm.

## 8. WAV-Auswerter (Teil 5)

`tools/reverse-engineering/ton_wav.py` (nur Standardbibliothek; Aufnahmen nur im Schutzordner `ton/` bzw. im Referenz-Repo) für
die Gegenprobe der Spur `abgleich-s7`:

| Aufruf | Ergebnis |
|---|---|
| `python3 -I tools/reverse-engineering/ton_wav.py analyse WAV` | Töne der Aufnahme: Beginn, Dauer, Frequenz, Perioden |
| `… erwartet FOLGE` | Töne einer Befehlsfolge (`analyse/ton/folgen/<nr>.txt` oder aus Core) mit Sichtbarkeit `ja`/`evtl.`/`nein` |
| `… vergleich WAV FOLGE [--tolerance 3] [--min-periods 3]` | Reihenfolge und Frequenz; Rückgabe 0 bei Gleichheit |
| `… selbsttest` | synthetische Aufnahmen (Stille am Anfang und Ende, Gleichanteil, Rauschen, 8 Bit Stereo, 22,05 und 44,1 kHz; fehlender, vertauschter, verstimmter Ton); 9/9 ok |

Verfahren: gleitender Mittelwert (20 ms) gegen Gleichanteil, Hysterese ±25 % der Spitze gegen Rauschen und Stille, steigende
Flanken → Perioden; ein Ton endet, wenn das Mittel der nächsten k Perioden (mindestens 4 ms) außerhalb der Toleranz liegt
(zuzüglich eines Samples Quantisierung) oder eine Lücke über 1/18 s folgt. Erwartete Frequenz `1193181 / (1234DDh div Hz)`;
Töne unter einer Periode sind nicht zu sehen (`nein`), unter 2 · `--min-periods` dürfen fehlen (`evtl.`), kurze Stücke beim
Wechsel zweier Töne gelten als Übergang. `[APPROX]` Dauern werden nicht verglichen (`Delay` unter DOSBox nicht belegt); Töne ohne
`Delay` (Flugton, Ringe der Explosion) haben im Modell die Dauer 0 und werden nicht erwartet.

## 9. Offen

- Gegenprobe: Rest siehe §10.4.
- `[APPROX]` Dauer: `Delay` ist im Original kein festes Millisekundenmaß (`DelayCnt` `DS:EC44` sättigt, `re-grundlagen.md` §5);
  die Rechen- und Zeichenzeit zwischen zwei `Sound` (Flugton, Ringe) ist im Remake nicht belegt.

## 10. Gegenprobe mit den Aufnahmen der Sitzung 7 (Spur `abgleich-s7`, Teil 2)

Aufnahmen `ton/runde-1/s7_01`–`s7_10` (Referenz-Repo, Sitzung 7 Block A, DOSBox 0.74-3, 44,1 kHz) gegen die Befehlsfolgen aus Core.
Tests: `tests/BombRedone.UI.Tests/Screens/PlayfieldSoundS7SessionTests.cs` (Originaldaten, Aufnahmen und Bilder aus `~/referenz`),
Auswertung in C# nach dem Verfahren von `ton_wav.py` (§8): `SoundS7Recording.cs`.

### 10.1 Verfahren

- **Töne der Aufnahme** wie `ton_wav.py analyse` (Toleranz 3 %, mindestens 3 Perioden).
- **Erwartet:** die Folge aus Core als Abschnitte gleichen PIT-Teilers (`1234DDh div Hz`), **auch ohne `Delay`** (Flugton, Ringe):
  deren Länge ist die Rechenzeit des Originals, sie dürfen fehlen, aber nie in falscher Reihenfolge stehen. Anders als
  `ton_wav.py vergleich` (das Töne ohne `Delay` nicht erwartet und den Flugton deshalb als unerwartet meldet).
- **Vergleich:** jeder gefundene Ton muss in Reihenfolge einen erwarteten Abschnitt treffen (3 %); ein gefundener Ton deckt die
  direkt folgenden Abschnitte ohne `NoSound` dazwischen innerhalb 6 % mit ab (er ist ihr Mittel: Flugton über den Scheitel, Spitze
  der Laserladung). Abschnitte mit `Delay` ≥ 6 Perioden müssen gefunden werden, außer sie liegen zwischen den Frequenzen der beiden
  gefundenen Nachbarn ohne `NoSound` dazwischen (zusammengelegte Rampe). Kurze Stücke (< 6 Perioden) ohne Partner gelten als
  Übergang.
- **Ohne bekannten `RandSeed`** (Spiel 2, frühere Schüsse nicht aufgenommen): verglichen wird der Teil, der für 40 Werte von
  `RandSeed` vor dem Schuss gleich ist (Abschuss, Flugton, Laserladung), bis zu seinem Ende; jeder gefundene Ton danach muss im
  Frequenzbereich liegen, den Core für diese 40 Werte dort spielt (±3 %).
- **Herleitung der Toleranz** (#320; Plan: „aus PIT-Teiler `1234DDh / Hz` und Abtastrate“):
  - *PIT-Teiler:* erwartet wird die Frequenz, die der Lautsprecher wirklich spielt, `1193181 / (1234DDh div Hz)`. Die Rundung
    des Teilers (höchstens `Hz / 1193181`, beim höchsten Ton der Aufnahmen, 9,8 kHz, 0,8 %) steckt damit schon im Sollwert und braucht keine Toleranz.
  - *Abtastrate:* die Frequenz eines gefundenen Tons ist Periodenzahl `N` durch die Zeit von der ersten bis zur letzten
    steigenden Flanke. Bei einer harten Rechteckwelle liegt jede Flanke nur auf einen Abtastwert genau (die Interpolation
    hilft wenig), die Zeit also auf ±1 Abtastwert: relativer Fehler höchstens `f / (44100 · N)`. Über alle gefundenen Töne der
    Aufnahmen `s7_01`–`s7_10` (`ton_wav.py analyse`) mit `N ≥ 6` (Töne, die gefunden werden müssen) ist das höchstens 2,52 % (Laserladung in `s7_03`,
    8882,1 Hz über 8 Perioden: `8882,1 / (44100 · 8)`), in den übrigen Aufnahmen höchstens 0,44 %. Kürzere Stücke dürfen ohne Partner bleiben
    (Übergang); bis 5,6 % (9,8 kHz über 4 Perioden, `s7_03`). 3 % liegt damit über dem Fehler jedes Tons, der gefunden werden
    muss, und lässt Spielraum für das Nachbilden des Lautsprechers durch DOSBox.
    Gemessen ist die Grenze wirksam: 1 % macht 5 von 11 Tontests rot, ein um 2,9 % verstimmter Ton (1750 → 1800 Hz) ist
    rot (Review `docs/reviews/2026-12-12-abgleich-s7.md`, M3, M6).
  - *6 % für mit abgedeckte Abschnitte:* die Analyse hängt Perioden an einen Ton, solange ihr Mittel innerhalb 3 % (plus
    Quantisierung) vom bisherigen Mittel bleibt; ein gefundener Ton ist daher das Mittel mehrerer Abschnitte, die je bis zu
    3 % von ihm abweichen. Dazu kommt die Messgenauigkeit des Vergleichs selbst (3 %): zusammen 6 %, also die doppelte
    Toleranz (`SoundS7Recording.Compare`, `2 * tolerance`).
- **Abweichung vom Plan:** der Plan der Spur `abgleich-s7` (a) verlangt „Dauern nur grob“; umgesetzt ist „Dauern **nicht**
  verglichen“ (`[APPROX]`, §9): `Delay` hängt an `DelayCnt` (sättigt, `re-grundlagen.md` §5) und die Rechenzeit zwischen
  zwei `Sound` ist im Remake nicht belegt, ein grober Vergleich hätte keine belegte Grenze.

### 10.2 Runden nachgestellt

`RandSeed` vor `O8:0984` aus dem Bild: Sterne (Suche über alle 2^32 Werte vor `Random(500)`, je Wert 60 Sterne gegen die Maske
Himmel/Gelände/Stern) liefern einen Abschnitt der Kette; das Gelände (Feldaufbau mit Hintergrund None ab jedem Punkt der Kette)
den Wert nach den Sternen; `RandSeed` vor dem Feld ist der Wert, dessen `Random(500) + 250` Sterne genau bis dorthin reichen.
Optionen `standard.CFG` mit Hintergrund Stars fest (Game Options vor `s7_03`, im Spielstand `s7-1-ton` Background 1).

| Runde | `RandSeed` | Wind | Bilder | Ergebnis |
|---|---|---|---|---|
| Spiel 1 (`s7_04`) | `D46BF5DD` | 188 → | `s7_04` | Feld pixelgleich |
| Spiel 2 nach Laden (`s7_05`, `s7_06`) | `365A7B0A` | 44 → | – | Feld bis auf Krater, Spuren und Rohr gleich; Player 1 links (x 32) |
| Neustart, Laden, Flying ON (`s7_10`, `s7_11`) | `41EC9492` | 47 → | `s7_10`, `s7_11` | ganzer Bildschirm und DAC gleich |
| Neustart, Laden, Menü Flying OFF (`s7_13`–`s7_15`) | `3EB6FF14` | 1152 ← | `s7_13`, `s7_14`, `s7_15` | ganzer Bildschirm und DAC gleich |

### 10.3 Ergebnis je Aufnahme

| Aufnahme | Vergleich | Ergebnis |
|---|---|---|
| `s7_01` Winkel/Kraft | Zug in Core (je Tastendruck zwei Abfragen: 1750 Hz Winkel +, 2500 Hz Kraft +, je `Delay(10)`, `NoSound`) | 16 von 18 Tönen in Reihenfolge; die zwei fehlenden (1750 Hz) sind der erste Tastendruck vor Beginn der Aufnahme (erster Ton nach 2,1 s; README: Start mit Verzug) |
| `s7_02` Nuke 61°/200 | Abschuss und Flugton (Spiel 2, ohne `RandSeed`) | gleich bis zum Einschlag; Explosion im Bereich |
| `s7_03` Laser 75°/202 | Ladung (`50·i`), Abschuss (Spiel 2) | 158 Töne gleich bis zum Strahl; Strahl im Bereich (der Bereich des Strahls ist weit: 98..24 580 Hz) |
| `s7_04` MIRV 75°/202 | Abschuss, Flugton bis zur Teilung (Spiel 2) | gleich bis zur Teilung; Teile im Bereich |
| `s7_05`–`s7_07` (Spiel 3) | nur Abschuss (kein Bild von Spiel 3) | gleich (13 Töne, 5–6 sichtbar) |
| `s7_08` Incinerator, Flying ON | ganze Folge (`s7_10`) | 21 von 21 gefundenen Tönen in Reihenfolge, keiner fehlt |
| `s7_09` Incinerator, „Flying OFF“ | ganze Folge (`s7_13`) | mit Flugton 17 von 17; ohne Flugton 3 unerwartet |
| `s7_10` Ball o Dirt | ganze Folge (`s7_15`, Schummeltaste W) | 8 von 8 |

- **Flugton in `s7_09` trotz Flying OFF im Menü (`s7_12`):** die Runde stammt aus dem geladenen Stand `s7-1-ton` (gesichert nach
  `s7_02`, Flying ON; `bombtool tws`: FlySound yes). Beleg, dass geladen wurde: der Hintergrund der Runde ist fest Stars – mit der
  Einstellung aus `standard.CFG` (RND; ebenso USER mit Maske FFFFh) hätte `Random(9)` vor den Sternen 1 ergeben müssen, ergibt aber 7. Der Stand setzt `DS:E8B2`
  beim Laden nach dem Menü; das Remake übernimmt `FlySound` ebenso aus dem Stand (`DesktopGame.BattleOptions.From(SaveGlobals)`).
  Der Vermerk „Flying OFF“ der README des Referenz-Repos zu `s7_09` ist damit zu ergänzen (Leitstelle).
- **Was der Vergleich belegt:** Abschuss, Zugtöne, Laserladung und Flugton unterscheiden Runden und Einstellungen (`s7_08` gegen
  die Folge von `s7_09`: 2 unerwartete Töne; `s7_09` ohne Flugton: 3). Die Töne einer Explosion (`Random(500) + 500` je Ring ohne
  `Delay`) sind nur 3–6 Perioden lang und liegen dicht: `s7_08` passt auch zur Folge mit anderem `RandSeed`. Der zufällige Teil ist
  damit nur in Reihenfolge und Bereich geprüft, nicht bewiesen (Test
  `The_comparison_tells_the_field_apart_but_not_the_random_explosion`).
- **Kein Befund gegen Core:** keine Abweichung in Frequenz oder Reihenfolge. Dauern sind nicht verglichen (`[APPROX]`, §9).

### 10.4 Offen

- Spiel 3 (`s7_05`–`s7_07`): Flugton, Explosion, Tod und Wertung (`s7_07`) ohne Bild des Felds nicht nachstellbar; ebenso der zufällige
  Teil von `s7_02`–`s7_04` (frühere Schüsse von Spiel 2 nicht aufgenommen). Ersatz: Sitzung 8, Block D1 (§11).
- Nicht aufgenommen: Einkauf (kein Geld), Titel/Menü (stumm, wie in Core); Blöcke B–E der Sitzung 7 (Teil 1 der Spur). Einkauf:
  Sitzung 8, Block D2 (§11).

## 11. Gegenprobe Sitzung 8, Block D (Spur `abgleich-s8`, #312)

Aufnahmen `ton/runde-1/s8_01`–`s8_05` (eine WAV je Schuss) und die stummen Aufnahmen von Kauf und Done (nicht abgelegt, #357).
Tests: `tests/BombRedone.UI.Tests/Screens/PlayfieldSoundS8SessionTests.cs`, Verfahren wie §10.1.

- **Runde:** Spiel 2 nach Laden von `s7-1-ton` (Flying und Effect an), `RandSeed` vor `O8:0984` = `48D0BC39` aus den Sternen von
  `s8_46` (wie §10.2, ein Kandidat); Rundenbild und alle Bilder vor den Schüssen pixelgleich. Mit bekanntem `RandSeed` gilt der
  Vergleich der **ganzen** Folge, auch des zufälligen Teils (Explosion, Todesbild).
- **Ergebnis:**

| Aufnahme | Schuss | gefundene Töne | Ergebnis |
|---|---|---:|---|
| `s8_01` | Player 1, 75° ←, 600, Incinerator | 63 | alle in Reihenfolge, keiner fehlt |
| `s8_02` | Player 2, 75° →, 400 | 31 | alle in Reihenfolge, keiner fehlt |
| `s8_03` | Player 1, 46° ←, 400 | 42 | alle in Reihenfolge, keiner fehlt |
| `s8_04` | Player 2, 47° →, 200 | 23 | alle in Reihenfolge, keiner fehlt |
| `s8_05` | Player 1, 46° ←, 0 (trifft sich, Tod, Wertung) | 168 | alle in Reihenfolge, kein unerwarteter; zwei Töne des Todesbilds mit `Delay` 8 (1142 Hz, 1940 Hz) nur kürzer aufgenommen (6 Perioden bzw. 1 Periode zwischen ihren Nachbarn) – Dauern werden nicht verglichen (§9) |

- **Einkauf (D2):** Kauf und Done stumm – im Original gibt es im Einkauf keine Tonstelle (§3), `ShopScreen` gibt keinen Ton aus:
  gleich. Die Wertung ist in beiden stumm.
- **Kein Befund gegen Core.** #312 ist damit bis auf Spiel 3 der Sitzung 7 (ohne Feldbild, durch D1 ersetzt) geprüft.

## 12. Zeitbezug Bild – Ton, Sitzung 11 (Fixlauf `ton-zeit`, #400, #401)

Befund #400 (v0.9 unter Windows): Explosionston beim Einschlag (a) und Ton der Panzerexplosion (b) setzen weit vor dem Bild ein.
Daten: Referenz-Repo `bilder/runde-1/s11_01`–`s11_04` (Original, DOSBox-Aufnahme, ZMBV 70,09 Bilder/s, PCM) und `s11_05`–`s11_08`
(Remake v0.9, Windows-Spielleiste, H.264 mit variabler Bildrate, AAC); Szenen, Gelände und Wind verschieden (README „Sitzung 11“).

### 12.1 Messverfahren

`python3 -I tools/reverse-engineering/ton_zeit.py messen CLIP…` (nur Standardbibliothek, ffmpeg/ffprobe; `reihe` gibt die
Zeitreihen aus, `selbsttest` prüft an einem synthetischen Clip):

- **Bild:** Zeitstempel je Bild aus `pts` (`best_effort_timestamp_time`, nie Bildnummer × Rate); seit #404 zuerst auf den
  Spielbereich zugeschnitten (`cropdetect` über die erste Sekunde, `--ausschnitt auto|voll|B:H:X:Y`, §12.4), dann auf 320 × 200 skaliert,
  „Explosionsrot“ = R ≥ 150, G ≤ 100, B ≤ 100; Ruhewert = Median der ersten 0,5 s (rote Kopfzeile, Panzer). Einschlagsbild = erstes
  Bild mit mindestens 40 roten Pixeln über dem Ruhewert (der erste Ring ist eine volle rote Scheibe, `O6:0265–035C`).
- **Ton:** Töne der Spur mit `ton_wav.py analyse` (§8, mindestens 2 Perioden). **Abschuss** = Beginn des Abschusstons (mindestens
  5 Töne steigender Frequenz bis über 2000 Hz, in beiden Programmen gleich: 666 → 2112 Hz). **Explosionston** = erster Ton nach dem
  Abschusston mit höchstens 1050 Hz (Ringe `Random(500) + 500`, `O6:0305`). So fällt der Flugton heraus (im Original an:
  `standard.CFG`, Flying ON; ≥ 1500 Hz, solange das Geschoss über dem Schützen ist; die Spielleiste hatte keine `BOMB.CFG`, Flying OFF).
- **Unsicherheit:** ein Bildabstand (DOSBox 14,3 ms; Spielleiste meist 50 ms, variabel) und Tonanalyse ± 1 Periode
  (≤ 2 ms bei 500 Hz); ein Versatz der AAC-Spur gegen das Bild durch die Spielleiste ist nicht gemessen (Größenordnung zehn ms).

### 12.2 Ergebnis

| Clip | Abschuss | Explosionston | Einschlagsbild | Ton nach Abschuss | Bild nach Abschuss | Versatz Ton − Bild |
|---|---:|---:|---:|---:|---:|---:|
| `s11_01` Original | 2,757 s | 3,648 s | 3,667 s (davor 3,653) | 892 ms | 910 ms | −19 ms |
| `s11_02` Original | 2,781 s | 3,524 s | 3,538 s (davor 3,524) | 743 ms | 757 ms | −14 ms |
| `s11_03` Original | 2,790 s | 3,044 s | 3,053 s (davor 3,039) | 254 ms | 264 ms | −9 ms |
| `s11_04` Original (Panzer) | 2,770 s | 3,935 s | 3,952 s (davor 3,938) | 1165 ms | 1182 ms | −17 ms |
| `s11_05` Remake | 6,837 s | 6,918 s | nicht im Bild¹ | 81 ms | – (Ende der Wiedergabe 8,675 s: 1838 ms) | – |
| `s11_06` Remake | 6,705 s | 6,793 s | nicht im Bild¹ | 88 ms | – (Ende 8,775 s: 2070 ms) | – |
| `s11_07` Remake | 6,633 s | 6,722 s | nicht im Bild¹ | 89 ms | – (Ende 6,957 s: 324 ms) | – |
| `s11_08` Remake (Panzer) | 6,747 s | 6,841 s | 7,858 s (davor 7,808) | 94 ms | 1111 ms | **−1017 ms** |

¹ Keine rote Scheibe im Clip (Remake mit 4:3-Korrektur nur 1× gezeichnet; Clip 1 und 2: Einschlagsort laut README nicht
bestätigt, Clip 3 zeigt nur das Nachrutschen). „Ende der Wiedergabe“ = Kopfzeile wechselt zum nächsten Spieler.

- **Original:** Der Explosionston setzt 9–19 ms vor dem ersten Ringbild ein, also innerhalb eines Bildes: Ton und Bild entstehen im
  selben Durchlauf (`Crt.Sound` zwischen den Zeichenaufrufen der Ringe).
- **Remake v0.9:** Der Explosionston folgt immer 81–94 ms auf den Abschuss (die Dauer des Abschusstons), unabhängig von der Flugzeit;
  bei `s11_08` 1017 ms vor dem Bild. **(b)** Panzerexplosion: Original Todeston ab 4,347 s, Kopfzeile mit dem Namen (Todesbeginn)
  4,34 s, also gleichzeitig; Remake: alle Töne enden bei 7,78 s, vor dem Einschlagsbild (7,858 s) und vor dem Todesbild (Kopfzeile
  8,16 s, Todesbilder bis 12,1 s) – Todeston rund 1,1 s und mehr zu früh.

### 12.3 Ursache und Behebung

Core rechnet Schuss, Explosion, Nachrutschen und Tode in einem Zug und meldet die Bilder (`RoundSettings.Frame`);
`PlayfieldRoundScreen` zeigt sie danach je für die Haltezeit von `ShotTiming` (Flug 15 ms je Takt `[APPROX]`, Palettenschritt ES,
Fallen FS). Die Tonbefehle gingen aber sofort an `SpeakerOutput`, und Zeit verging dort nur mit `Delay`: Der Flug hat keins, also
kam der Explosionston direkt nach dem Abschusston. Gleiches für die Todesbilder. Nicht Windows-spezifisch.

Behebung (#402): `RoundPlay` meldet einer `IFrameSoundOutput` den Beginn der Wiedergabe (nach dem Zug), jedes Bild (auch das Bild
beim Todesbeginn, das der Bildschirm ergänzt) und das Ende (Zugbeginn, Rundenende). `FramePacedSoundOutput` (Desktop) zählt
Bildzeit (Haltezeiten der Bilder davor) und Tonzeit (ausgegebene `Delay`) ab dem Zugende und setzt an jedem Bild ein `Delay`, bis der
Ton das Bild erreicht. `[APPROX]` Ton wird nie gekürzt: Läuft er voraus (Abschusston vor dem ersten Flugbild, rund 100 ms), warten
die folgenden Bilder nicht, bis das Bild aufgeholt hat. (Überholt seit #420: Das Bild steht so lange wie der Ton, §12.6.) Danach setzt der Rington höchstens einen Takt (15 ms) vor dem Ringbild ein
(Original 9–19 ms), der Todeston mit dem Todesbild. Tests: `FramePacedSoundOutputTests` (Desktop), `FrameSoundOutputTests` (Core).
Die Befehlsfolgen von Core bleiben unverändert (Probe §5 bitgleich); nur der Desktop fügt Wartezeiten ein. (Seit #404 setzt der
Rington mit dem Ringbild ein, dazu ein Vorlauf der Bilder; §12.4.)

**Offen:** Gegenprobe am Windows-Build (Aufnahme mit der Spielleiste wie Sitzung 11, dann `ton_zeit.py messen`); erwartet: Versatz
Explosionston − Einschlagsbild zwischen −1 und 0 Bildabständen.

### 12.4 Restversatz nach #402, Sitzung 12 (Fixlauf `ton-versatz`, #404)

Daten: Referenz-Repo `bilder/runde-1/s12_01`–`s12_06` (JK-OPTIPLEX, Original unter DOSBox 0.74-3 und Remake `514c965` über
**denselben** Weg: Windows-Spielleiste, 30 Bilder/s, AAC) und `s11b_09`–`s11b_12` (Original über die Spielleiste). Messung
`python3 -I tools/reverse-engineering/ton_zeit.py messen <clips>`; Versatz = Explosionston − erstes Bild mit Rot.

**Messverfahren geschärft (P3-1 aus #403):**

- **Einsatzschwelle:** Das Rot wächst über zwei bis drei Bilder (Palettenläufe heben die Ringfarben über R ≥ 150), deshalb hängt das
  Ergebnis von `--rot` ab. Original `s12_01`–`03` bei 10/40/100 px: –/+3/−30, –/−6/−6, +20/+20/−13 ms (bei 10 px trifft
  `s12_01`/`02` schon ein Bild am Clipanfang, Rauschen); DOSBox-AVI `s11_01`–`04` bei 10/40/100 px: −5…+5, −19…−9,
  −46…−29 ms (Review #403). Werte gelten also nur zusammen mit der Schwelle; verglichen wird nur bei gleicher Schwelle (Vorgabe 40)
  **und** gleichem Bildausschnitt. Unsicherheit je Wert: ein Aufnahmebild (Spielleiste 33 ms, DOSBox-AVI 14 ms) plus die Lage des
  Schwellenbilds im Anstieg.
- **Bildausschnitt:** Das Remake zeichnet in Sitzung 11/12 das 320 × 200-Bild einfach (mit 4:3 320 × 240) mitten in ein
  640 × 400-Fenster, DOSBox füllt das Fenster. Auf 320 × 200 skaliert hatte die Explosion des Remakes nur ein Viertel der Pixel, die
  Schwelle 40 lag im Remake also im späteren Anstieg: Ohne Zuschnitt (bis #404) `s12_04`–`06` −40, −70, −69 ms, mit Zuschnitt auf
  den Spielbereich (`cropdetect`: Remake `320:240:160:80`, Original `640:400:0:0`, DOSBox-AVI `320:200:0:0`) **−40, −36, −36 ms**.
  Die Verläufe sind dann gleich (Rot über Ruhe je Aufnahmebild: Remake `s12_04` +18, +134, +374; Original `s12_02` +16, +174, +370).
  Original-Werte ändern sich durch den Zuschnitt nicht.

**Ergebnis (Schwelle 40, zugeschnitten):**

| | Clips | Versatz Ton − Bild |
|---|---|---|
| Original, Spielleiste | `s12_01`–`03`, `s11b_09`–`12` | +3, −6, +20; +14, −5, +7, +5 ms (Mittel +5) |
| Remake `514c965`, Spielleiste | `s12_04`–`06` | −40, −36, −36 ms (Mittel −37) |
| Original, DOSBox-AVI (Emulatorzeit) | `s11_01`–`04`, `s11b_01/02/04` | −19 … −9; −26, −36, −18 ms |

Die DOSBox-AVI schreibt Bild und Ton in Emulatorzeit (Ton −9…−36 ms vor dem Bild, wie im Programm: `Crt.Sound` vor dem Zeichnen
der Ringe); über die Spielleiste liegt der Ton im Mittel +5 ms nach dem Bild, weil DOSBox seinen Ton durch den eigenen Mischpuffer
später ausgibt als das Bild. Maßstab für das Remake ist der **gleiche Aufnahmeweg**, also +5 ms (−6…+20).

**Ursache des Restversatzes (rund 42 ms):**

1. **Ausgleich, 15 ms (kein Modellfehler):** Core meldet ein Bild **nach** dem Zeichnen; die Ringtöne (`O6:0305`) kommen also vor
   `Frame(Explosion)`. `FramePacedSoundOutput` setzte sie an den Beginn des Bilds davor (letztes Flugbild, ein Takt = 15 ms) –
   „höchstens einen Takt vor dem Ringbild“ (§12.3). Das entspricht dem Original (`Crt.Sound` vor dem Zeichnen der Ringe, in
   Emulatorzeit 9–19 ms vor dem Ringbild, §12.2). Erst über die Spielleiste liegt der Ton danach (Mischpuffer des
   Ausgabewegs); die 15 ms sind wie Punkt 2 ein gemessener Ausgleich des Ausgabewegs, `[APPROX]`.
2. **Ausgabeweg, rund 30 ms:** Der Desktop übergibt die Samples in derselben `Update`, in der die Wiedergabe beginnt; das Bild
   erscheint erst mit dem nächsten Zeichnen, dem nächsten Bildwechsel (vertikaler Rücklauf) und dem Compositor, der Ton nach dem
   OpenAL-Puffer. MonoGame und OpenAL melden keine dieser Zeiten; der Wert ist der Rest der Messung (−37 + 15 = −22 ms gegen +5 ms
   des Originals, gerundet 30 ms).

**Behebung (#404, nur Desktop, Core unverändert):**

- Tonwechsel ohne folgende Wartezeit gehören zum **nächsten** Bild: `FramePacedSoundOutput` hält sie bis zum nächsten `Frame`
  (oder `Delay`, Wiedergabeende) zurück und gibt sie nach dem Aufholen aus. Der Rington setzt damit mit dem Ringbild ein (`[APPROX]`, Teil des Ausgleichs, siehe Ursache 1), die
  Palettentöne mit ihrem Palettenbild, der Todeston weiter mit dem Todesbild. Reihenfolge und Dauer der Befehle bleiben gleich, nur
  die eingefügten Wartezeiten stehen vor statt nach den Tonwechseln.
- `[APPROX]` Jede Wiedergabe beginnt ihren Ton um `FramePacedSoundOutput.PictureLatencyMs` = 30 ms später (ein `Delay` vor dem
  ersten Befehl; hält den Zustand davor, zwischen zwei Zügen ist der Ton aus). Geräteabhängig, benannte Konstante im Desktop; keine
  Wanduhr im Core.
- Erwartung für die Gegenprobe: Remake −40/−36/−36 + 15 + 30 = **+5, +9, +9 ms** (Original +5 im Mittel).
- Haltezeiten an einer Stelle: `ShotTiming.Hold(ShotFrame)` für beide Bildschirme und den Ton (P3-2); ein UI-Test bindet die
  Wiedergabedauer des Bildschirms an die Bilder, die Core der Tonausgabe meldet (auch Todesbeginn, Zugbeginn, Rundenende).
- Tests: `FramePacedSoundOutputTests` (Rington bis zum Ringbild zurückgehalten; Tonwechsel warten auf das nächste Bild; Vorlauf; Abgleich
  mit Sitzung 12; Todesbeginn-Bild erreicht die Tonausgabe, P3-3), `PlayfieldRoundScreenTests` (Bindung, Haltezeiten).

**Prüfschritt am Windows-Build (erledigt in Sitzung 13, Ziel verfehlt; Ursache und neuer Prüfschritt §12.5):** Aufnahme wie Sitzung 12 (gleicher Rechner, Spielleiste, Fenster 640 × 400, Einschlag
und Panzerexplosion), dann `ton_zeit.py messen` (Vorgabe: Schwelle 40, Ausschnitt `auto`). Auswertung bei `--rot 40` **und** `--rot 100`
(der Ausgleich hängt von der Schwelle ab: Original − Remake bei 40 → 42 ms, bei 100 → 33 ms; Review ton-versatz P3-2), damit eine
Nachjustierung nicht an einem Schwellenbild hängt. Ziel: Versatz Explosionston −
Einschlagsbild −10…+30 ms. Liegt er systematisch daneben (überholt: in Sitzung 13 streute er, §12.5), `PictureLatencyMs` um die mittlere Abweichung ändern (Test
`Explosion_tone_follows_the_picture_as_in_the_original_of_session_12`, seit #411
`Latency_puts_the_explosion_tone_where_the_original_of_session_12_has_it`, mit den neuen Messwerten nachziehen); auf anderen Rechnern
kann der Ausgabeweg abweichen.

### 12.5 Ton zu spät nach #407, Sitzung 13 (Fixlauf `ton-uhr`, #411)

Daten: `bilder/runde-1/s13_01`–`s13_04` (Remake `ac26e20`, Rechner und Aufnahmeweg wie Sitzung 12). Versatz am Einschlag (`--rot 40`)
+86, +100, +108, +190 ms statt −10…+30 ms.

**Wo der Fehler entsteht** (`ton_zeit.py messen` und `ton_zeit.py flug`; das erste Flugbild ist an den Randmarken des Geschosses
erkennbar, `O4:11EE–128A`):

| Clip | erstes Flugbild | Abschusston | Abschusston − Flugbild | Ton: Abschuss → Explosion | Bild: Flugbild → Ringbild¹ |
|---|---:|---:|---:|---:|---:|
| `s12_04` | 1,885 s | 1,903 s | 18 ms | 476 ms | 501 ms |
| `s12_05` | 1,885 s | 1,920 s | 35 ms | 596 ms | 634 ms |
| `s12_06` | 1,902 s | 1,932 s | 30 ms | 701 ms | 734 ms |
| `s13_01` | 0,551 s | 0,652 s | **102 ms** | 1286 ms | 1301 ms |
| `s13_02` | 1,785 s | 1,947 s | **162 ms** | 1256 ms | 1285 ms |
| `s13_03` | 1,718 s | 1,883 s | **165 ms** | 1211 ms | 1235 ms |
| `s13_04` | 1,802 s | 2,020 s | **219 ms** | 1556 ms | 1551 ms |

¹ Erstes Bild mit der Ringscheibe, auf ein Aufnahmebild (33 ms) genau.

- **Beide Uhren gehen richtig:** Der Ton vom Abschuss bis zur Explosion dauert in allen Clips n · 15 ms (Rest −4 ± 1 ms, also keine
  Lücken im Tongerät), die Bilder brauchen dieselbe Zeit (± ein Aufnahmebild). Verworfen damit: Leerlauf zwischen den Puffern,
  schnellere Bilder als die Haltezeiten, Wachsen mit der Flugzeit.
- **Der Beginn ist verschoben:** Schon der Abschusston kommt 102–219 ms nach dem ersten Flugbild (Sitzung 12: 18–35 ms).

**Ursache** (nachgestellt ohne Tongerät, `PlaybackBench`: echte Uhr, MonoGame-Schleife mit festem Schritt, Tongerät mit Puffern; acht
Schüsse nacheinander, Versatz des Explosionstons gegen das Ringbild am Stand `ac26e20`):

| Ablauf | Versatz je Schuss, ms |
|---|---|
| ohne Störung, ohne Vorlauf (Stand vor #407, Rington schon am Ringbild) | 4, 4, 16, 16, 21, 20, 19, 19 |
| ohne Störung, Vorlauf 30 ms (#407) | 34, 45, 68, 75, 103, 114, 123, 133 |
| Rechenzeit 50 ms je Schuss | 76, 87, 111, 117, 146, 157, 166, 175 |
| Schleife hängt je Zug einmal 80 ms | 93, 125, 151, 160, 191, 190, 202, 223 |

1. **Rest in der Tonschlange:** `SampleQueue` war ein Rohr ohne Zeitbezug. Im Zug schreibt `Delay(TS)` so viel Stille hinein, wie
   das Gerät abspielt; was bei Zugende noch wartet, bleibt also stehen und verschiebt den ganzen nächsten Schuss. Der Vorlauf aus #407
   kam bei **jeder** Wiedergabe neu dazu und wurde nur zum Teil abgebaut (Warten auf losgelassene Tasten). In Sitzung 12 gab es
   ihn noch nicht: fester Rest von 15 ms, daher die gleichmäßigen −40/−36/−36 ms.
2. **Hänger der Schleife:** Das Gerät läuft leer und steht, die Schleife holt die Zeit nach; der Ton bleibt um den Hänger zurück.
3. **Rechenzeit des Schusses – im Modell möglich, nicht belegt:** Core rechnet innerhalb eines `Update`; die Schleife holte diese Zeit mit
   Bildern nach (die ersten Flugbilder werden übersprungen), der Ton nicht. Die Clips stützen das kaum: Mit 50 ms Rechenzeit läge der
   Versatz am Ringbild im Modell 38–56 ms über dem am Abschuss, gemessen liegt er 16–62 ms darunter (Review ton-uhr P3-1). Einziger
   Hinweis: In `s13_04` springt das Geschoss vom ersten zum zweiten Aufnahmebild 27 statt rund 10 Zeilen.

Belegt sind Größe und Anwachsen des Versatzes, 1 und 2 geben beides im Modell wieder. Wie sich die 102–219 ms verteilen, lassen die Clips nicht erkennen (Tastenzeiten und unaufgenommene Schüsse fehlen); die
Größenordnung und das Anwachsen über die Sitzung passen.

**Behebung (Desktop; UI meldet nur die Position, Core unverändert):**

- **Eine Uhr:** `PlayfieldRoundScreen.PlaybackPosition` ist die Zeit des gezeigten Bilds. `SampleQueue` gibt jedem Sample eine
  Fälligkeit auf dieser Zeitachse und füllt das Gerät je gezeigtem Bild (`DesktopGame.Draw`) so, dass es das Sample
  `PictureLatencyMs` nach seinem Bild spielt. Jede Wiedergabe beginnt eine neue Zeitachse (`IPlaybackSoundOutput.StartPlayback`); wartende
  Stille von vorher fällt weg.
- **Letzter Ton eines Computerzugs (Review ton-uhr P2-1):** Ein Computer schießt ohne Pause nach seinem letzten Ton, der dann noch in der
  Schlange wartet. Der Schuss (Bild und Ton gemeinsam) beginnt deshalb erst, wenn der Ton fällig zu Ende ist
  (`PlayfieldRoundScreen.TurnEnded`, `SampleQueue.SoundLeft`); im Original laufen Ton und Programm ohnehin nacheinander (`Crt.Delay`). Bei
  allen anderen Spielern beginnt der Schuss wie bisher sofort und der Rest fällt weg: Wer binnen etwa zwei Bildern nach dem Loslassen der
  Richtungstaste schießt, verliert bis rund 20 ms Ton `[APPROX]`.
- Der Ton einer Wiedergabe läuft seit #420 nie länger als ihre Bilder (§12.6). Auch die CRI-Sirene (ohne `Delay`, bis #418 im Remake
  unhörbar) dauert so lange wie ihr Bild (§12.10).
- **Hänger:** Das Gerät hält in der Wiedergabe bis 85 ms vor; ein längerer Hänger lässt Bilder und die zugehörigen Töne aus
  `[APPROX]`, danach stimmt der Bezug wieder.
- **Rechenzeit:** `Game.ResetElapsedTime` nach dem Rechnen; der Flug beginnt mit seinem ersten Bild.
- **`PictureLatencyMs` 30 → 55 ms `[APPROX]`, gleiche Messgrundlage:** Die 30 ms aus Sitzung 12 waren ein Aufschlag auf das alte
  Rohr. Dessen Rest (15 ms) und die schon verstrichene Haltezeit des ersten Bilds (rund 10 ms) sind jetzt weg bzw. eingerechnet; der Wert
  ist nun der ganze Abstand. Erwartung aus Sitzung 12 (Remake −37 ms im Mittel, im Modell 0) und dem Modell jetzt: rund +7 ms
  (Original im Mittel +6 ms), je Schuss etwa ± 15 ms.

**Computerzüge im Modell** (`PlaybackBench`, je eine Runde mit vier Computern für alle sieben Arten, 60 Hz, TS 8; 133 Züge mit Ton,
zusammen 27,1 s):

| Stand | Zugton verworfen | ganz stumm | Schuss wartet |
|---|---:|---:|---|
| `5873a6c` (Rest verworfen) | 3,3 s | 13 Züge | nie |
| jetzt | 0,03 s, je Zug höchstens 4 ms¹ | 0 | 121 der 133 Züge, im Mittel 26 ms, höchstens 83 ms |

¹ Am Anfang des Zugtons, beim Einpassen in die Zeitachse (ein Puffer, 5 ms); das gab es vorher auch. Der Abschusston liegt nach dem Warten
im selben Fenster wie bei Tastaturspielern (35–53 ms im Modell).

**Tests:** `PlaybackClockTests` (acht Schüsse, kurze und lange Flüge, mit Rechenzeit, Hängern in Zug und Flug, Gerät ± 2 % schnell),
`TurnSoundTests` (Computerzüge), `SampleQueueTests`, `PlaybackLoopTests` (Anbindung an `GameFlow`, mit Originaldaten). Was `DesktopGame` je
Update und Bild mit Zeit und Ton tut, steht in `PlaybackLoop`; `PlaybackBench` lässt diese Klasse und `SpeakerOutput` laufen und bildet nur Uhr,
MonoGame-Schleife und Tongerät nach. Ohne Test bleiben die Aufrufe in `DesktopGame` selbst (`Update`, `Draw`, Übergabe von
`ResetElapsedTime`) und das echte Tongerät; dafür die Handprobe des ersten Fixlaufs. Gegenprobe des echten Ausgabewegs (`SpeakerOutput`, MonoGame, OpenAL Soft mit Dateiausgabe unter
Linux): drei Wiedergaben mit Hängern von 120 und 200 ms, Töne ohne Lücke, Einsatz 51–66 ms nach dem Beginn; im ganzen Spiel (Xvfb) vier
Schüsse nacheinander, Abschusston nach Beginn der Wiedergabe gleichbleibend auf rund ± 10 ms.

**Prüfschritt am Windows-Build:** Aufnahme wie Sitzung 13 (JK-OPTIPLEX, Spielleiste, Fenster 640 × 400, `BOMB.CFG` vorhanden),
**ein** Programmlauf mit mindestens sechs Schüssen: kurzer Flug (0,5–0,7 s), langer Flug (75/200, 75/272), zuletzt noch einmal ein
kurzer und eine Panzerexplosion. Auswerten mit `ton_zeit.py messen` (`--rot 40` und `100`) und `ton_zeit.py flug`. Ziel:
Versatz Explosionston − Einschlagsbild −10…+30 ms, ohne Anwachsen vom ersten zum letzten Schuss. Weicht er gleichmäßig ab,
`PictureLatencyMs` anpassen; streut oder wächst er, liegt noch ein Fehler vor. (Erledigt in Sitzung 14, Ziel
erreicht: §12.6.)

### 12.6 Sitzung 14 und Abschusston vor dem Geschoss (Fixlauf `ton-abschuss`, #419, #420)

Daten: `bilder/runde-1/s14_01`–`s14_06` (Remake `97c966b`, ein Programmlauf mit 13 Schüssen, Rechner und Aufnahmeweg wie Sitzung 13).

**Explosionston (Ergebnis des Prüfschritts aus §12.5):** Versatz Explosionston − Einschlagsbild, `ton_zeit.py messen`:

| Schwelle | `s14_01`–`06` | Mittel | Original `s12_01`–`03` | Mittel |
|---|---|---:|---|---:|
| `--rot 40` | −1, −11, −13, +15, +20, +8 ms | +3 | +3, −6, +20 ms | +6 |
| `--rot 100` | −34, −11, −13, −18, −14, −25 ms | −19 | −30, −6, −13 ms | −16 |

- Kein Anwachsen vom ersten zum letzten Schuss, kein Unterschied zwischen kurzem und langem Flug; `PictureLatencyMs` bleibt 55 ms. Zwei Werte
  liegen bei `--rot 40` um 1 und 3 ms unter dem Ziel, weit innerhalb der Messunsicherheit (ein Aufnahmebild, 33 ms).
- **Schwelle (Festlegung der Leitstelle, 22.12.2026):** Das Ziel −10…+30 ms gilt nur für `--rot 40`. Bei `--rot 100` wird nur mit dem
  Original bei **derselben** Schwelle verglichen, das Ziel gilt dort nicht.

**Abschusston (#420):** Abschusston − erstes Flugbild, `ton_zeit.py flug`:

| Clips | Abschusston − erstes Flugbild |
|---|---|
| Original, Spielleiste `s12_01`–`03`, `s11b_09`–`12` | −52, −62, −52; −54, −58, −53, −71 ms |
| Original, DOSBox-AVI (Emulatorzeit) `s11_01`–`04`, `s11b_01`–`04` | −97, −87, −92, −98; −92, −96, −100, −87 ms |
| Remake `97c966b`, Spielleiste `s14_01`–`06` | +72, +35, +41, +61, +54, +56 ms |

- **Ursache belegt:** `[ORIGINAL]` Die Waffenroutine beginnt mit dem Tonblock `O4:01F5–02DF` (13 × `Crt.Sound`, `Crt.Delay`, zusammen 100 ms,
  dann `NoSound`), erst danach wird das Geschoss gerechnet und gezeichnet (`O4:11EE–128A`). `Crt.Delay` hält das Programm an; in
  Emulatorzeit liegt das erste Flugbild deshalb 87–100 ms nach dem Tonbeginn (ein AVI-Bild = 14 ms). Über die Spielleiste sind es
  rund 45 ms weniger, weil DOSBox den Ton später ausgibt als das Bild (§12.4). MIRV: `O4:1B0D–1BF7`, gleiche Zeiten. Laser:
  `O4:389D–3987`, 201 ms nach dem Aufladen und vor dem Strahl.
- **Ohne Ton keine Wartezeit:** Vor jedem der drei Blöcke steht `cmp byte [DS:E8B3],0` mit Sprung hinter den ganzen Block
  (`O4:01F2` → `02E4`, `1B0A` → `1BFC`, `389A` → `398C`); mit dem Ton entfallen auch die `Delay`.
- **Im Remake** begann die Bildfolge mit dem ersten Flugbild, der Ton lief daneben; die ersten Flugtöne kamen dadurch gekürzt.

**Behebung (UI und Desktop, Core unverändert):** Ein Bild steht so lange wie seine Haltezeit oder, wenn das länger ist, wie die `Delay`,
die Core bis zum nächsten Bild ausgibt (`ShotTiming.Hold(ShotFrame?, int)`; `PlayfieldRoundScreen` hört dafür die Tonbefehle mit). Kommt ein
`Delay` vor dem ersten Bild (Abschusston ballistisch und MIRV), zeigt der Bildschirm so lange das letzte Bild des Zugs.
`FramePacedSoundOutput` rechnet mit derselben Regel, Bild und Ton bleiben also auf einer Zeitachse und der Ton läuft nie voraus.

Die Regel gilt für alle Bilder (seit #422 auch für kürzere `Delay` und mit Rechenzeit, §12.7). Länger als bisher stehen außer dem Bild vor dem Schuss:

| Stelle | `Delay` am Bild | bisherige Haltezeit |
|---|---|---|
| Letztes Bild der Laserladung (Abschusston) | 201 ms + `LS div 2` | ES |
| Schuss oben aus dem Feld (`O4:1190–11D8`, MIRV `O4:2C90–2CD8`), nur mit Ton | 44 ms | 15 ms (ein Takt) |
| Ringe und Abbau der Splitter in den Todesbildern (`O5:059E`, `062A`, `0799`, `2283`, `2301`, `2414`) | ES | 15 ms; nur bei ES > 15 länger |
| Laserladung und Laserstrahl (`O4:3789`, `37F9`, `3887`, `3F46`, `40C9`) | `LS div k` bzw. LS | ES bzw. 15 ms; nur bei größerem LS länger |

**Messung im Modell** (`PlaybackBench`, acht Schüsse wie §12.5, ms):

| Ablauf | Explosionston − Ringbild vorher | nachher | Abschusston − erstes Flugbild vorher | nachher |
|---|---|---|---|---|
| ohne Störung | 38, 34, 48, 36, 50, 48, 46, 39 | 38, 34, 48, 40, 52, 51, 46, 39 | 49, 46, 48, 40, 45, 43, 43, 41 | −51, −54, −52, −60, −53, −54, −58, −59 |
| Rechenzeit 50 ms je Schuss | 42, 39, 48, 40, 54, 52, 47, 43 | 42, 39, 48, 40, 54, 52, 47, 43 | 53, 51, 48, 40, 49, 47, 44, 40 | −47, −49, −52, −60, −51, −53, −56, −60 |
| Schleife hängt je Zug einmal 80 ms | 41, 39, 48, 40, 54, 51, 47, 43 | 41, 39, 48, 40, 54, 51, 47, 43 | 53, 50, 48, 40, 49, 46, 44, 39 | −47, −50, −52, −60, −51, −54, −56, −61 |

Erwartung für die Spielleiste: Remake +53 ms im Mittel − 44 ms (Modell vorher) − 55 ms (Modell nachher) = **rund −46 ms**, Original
−55 ms (`s12_01`–`03`).

**Tests:** `PlaybackClockTests` und `TurnSoundTests` (Abschusston gegen das erste Flugbild und gegen den Beginn der Wiedergabe),
`PlayfieldRoundScreenTests` (Standzeit vor dem Schuss für ballistisch, MIRV und Laser, mit und ohne Ton; Bilder und Tonausgabe gleich lang),
`FramePacedSoundOutputTests`. **`ton_zeit.py flug`** erkennt das erste Flugbild jetzt an den Marken auf mindestens zwei der vier Rahmenseiten
(`O4:11EE–128A`): Das Original löscht und zeichnet sie nacheinander, eine Aufnahme zeigt daher oft nur einen Teil oder zwei Nachbarlagen.
Die Werte der Remake-Clips bleiben gleich (`s12_04`–`06`, `s13_01`–`04`, `s14_01`–`06`).

**Offen:**

- Gegenprobe am Windows-Build: `ton_zeit.py flug` (erwartet rund −46 ms) und `messen` (`--rot 40`, Ziel unverändert).
- Umgekehrter Fall (Bilder, die **länger** stehen als ihr `Delay` im Original: Laserladung, Laserstrahl, MIRV-Explosionen, Todesbilder):
  behoben mit #422, §12.7. Seitdem bestimmt das `Delay` die Standzeit auch dann, wenn es kürzer ist als die Haltezeit der Bildart.

### 12.7 Standzeit der Bilder: `Delay` und Rechenzeit (Fixlauf `bild-tempo`, #422)

**Maßstab** ist die im Original sichtbare Dauer (Referenz DOSBox, `cycles=fixed 3000`, ES 8, LS 5). Sie besteht aus zwei Teilen:

1. **`Delay`** `[ORIGINAL]`, Fundstellen in der Tabelle.
2. **Rechen- und Zeichenzeit** `[APPROX]`: Befehle des Originalcodes zwischen den `Delay`, gezählt in der Probe (`ton.py`, Fälle 1–4, 7,
   29–32, 35, 37, 41; je Wiederholung einer `REP`-Folge ein Befehl), geteilt durch 3000 je Millisekunde. Wartezeiten von DOSBox bei
   Portzugriffen sind nicht enthalten; die Aufnahmen liegen deshalb eher etwas darüber.

**Gemessen** ist an den DOSBox-AVI (Zeitstempel des Decoders, 14,3 ms je Bild) über die Palettenindizes: Ringe 130–159, Strahl 254.

| Bildart | `Delay` Original | Probe mit Rechenzeit | gemessen Original | Remake vorher | Remake nachher |
|---|---:|---:|---|---:|---:|
| Laserladung, 500 Bilder (`O4:3789`, `37F9`, `3887`) | 1600 ms | 1612 ms | 1,61–1,63 s (`s5_122`) | 4000 ms | 1600 ms |
| Laserstrahl, je Schritt (`O4:40C9`) | 5 ms | 5,3 ms, im Gelände bis 8,9 | siehe unten | 15 ms | 5,3–8,6 ms |
| Laser, je Funke am Panzer (`O4:3F46`) | 5 ms | 5,3 ms | siehe unten | 8 ms | 5,3 ms |
| Laser, Strahl löschen (`U431:0594`) | – | 107 ms | 100 ms (`s5_122`) | 15 ms | 107 ms, seit #426 schwarzer Strahl (§12.8) |
| Explosion R 10, Ringe bis Krater (`O6:0265–058C`) | 264 ms | 291 ms | 285–300 ms (`s11_01`–`04`, `s8_54`, `s8_56`, `s7_29`) | 294 ms | 291 ms |
| Explosion R 15 | 384 ms | 438 ms | 457 ms (`s5_106`) | 414 ms | 438 ms |
| Explosion R 30 | 744 ms | 932–950 ms | 970, 985 ms (`s7_38`, `s7_46`) | 774 ms | 932 ms |
| Explosion R 60 | 1464 ms | 2163–2368 ms | keine Aufnahme | 1494 ms | 2166 ms |
| MIRV, je Explosion R 15 (ES div 5, `O4:13DB`) | 48 ms | 102–117 ms | 92 ms Ton der letzten (`ton/s7_04`, ohne Krater) | 414 ms | 102 ms |
| Tod, kleinster Ringstoß (`O5:059E`, `062A`; 9 sichtbare Bilder) | 72 ms | 75 ms | 57–71 ms | 135 ms | 75 ms |
| Tod, größter Ringstoß (41 sichtbare Bilder) | 328 ms | 373 ms | 357 ms (`s11_04`, `s7_75`) | 615 ms | 373 ms |
| Tod, 15 Ringe um den Panzer bis zum letzten (`O5:0799`, `2414`) | 112 ms | 154 ms | 128–157 ms | 210 ms | 136 ms |
| Tod, Ausblenden der Ringe, 15 Bilder (`O5:07F7–08CC`) | – | 8 ms | mit dem Löschen 29–57 ms | 120 ms | 8 ms |
| Tod, Löschen am Ende (`O5:08D1–09E9`) | – | 255 ms | schwarze Scheibe 43–57 ms, Rest nicht abgrenzbar | 15 ms | 214 ms, seit #426 254 ms (§12.8) |
| Todesbild 6, Farbläufe bei `Random(2)` = 1 (`O5:29A0`: `Delay(0)`), 403 Bilder | 0 ms | 16 ms | Lücke 157 ms (`s5_106`), mit ES 8 3,4 s (`s7_73`) | 3224 ms | 0 ms, seit #426 17 ms (§12.8) |

- **`Delay` allein reicht nicht** für Explosionen ab R 15 (bei R 30 fehlen 188–241 ms, bei R 60 mindestens 699 ms), für die MIRV (mehr als
  die Hälfte ist Rechenzeit) und für die Ringe um den Panzer. Bei der Laserladung reicht es (12 ms auf 1,6 s).
- **Gesamtdauer des Strahls in `s5_122`:** 2,654–6,563 s = 3,91 s. Aus der Helligkeit am Ende (Stufe 49 von 63) und 34 Treffern (100 Men, je 3
  Schaden) folgen rund 195 Schritte und 510 Funken: `Delay` 3,5 s, Remake vorher 7,0 s, nachher mindestens 3,7 s. Die Schrittzahl ist erschlossen, die
  Runde ist nicht nachgestellt; Rest zur Messung höchstens 5 %.
- **Offen:** Die Messwerte bei R 15 und R 30 liegen 2–5 % über der Probe (Portzugriffe, Videospeicher); nicht nachgebildet.

**Umsetzung:** `ShotTiming.Hold(ShotFrame?, int?)` ist weiter die einzige Stelle, an der Standzeiten entstehen. Ein Bild steht so lange wie sein
`Delay` (auch `Delay(0)`), ohne `Delay` wie bisher (Flug 15 ms, A136), dazu kommt die Rechenzeit nach Bildart und Größe:

| Bild | Rechenzeit, ms `[APPROX]` |
|---|---|
| Ringe einer Explosion, Krater | 0,3 R + 0,045 R² |
| Palettenschritt einer Explosion | 0,07 + 0,03 R |
| Ring im Todesbild (Radius j, doppelt gezeichnet 2 j) | 0,17 + 0,09 j |
| Schritt des Laserstrahls, k Funken im Gelände | 0,28 + 0,22 k |
| Ausblenden im Todesbild | 0,53 |
| Suche über den ganzen Bildschirm (Strahl, Todesbilder) | 107 |

Core meldet dafür neben der Bildart die Größe der Zeichnung (`ShotFrame`), keine Zeit; Bildinhalte, Zufall und Tonbefehle sind bitgleich (Proben
§5). Ohne Ton rechnet das Original die Palettenschritte schneller (0,03 + 0,006 R, bei R 30 zusammen 70 ms weniger); das wird nicht unterschieden.
`FramePacedSoundOutput` rechnet mit derselben Regel und überträgt Bruchteile einer Millisekunde auf das nächste Bild, Ton und Bild laufen also nicht
auseinander.

**Explosionston und Abschusston unverändert** (`PlaybackBench`, acht Schüsse wie §12.5, ohne Störung, ms):

| | vorher | nachher |
|---|---|---|
| Explosionston − Ringbild | 38, 34, 48, 40, 52, 51, 46, 39 (Mittel 44) | 38, 48, 39, 44, 42, 51, 46, 36 (Mittel 43) |
| Abschusston − erstes Flugbild | −51, −54, −52, −60, −53, −54, −58, −59 (Mittel −55) | −51, −57, −59, −56, −46, −54, −58, −51 (Mittel −54) |

**Tests:** `ShotDurationTests` (Dauer je Bildart gegen `Delay` und Probe), `PlayfieldRoundScreenTests` (Bild und Ton gleich lang),
`FramePacedSoundOutputTests`.

Die übrigen Bildarten ohne `Delay` (CRI, Splitterflug, Teilchen, Blitz …) stehen in §12.8.

### 12.8 Bilder ohne `Delay`: alle übrigen Bildarten (Fixlauf `cri-tempo`, #426)

Maßstab und Zählung wie §12.7. „Vorher“ ist der Stand `84004d7`; dort standen diese Bilder pauschal 15 ms.

| Bildart | Original, Probe | Original, Aufnahme | Remake vorher | Remake nachher |
|---|---:|---|---:|---:|
| CRI brennt, Waffe 6 (523 Schritte) | 0,44 s | 1,13 s, 0,22 ms je Pixel (`s5_42`) | 7,8 s | 0,44 s |
| CRI brennt, Waffe 8 (1601) | 2,69 s, 0,23 ms je Pixel | 1,38 s, 0,24 ms je Pixel (`s5_44`) | 24,0 s | 2,69 s |
| CRI brennt, Waffe 9 (467) | 1,35 s, 0,28 ms je Pixel | 1,38 s, 0,30 ms je Pixel (`s5_46`) | 7,0 s | 1,31 s |
| CRI brennt, Waffe 10 (729) | 3,01 s, 0,25 ms je Pixel | 1,60 s, 0,30 ms je Pixel (`s5_48`) | 10,9 s | 3,06 s |
| Todesbild 0, Splitterflug (11 Bilder) | 263 ms | – | 165 ms | 266 ms |
| Todesbild 2, Splitterflug (126 Bilder) | 292 ms | – | 1890 ms | 289 ms |
| Todesbild 1, Teilchen, 8 Wellen | 2,84 s | 2,4–3,9 s bei 7–8 Wellen (`s5_108`, `s5_111`, `s7_65`) | 0,60 s | 2,8 s |
| Todesbild 3, Funken, 7 Wellen | 2,72 s | 1,0–1,9 s bei 4–7 Wellen (`s8_77`, `s7_46`, `s11b_04`) | 0,53 s | 2,75 s |
| – je Welle mit n Teilchen: Rechnen davor | 1,53 n ms (bis 0,6 s) | Pausen 57–585 ms | – | 1,53 n ms |
| – je Welle: fünf Schritte zeichnen | 0,32–0,36 n ms | 14–129 ms | 75 ms | 0,35 n ms |
| Todesbild 4, Erdfontäne (37 Ringe) | 1,91 s | 2,13 s (`s9_16`, andere Runde) | 0,56 s | 1,92 s |
| Todesbild 6, Farbläufe bei `Delay(0)` | 15 ms | zwei Bilder (`s5_106`, 1,883 und 1,898 s) | 0 ms | 17 ms |
| Todesbilder 0 und 2, schwarze Scheibe | 40 ms | 43–57 ms (`s11_04`, `s7_75`) | 0,5 ms | 40 ms |
| Laser, schwarzer Strahl | 107 ms | 100 ms (`s5_122`) | fehlte | 107 ms |
| Blitz, je Blitz (Pfad davor 43 ms) | 62 ms | 61 ms (`s5_100`: 7 in 0,43 s) | 15 ms | 62 ms |
| Xplosive Dirt, Rechnen vor den Körnern (2776) | 835 ms | – | 0 ms | 833 ms |
| Xplosive Dirt, Körner zeichnen | 134 ms | – | 15 ms | 133 ms |
| Sonic Blaster, 200 Farbschritte mit ES | 1612 ms | 1,63 s (`s5_63`) | 1600 ms | 1608 ms |
| Laserladung, 500 Bilder | 1612 ms | 1,61–1,63 s (`s5_122`) | 1600 ms | 1621 ms |
| Fallender Panzer, je Reihe (FS 5) | 5,32 ms | 5,35–5,5 ms (`s5_44`, `s5_48`, `s5_108`, `s5_111`) | 5 ms | 5,32 ms |
| Erdrutsch (`U431:0496`) | 63–89 ms nach einem Schuss, bis 0,88 s | meist 60–370 ms, nach CRI 0,9 und 4,5 s (`s5_46`, `s5_44`), nach Todesbildern bis 3,9 s (`s7_116`) | 15 ms | 15 ms, seit #428 wie das Original (§12.9) |
| Erdkugeln, Waffen 13–16 (`O6:1014`) | 53, 102, 339, 1156 ms | – | kein Bild | kein Bild, seit #428 52, 100, 331, 1196 ms (§12.9) |
| Flug (A136), je Bild | 13,9 ms (906 ms für 65 Bilder) | nicht getrennt gemessen | 15 ms | 15 ms |

Explosionen (alle Radien, auch Waffe 11 und MIRV), Laserstrahl und Ringe der Todesbilder: §12.7. Die Sirene des CRI auf einem Panzer
hat seit #418 ein eigenes Bild (`Siren`, §12.10).

**Umsetzung.** Core meldet statt „Flug“ und „Explosion“ ohne Größe eigene Bildarten (`ShotFrameKind`: `Cri`, `Splinters`, `Wave`, `Particles`,
`Fountain`, `Grains`, `Bolt`, `BeamOut`, `Wipe`, `RingsOut`) mit der Größe der Zeichnung. `ShotTiming` kennt daneben zwei Arten von Zeit:

1. Die Rechen- und Zeichenzeit des Bilds selbst wie in §12.7 `[APPROX]`: CRI 0,07 ms je Einheit (je Ast 2, mit Diagonalen 3), Splitter 0,475 je
   Schritt, Teilchen 0,07, Fontäne 0,32 und Körner 0,048 je Stück, Blitz 62, Fallreihe 0,32, ein Farbschritt ohne Größe 0,042.
2. `ShotTiming.Before` `[APPROX]`: Zeit, in der das Original rechnet oder löscht, **während das alte Bild noch steht**; sie verlängert das Bild davor.
   Suche nach Farben 107 ms, 31 Ringpaare 40, Teilchenwelle 1,53 je Teilchen, Körner 0,3 je Stück, erster Blitz 43.

`PlayfieldRoundScreen` und `FramePacedSoundOutput` rechnen mit denselben beiden Regeln. Ein `NoSound` vor einer solchen Rechenzeit wirkt sofort, die
Töne des neuen Bilds warten auf das Bild. Bei 60 Hz ist die schwarze Scheibe mindestens zwei Bilder zu sehen, der Farbblitz mindestens eines (die 0,042 ms
je Farbschritt sind dafür gewählt; die Probe hat je nach Stelle 0,024–0,061).

**Core:** Bilder, Zufall und Tonbefehle sind bitgleich zu `84004d7` (160 Runden, 531.382 Bilder, 5,1 Mio. Tonbefehle, alle Waffen und Todesbilder). Neu ist
ein Bild: der schwarze Strahl des Lasers vor dem Löschen (`O4:43EF–43FC`). Explosionston und Abschusston (`PlaybackBench`) sind auf 0,1 ms unverändert:
Mittel 43,0 und −53,8 ms.

Erdrutsch, Erdkugeln und die leere Pause zwischen den Wellen des Todesbilds 1 waren hier noch offen; behoben in §12.9.

**Tests:** `ShotDurationTests` (je Bildart gegen die Probe; `Only_the_flight_stands_for_a_flat_tick` hält fest, dass keine weitere Bildart unbemerkt
15 ms bekommt), `PlayfieldRoundScreenTests` (Bild und Ton gleich lang, auch mit `Delay(0)`), `FramePacedSoundOutputTests`.

### 12.9 Erdrutsch, Erdkugeln und leere Pause als Bewegung (Fixlauf `erd-bewegung`, #428, R7-D9 = A)

Das Original schreibt in allen drei Fällen ohne Puffer und ohne `Delay` direkt in den Bildspeicher; jedes Pixel ist sofort zu sehen.

**Reihenfolge** `[ORIGINAL]`:

| Vorgang | Stelle | Was wann gezeichnet wird |
|---|---|---|
| Erdrutsch, Suchlauf | `U431:04B7–04F7` | Von der letzten Adresse rückwärts (unten rechts nach oben links) nach Farbe 2. Liegt Luft (0 oder 30–99) darunter, rückt das Pixel **sofort** eine Zeile tiefer, die alte Stelle kommt aus dem Hintergrundpuffer. |
| Erdrutsch, Durchgänge | `U431:0504–0564` | Über die Liste der gerückten Pixel in derselben Reihenfolge: jedes noch lose rückt je Durchgang eine Zeile, bis die Liste leer ist. Gelände rutscht also als Ganzes von unten nach oben, eine Zeile je Durchgang. |
| Erdkugel | `O6:1083–111D` | Radius 0 bis R, je Radius drei Kreise: Mitte x + 1, x − 1, x. Die Kugel wächst von innen nach außen. |
| Todesbild 1, Pause | `O5:0C19–0C66`, dann `O5:0DA0` | Nach dem fünften Schritt kommen alle Teilchen aus dem Hintergrundpuffer zurück, erst danach rechnet das Original die nächste Welle: Der Himmel ist leer. Im Todesbild 3 (`O5:0C6C`) fehlt dieses Löschen, die Funken bleiben stehen. |

Den Erdrutsch ruft das Original nach jeder Waffe (`O4:49CB`), nach jedem Todesbild (`O7:03C1`), im Sonic Blaster und im Xplosive Dirt auf. Vorher
sind Panzer, Rahmen und beim Sonic Blaster die Farben 2 und 19 schon wiederhergestellt.

**Belege**
- **Probe:** Bildschirm des Originalcodes (Rahmen und Feld) an denselben Stellen wie die Bilder aus Core, dazu die Befehle seit dem Bild davor:
  **bitgleich** in 14 Fällen (Waffen 4, 8, 9, 12–17, Todesbilder 0–4; `MotionProbeTests`). Core zählt die Befehle des Erdrutschs dabei exakt wie die
  Probe (z. B. Waffe 8: 2.505.707).
- **Aufnahme `s5_108`:** Vom Bild vor dem ersten Erdrutsch aus nachgerechnet, treffen die Videobilder den Ablauf in dieser Reihenfolge, auch mitten im
  Suchlauf und in den Durchgängen: höchstens 3 Pixel Abweichung bei 1.914 Bewegungen, am Ende 0; nur ein Bild am Übergang vom Suchlauf zu den Durchgängen hat 76.
- **Aufnahme `s5_44`:** ebenso über 317 Videobilder; Abweichung 7–116 Pixel, in einzelnen Bildern bis 329, weil der letzte Rest des CRI-Brands im
  Ausgangsbild fehlt. Die Rechenzeit wächst gleichmäßig mit der Videozeit.
- **Leere Pause:** In `s5_108` und `s5_111` ist zwischen den Wellen kein Teilchenpixel zu sehen (0). Die Videobilder, die genau einem Bild des
  Remakes gleichen, steigen in `s5_108` von 465 auf 761 (von 902), in `s5_111` von 348 auf 674 (von 903), in `s7_116` von 816 auf 1020.
- Die Erdkugeln sind in keiner Aufnahme; hier trägt nur die Probe.

**Umsetzung.** Core meldet die Zwischenbilder als `LandslideStep`, `Dirt` und `WaveOut`, das bisherige Bild `Landslide` bleibt das letzte. Das erste
Bild einer Bewegung ist der Bildschirm davor (Größe 0); damit endet ein Flugton mit dem Einschlag und nicht ein Bild später. Ein weiteres Bild folgt
frühestens nach 1/60 s Rechenzeit des Originals (`[APPROX]` A157: 50.000 Befehle; A158: Kreisgröße 85) und beim Erdrutsch nur, wenn sich etwas bewegt hat.
`ShotTiming.Before` lässt das Bild davor so lange stehen, wie das Original bis zum neuen Bild braucht (`[APPROX]` A156): beim Erdrutsch die gezählten
Befehle durch 3000 je ms, je Kreis vom Radius r 0,59 + 0,198 r ms.

| Dauer | Original, Probe | Original, Aufnahme | Remake vorher | Remake nachher |
|---|---:|---:|---:|---:|
| Erdrutsch nach CRI 8/D, Runde von `s5_44` | – | 4,5 s | 15 ms | 4,46 s |
| Erdrutsch nach CRI 20/ND, Runde von `s5_46` | – | 0,9 s | 15 ms | 0,90 s |
| Erdrutsch, Waffen 4, 8, 9, 12, 16 (Feld A) | 63, 835, 516, 74, 89 ms | – | 15 ms | 63, 835, 516, 74, 89 ms |
| Erdkugeln, Waffen 13–16 | 53, 102, 339, 1156 ms | – | kein Bild | 52, 100, 331, 1196 ms |

**Aufwand im längsten Fall** (`s5_44`, 4,5 s Erdrutsch): 269 statt 1 Bild vom Erdrutsch, der ganze Schuss 1270 statt 1002 Bilder und 78 statt 62 MB. Core
rechnet den Schuss samt Kopien der Bilder in 18–23 ms (vorher 14–28 ms, eingeschwungen); die Wiedergabe beginnt nicht spürbar später.

**Unverändert:** 200 Runden (alle 18 Waffen je mindestens 66-mal, alle Todesbilder je mindestens 61-mal, 213 Blitze, Ton an und aus, ES 8 und 0) gegen `fad4e39`:
Bildschirm, Hintergrundpuffer, Palette, RandSeed und Panzer an jedem bisherigen Bild sowie alle Tonbefehle gleich (495.158 Bilder, 5.507.651 Befehle; 33.806
Bilder neu). `PlaybackBench`: jeder Einzelwert gleich, Explosionston Mittel 43,0 ms, Abschusston −53,8 ms.

**Offen:** Ob der Rahmen eine Erdkugel abschneidet, unterscheidet die Formel nicht (berichtigt mit #433; hier stand ±3,5 %). Weiter innen (60°, Kraft
200) braucht die Probe für R 60 1236 ms, das Remake 1196 ms (−3 %). Am Feldrand zeichnet das Original weniger und ist früher fertig: Im Review #432 lag
das Remake zwischen −4 % (R 60: 1240 zu 1196 ms) und +32 % (76 zu 100 ms), höchstens 0,11 s zu lang (R 60: 1087 zu 1196 ms). Die Formel bleibt.

**Tests:** `MotionProbeTests` (Bilder und Befehle gegen die Probe), `ShotDurationTests` (Dauern, leerer Himmel, höchstens ein Bild je 1/60 s; #430: die letzten
Funken im Todesbild 3 stehen während der Suche), `FramePacedSoundOutputTests`, `PlayfieldVideoS5SessionTests`, `PlayfieldLightningS7SessionTests`.

### 12.10 Sirene des CRI (Fixlauf `cri-sirene`, #418, R7-D10 = A)

Trifft ein CRI einen Panzer, ruft das Original 58.002-mal `Crt.Sound` ohne `Delay` auf (`O6:0905–0931`, 1000 → 30000 → 1000 Hz, dann `NoSound`; nur mit
„Effect“, Abfrage `O6:08F8`). `[ORIGINAL]` ist die Tonfolge, ihre Dauer ist Rechenzeit. Im Remake hatte jeder Ton 0 Samples, das Bild ging sofort weiter.

**Messung** (Sitzung 16, DOSBox 0.74-3, `cycles=fixed 3000`, 44.100 Hz; erste und letzte Flanke des Tons, Sprung über 20 von einem Sample zum nächsten):

| Aufnahme | Beginn | Ende | Dauer | aufwärts | still | abwärts |
|---|---:|---:|---:|---:|---:|---:|
| `s16_01` CRI 8/D | 2,2327 s | 2,7548 s | 522,2 ms | 186,3 ms | 149,5 ms | 186,3 ms |
| `s16_02` CRI 8/D | 2,2508 s | 2,7727 s | 521,9 ms | 186,3 ms | 149,5 ms | 186,0 ms |
| `s16_03` CRI 4/D | 2,2458 s | 2,7680 s | 522,2 ms | 186,3 ms | 149,5 ms | 186,4 ms |
| `s16_05` WAV, eigener Panzer | 2,4622 s | 2,9843 s | 522,0 ms | 186,1 ms | 149,5 ms | 186,3 ms |

- **Dauer 522 ms, 9,0 µs je Ton**, unabhängig von Waffe und Schaden. Die erste Auswertung in #418 nennt 529 ms, still 142 ms; sie rechnete mit Fenstern von
  10–12 ms, die an jedem Rand einige Millisekunden Stille zum Ton zählen. Gegenprobe: Still sind die Töne ab 21.695 Hz (Teiler ≤ 54, Frequenz über der
  halben Abtastrate), das sind 28,6 % der Folge; 28,6 % von 522 ms sind 149,5 ms, von 529 ms wären es 151,5 ms.
- **Verlauf:** gleichmäßig aufwärts und abwärts. Über der halben Abtastrate ist nichts zu hören, auch keine Spiegelfrequenz.
- **Bild:** In `s16_01` steht das Spielfeld für 36 Videobilder (0,51 s) still; nur die Sterne laufen weiter.

**Pegel** (RMS über 10 ms, ohne Gleichanteil; das Remake auf den Pegel der Aufnahme umgerechnet, 5000 statt 6000):

| nach | Tonhöhe | `s16_01` | `s16_05` | Modell |
|---:|---:|---:|---:|---:|
| 20 ms | 3,2 kHz | 4133 | 4135 | 4143 |
| 40 ms | 5,4 kHz | 3409 | 3408 | 3412 |
| 80 ms | 9,9 kHz | 1908 | 1897 | 1897 |
| 120 ms | 14,3 kHz | 1195 | 1183 | 1183 |
| 150 ms | 17,7 kHz | 869 | 877 | 867 |
| 400 ms | 14,6 kHz | 1164 | 1160 | 1159 |
| 440 ms | 10,1 kHz | 1856 | 1852 | 1849 |
| 480 ms | 5,7 kHz | 3325 | 3334 | 3330 |

**Umsetzung.** Core meldet vor der Tonfolge das Bild `Siren` (Größe: Zahl der Töne); die Tonbefehle sind unverändert. `ShotTiming` lässt es 522 ms stehen (`[APPROX]`
A155), `FramePacedSoundOutput` verteilt diese Zeit gleichmäßig auf die Töne (A160). `SpeakerSynth` gibt solche Töne bandbegrenzt aus (`[APPROX]` A159): Summe
der ungeraden Obertöne unter der halben Abtastrate, Flanke des Lautsprechers 70 µs, Mittel über ein Sample. Alle übrigen Töne laufen wie bisher durch die
Rechteckwelle. Ohne „Effect“ gibt es weder Ton noch Bild noch Wartezeit.

**Aufwand:** Die 58.002 Töne werden nicht gesammelt, sondern sofort zu 23.020 Samples gerechnet: 6 ms, beim ersten Mal 16 ms (Release), 128 KB.

**Unverändert:** 200 Runden gegen `754da9c` (alle 18 Waffen je mindestens 82-mal, 140 Sirenen, 587 Tode, Ton an und aus, Flying an und aus, ES 8 und 0): Bildschirm,
Hintergrundpuffer, Palette, RandSeed, Energie und Lage der Panzer an jedem bisherigen Bild sowie alle Tonbefehle gleich (751.883 Bilder, 14.759.518 Befehle).
`PlaybackBench`: jeder Einzelwert gleich, Explosionston Mittel 43,0 ms, Abschusston −53,8 ms, auch in Runden aller sieben Computerarten.

**Weitere Töne ohne Dauer** (Durchgang durch §3). Ein Ton klingt im Remake nur, wenn vor dem nächsten Tonbefehl ein Bild oder ein `Delay` liegt:

| Stelle | Töne je Fall | davon 0 Samples | Ton im Remake |
|---|---:|---:|---|
| Todesbild 1, Teilchen (`O5:0A1F` ff.) | 7155 | alle | stumm, seit #437 wie das Original |
| Todesbild 3, Funken | 7035 | alle | stumm, seit #437 wie das Original |
| Todesbild 4, Erdfontäne (`O5:288A`) | 5983 | je Ring alle bis auf den letzten | nicht stumm (Review #438, P3-1): je Ring klang der letzte Ton, solange das Bild steht; seit #437 alle |
| Xplosive Dirt, Körner (`O6:140B`) | 2776 | alle | stumm bis auf den Abschusston, seit #437 wie das Original |
| Blitz (`O6:181F`) | 339 | 330 | stumm (die 73 ms gehören zur Explosion danach), seit #440 wie das Original |
| CRI im Gelände, Waffe 8 (`O6:0D42`) | 11.896 | 10.296 | je Schritt klang der letzte Ast, seit #440 alle |
| Explosionsringe und Palettenrampen, R 10 | 209 | 175 | je Bild klingt der letzte Ton; seit #440 ab R 30 je Ring einer |
| Todesbilder 0 und 2 | 997, 1215 | 824, 874 | je Bild klingt der letzte Ton; der Splitterflug im Todesbild 0 war stumm, seit #437 klingen im Flug alle Töne |
| Flugton | 718 | 653 | je Bild klingt der letzte Teilschritt; mehrere Teile einer MIRV seit #440 alle |

Töne je Teilchen, Korn und Splitter: gemessen und behoben in §12.12.

**Tests:** `SirenTests` (Dauer, Stille, stehendes Bild, Gleichlauf, auch nach Computerzügen; Tonhöhe und Pegel je 10 ms gegen `s16_05`), `SpeakerSynthTests` (Pegel, keine
Spiegelfrequenz), `ShotDurationTests` (522 ms je CRI, nichts ohne „Effect“), `FramePacedSoundOutputTests`.

### 12.11 Tempoprobe des Remakes, Sitzung 15 (#434)

Stand `754da9c` unter Windows, ausgewertet von der Leitstelle (Bildabstand der Aufnahme 33 ms, zugleich die Messgenauigkeit; Einzelwerte in #434).

- **Explosionston − Bild** (`--rot 40`): `s15_01` +16 ms, `s15_02` (Panzerexplosion) +42 ms, Ziel −10 bis +30 ms; die 12 ms darüber sind weniger als ein Aufnahmebild.
- **Abschusston − erstes Flugbild:** −57 und −37 ms; MIRV, Erdkugel und Nuke −73, −75, −40 ms; Original −52, −62, −52 ms.
- **Tempo:** Laserladung 1,80–1,83 s (erwartet 1,82), 5 Meg Nuke 1,97–2,04 s (1,99), MIRV je Explosion 87–88 ms (Original 92), CRI 8/D 0,21 ms je Pixel (Probe
  0,22–0,23), High Pres. Dirt samt Erdrutsch 1,30 s (Kugel allein 1,20 s).
- **Offen:** Der Erdrutsch nach dem CRI (0,53 s) ist nicht gegen das Original geprüft, weil diese Runde dort nicht aufgenommen ist. Ball 'O' Dirt ist für eine Messung
  zu kurz.

### 12.12 Töne je Teilchen, Korn und Splitter (Fixlauf `todesbild-ton`, #437)

In fünf Bildern gibt das Original beim Zeichnen je Stück einen Ton aus, ohne `Delay`. `[ORIGINAL]` ist die Tonfolge, die Dauer ist Rechenzeit. Im Remake
hatten diese Töne keine Zeit: Todesbilder 1 und 3, der Splitterflug im Todesbild 0 und Xplosive Dirt waren stumm, in den Todesbildern 2 und 4 stand ein Ton
je Bild für alle.

**Aufnahmen** (DOSBox 0.74-3, `cycles=fixed 3000`, 44.100 Hz). Das Todesbild ist an den Farben im Feld zugeordnet (Teilchen 1–14, Funken 201–214, wachsendes Gelände, Ringe
130–159), die Dauer von der ersten bis zur letzten Flanke gemessen (Sprung über 20 von Sample zu Sample):

| Todesbild | Aufnahme: Zeitabschnitt | Ton |
|---|---|---|
| 1 | `s5_108`: 2,50–8,93 s, 14 Wellen; `s5_111`: 5,1–12,6 s, 15 Wellen; `s7_65`: 2,2–5,3 s, 7 Wellen | je Welle 24–148 ms, dazwischen still |
| 3 | `s8_77`: 2,57–3,59 s, 4 Wellen; `s7_46`: 2,87–4,69 s, 5 Wellen (ab 20 ms); `s11b_04`: 2,95–4,86 s, 6 Wellen | je Welle 27–113 ms, dazwischen still |
| 4 | `s9_16`: 2,698 s, 2169 ms; `s7_59`: 1,610 s, 2521 ms | durchgehend, steigend |
| 0 | `s7_75`: 1,57–4,25 s; `s11_04` | Flug je Splitter 3–7 Videobilder, dann Ringe |
| 2 | `s5_60`: 2,84–3,63 s | Flug aller Splitter rund 0,79 s, dann Ringe |
| Xplosive Dirt | keine im Referenz-Repo; eigene Messung, siehe unten | 150,2, 105,5 und 140,0 ms |

**Eigene Messung Xplosive Dirt.** Dasselbe DOSBox 0.74-3 (Paket von Ubuntu) lief in der Arbeitsumgebung mit der `dosbox-0.74-3.conf` des Referenz-Repos, dem Stand
`s5-1-grundfall.TWS` und `standard.CFG`; Player 1 kaufte Xplosive Dirt und schoss dreimal (Winkel 75 ←, Kraft 200, Wind 41 →), je eine WAV. Der Abschusston davor misst
100,0–100,2 ms wie in den Aufnahmen des Referenz-Repos. Die drei WAV sind nicht abgelegt (Spuren schreiben dort nicht).

**Rechenzeit je Ton** (Probe `ton.py`, Fälle 17, 36, 38, 39, Befehle zwischen zwei `Sound`; 3000 je Millisekunde):

| Fall | Befehle, Median | je Ton | Standzeit im Remake (A155) |
|---|---:|---:|---:|
| Todesbild 1 | 228 (erster Schritt 167) | 0,056–0,076 ms | 0,07 ms |
| Todesbild 3 | 193 | 0,064 ms | 0,07 ms |
| Todesbild 4 | 963 | 0,32 ms | 0,32 ms |
| Xplosive Dirt | 151 (mit Zeichnen außerhalb 119) | 0,048 ms | 0,048 ms |

**Todesbilder 1 und 3: leises Knistern.** Nach jedem `Sound` folgt sofort `NoSound`: 11 Befehle in der Probe, dazu fünf Portzugriffe mit je 2 Takten Wartezeit in DOSBox,
zusammen 21 Takte = 7 µs. Der Lautsprecher von DOSBox braucht 70 µs von einer Seite zur anderen (§12.10), kommt also nur ein Zehntel weit: rechnerisch 311 von 10.000 auf ein
Sample gemittelt, in allen Aufnahmen 307–314. Der Zähler des PIT läuft weiter, solange der Lautsprecher aus ist; steht er gerade auf niedrig, fehlt der Knackser. So ist die Tonhöhe
(100 bis 2600 Hz) im Knistern zu hören. Pegel (RMS ohne Gleichanteil; Remake von 6000 auf 5000 umgerechnet):

| | gesamt | 100–500 Hz | 0,5–1 kHz | 1–2 kHz | 2–4 kHz | 4–8 kHz | 8–12 kHz | 12–16 kHz |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `s8_77` (3) | 100 | 29 | 24 | 21 | 13 | 12 | 13 | 85 |
| `s7_46` (3) | 102 | 31 | 22 | 20 | 16 | 16 | 17 | 85 |
| `s11b_04` (3) | 102 | 29 | 22 | 19 | 13 | 11 | 13 | 87 |
| Remake, Todesbild 3 | 93 | 30 | 24 | 19 | 12 | 10 | 12 | 78 |
| `s5_108` (1) | 99 | 28 | 19 | 16 | 12 | 17 | 29 | 63 |
| Remake, Todesbild 1 | 95 | 30 | 24 | 19 | 12 | 10 | 12 | 79 |

Das ist rund 34 dB leiser als ein gewöhnlicher Ton (RMS knapp 5000). Im Todesbild 1 ist im Original der erste Schritt kürzer als die übrigen; das Band um 14 kHz verteilt sich
dort breiter. In `s5_111` und `s7_65` kommen drei einzelne laute Knackser von 0,1–0,2 ms dazu (vermutlich ein Interrupt zwischen `Sound` und `NoSound`); nicht nachgebildet.

**Todesbild 4 und Xplosive Dirt: voller Pegel, rauh, steigend.** Der PIT übernimmt einen neuen Teiler erst am Ende der laufenden Halbwelle; jede Halbwelle hat deshalb die Länge
eines der zufälligen Töne. Mittlere Tonhöhe und Pegel je Zehntel der Dauer:

| | 1 | 2 | 3 | 5 | 7 | 9 | 10 |
|---|---|---|---|---|---|---|---|
| `s9_16`, Hz / Pegel | 652 / 4835 | 1059 / 4729 | 1497 / 4618 | 2110 / 4453 | 2682 / 4294 | 3522 / 4047 | 3725 / 3985 |
| `s7_59` | 747 / 4812 | 1314 / 4666 | 1778 / 4544 | 2924 / 4224 | 3727 / 3984 | 4611 / 3703 | 4922 / 3598 |
| Remake, Beispiel mit 2520 ms | 546 / 4856 | 975 / 4755 | 1425 / 4639 | 2313 / 4398 | 2964 / 4212 | 4073 / 3876 | 4421 / 3764 |
| Xplosive Dirt, 150 ms | 258 / 4882 | 246 / 4044 | 431 / 4794 | 609 / 4837 | 820 / 4792 | 1016 / 4747 | 1112 / 4712 |
| Remake, Beispiel mit 148 ms | 181 / 4866 | 307 / 4877 | 365 / 4902 | 555 / 4858 | 709 / 4823 | 916 / 4769 | 987 / 4753 |

Die Runden sind nicht nachgestellt (andere Zufallszahlen, andere Zahl von Ringen und Körnern); vergleichbar sind Verlauf und Pegel bei gleicher Tonhöhe.

**Todesbilder 0 und 2: Splitterflug.** `5·(y_Satz − y) + 1500` je Schritt von 0,475 ms. In `s7_75` und `s11_04` ist jeder Flug als Bogen von 1500 auf rund 1600–1670 Hz und zurück zu hören, im
Remake war er stumm (`NoSound` vor dem Bild). Im Todesbild 2 fliegen elf Splitter zugleich: In `s5_60` schwankt die Tonhöhe innerhalb von 5 ms um bis zu ±130 Hz, das
Remake hielt je Durchgang (5 ms) nur den Ton des letzten Splitters.

**Umsetzung.** Core ist unverändert. `FramePacedSoundOutput.Spread` erkennt die Bildarten `Wave`, `Particles`, `Fountain`, `Grains` und `Splinters` und verteilt die letzten *Größe* zurückgehaltenen
Töne gleichmäßig auf die Standzeit des Bilds, gerundet auf ganze Millisekunden wie bisher; alles danach bleibt auf dem Sample an seiner Stelle. Die Töne klingen, während das fertige Bild steht
(im Original, während es entsteht); das ist derselbe Bezug wie bei den Ringen (§12.4). `SpeakerSynth` rechnet eine solche Folge mit Zähler und Lautsprecher wie oben in vier Schritten je Sample
und einem Tiefpass (`[APPROX]` A161), bei den Todesbildern 1 und 3 mit 7 µs je Ton (`[APPROX]` A162). Spiegelfrequenzen liegen unter 1/2000 des Grundtons. Ohne „Effect“ kein Ton.

**Aufwand** je Wiedergabe (Release, erstes Mal und danach, stark schwankend): längste Erdfontäne (3,8 s, 11.800 Töne) 20–70 ms, 1 MB; neun größte Teilchenwellen (17.595 Töne) 11–26 ms;
Xplosive Dirt (3990 Körner) 1–4 ms.

**Unverändert:** Nur `Audio` und `Desktop` sind geändert, Bilder, Endzustand, Zufall und Tonbefehle entstehen in Core und UI. Alte und neue Tonausgabe mit denselben Befehlen über 320 Runden (2967 Schüsse, jede Waffe
mindestens 128-mal, jedes Todesbild mindestens 111-mal, ES 8 und 0, Ton an und aus, Flying an und aus, 18.997.504 Befehle, 300.585.016 Samples): alle Wiedergaben gleich lang, 2361 samplegleich, in den übrigen 606
jede Abweichung innerhalb der fünf Bildarten. Bild und Ton liegen am Ende jeder Wiedergabe höchstens 1,01 ms auseinander. `PlaybackBench`: Explosionston Mittel 43,0 ms, Abschusston −53,8 ms, Sirene und
alle Zeiten in Runden der sieben Computerarten gleich.

**Offen**
- DOSBox rechnet beim Wechsel des Teilers die niedrige Halbwelle aus altem und neuem Wert zusammen; sie streut dort etwa doppelt so stark wie die hohe (`s9_16`, zweites Fünftel: 29 zu 16 %). Das
  ist eine Eigenheit des Emulators und nicht nachgebildet, das Remake klingt etwas glatter.
- CRI im Gelände, Blitz, Farbläufe und Ringe um den Panzer: gemessen und, wo nötig, behoben in §12.13.

**Tests:** `PictureToneTests` (Dauer, Stille, Tonhöhe, ohne „Effect“, Gleichlauf; Pegel gegen `s7_46`, `s8_77`, `s7_59`, `s9_16`), `FramePacedSoundOutputTests`, `SpeakerSynthTests`.

### 12.13 Alle Töne abgehakt (Fixlauf `resttoene`, #440)

**Verfahren.** Drei Quellen je Ton:

1. **Aufnahme** (DOSBox 0.74-3, `cycles=fixed 3000`), Zeit ab Beginn der Datei.
2. **Zeitprobe:** die 51 Fälle von `ton.py` (§4), jeder Zugriff auf die Ports 42h, 43h und 61h mit Zeitstempel (Befehle, je Wiederholung einer `REP`-Folge einer,
   dazu 2 Takte je Portzugriff, geteilt durch 3000 je ms, plus `Delay`). Daraus der Ton von DOSBox: neuer Teiler am Ende der Halbwelle, 70 µs von Seite zu Seite, Mittel je Sample.
   Kontrolle: Die Halbwellen des Abschusstons stimmen mit `s5_100` überein (2,25, 0,75, 1,5, 1,5, 1,5, 0,75, 1,13 … ms), Todesbild 5 mit `s7_32` in jedem Oktavband
   zwischen 4 und 18 kHz auf 1 %.
3. **Remake:** dieselben Befehle aus Core durch `FramePacedSoundOutput` und `SpeakerSynth`.

Pegel: RMS ohne Gleichanteil, Remake von 6000 auf 5000 umgerechnet. Tonhöhe: aus der mittleren Länge der Halbwellen. Werte „Original / Remake“; **fett** = vor dem Fix.

| Ton | Beleg | Dauer, ms | Tonhöhe, Hz | Pegel | Urteil |
|---|---|---|---|---|---|
| Abschuss ballistisch, MIRV | `s5_100` 0,792 s, `s7_04` 4,471 s; Fälle 0–28 | 100,1 / 100,0 | 1295 / 1286 | 4687 / 4999 | gleich |
| Abschuss Laser | `s5_122` 2,432 s, `s7_03` 3,456 s; Fall 29 | 201,1 / 202,0 | 1259 / 1296 | 4681 / 5000 | gleich |
| Flugton, ein Geschoss | `s7_04` 4,58–5,17 s, `s7_08` 1,94 s; Fall 18 | 927 / 975 (A136) | 464 / 464 | 4885 / 5000 | gleich |
| Flugton, mehrere Teile einer MIRV | `s7_04` 5,19–5,36 s; Fall 27 | je Ton 1,2 / 1,0 | Streuung der Halbwellen 28 % / 16 %, **1–4 %** | 4875 / 4856 | behoben |
| oben aus dem Feld | Fälle 24, 28 | 44,0 / 44,0 | 1178 / 1194 | 4657 / 4864, **4997** | gleich; der Ton von 4674 Hz mit behoben |
| Laser: Aufladen | `s5_122` 0,823 s, `s7_03` 1,847 s; Fall 29 | 1609 / 1615 | 2532 / 2548 | 4334 / 4512, **5000** | behoben (über 2,5 kHz) |
| Laser: Tonleiter in der Rampenrechnung `O4:371E` | Fall 29 | 14,5 / 0 | 50–5000 | – | hörbar zweifelhaft, siehe „Offen“ |
| Laser: Strahl | `s7_03` 3,70 s; Fall 5 | 757 / 756 | Band 8 kHz: Pegel 1127 / 1189, **2350**; 18 kHz: 451 / 485, **2612** | 3015 / 2350, **5000** | behoben |
| Laser: Funken | `s5_122` 2,65 s; Fall 29 | 2860 / 2873 | 2488 / 2571 | 4349 / 4543, **5000** | behoben (über 2,5 kHz) |
| Explosion: Ringe, R 3 bis 15 | `s11_01` 3,640 s; Fälle 1, 2, 7, 11 | 7,6 / 7 (R 10), 14,5 / 14 (R 15) | ein Ton statt 11 bzw. 16 | 4800 / 4980 | gleich, zu kurz für einen hörbaren Unterschied |
| Explosion: Ringe, R 30 | `s7_38` 1,314 s, `s7_46` 1,305 s; Fall 3 | 56 / 49 | Streuung 22–24 % / 13–24 %, **1 %** (ein Ton; berichtigt nach Review #445) | 4808 / 4803 | behoben |
| Explosion: Ringe, R 60 | Fall 4 | 268 / 179 (Standzeit A155) | 698 / 713, **505** (ein Ton statt 61) | 4826 / 4823 | behoben |
| Explosion: Palettenläufe | `s11_01`, `s11_02` (R 10), `s7_38` 1,37 s (R 30); Fälle 1–4, 7 | 277 / 276, 842 / 834 | R 30: 292 (Aufnahme) / 292 | 4927 / 4923 | gleich |
| CRI: Sirene | `s16_01`–`03`, `s16_05` (§12.10) | 522 / 522 | 1000–30000 | auf 1 % | gleich |
| CRI: Gelände | `s16_04` 1,897 s, `s5_42` 2,333 s, `s5_44` 2,871 s, `s5_46` 2,522 s, `s5_48` 1,191 s; Fälle 6, 8–10 | 0,22–0,30 / 0,23–0,28 je Pixel (§12.8) | 145–160 / 141–154, **289–396** | 4938–4963 / 4918–4965 | behoben |
| Sonic Blaster | `s5_63` 2,197 s; Fall 12 | 1617 / 1608 | 3713 / 3759 | 3988 / 3975, **5000** | behoben |
| Xplosive Dirt | eigene Messung (§12.12); Fall 17 | 139,8 / 134,0 | 538 / 544 | 4862 / 4864 | gleich (#437) |
| Dirt-Waffen 13–16, Lead Ball | Fälle 0, 13–16 | nur Abschuss | – | – | gleich |
| Erdrutsch, Fall des Panzers | §3: kein `Sound` | stumm | – | – | gleich |
| Blitz | `s5_100` 1,005–1,325 s (sechs einzeln), `s7_119` 13,800 s, 13,861 s; Fälle 42, 43 | 8,1–8,5 / 8,3, **0** | 973 / 865 (Mittel der Folge) | 4686 / 4705 | behoben |
| Todesbild 0: Scheibe und Beginn jedes Flugs `O5:009C–0243` | Fall 35 | 7,2 und 11 × 0,5 / 0 | 0–499 | – | hörbar zweifelhaft, siehe „Offen“ |
| Todesbilder 0, 2: Splitterflug | `s7_75` 1,589 s, `s5_60` 2,85 s; Fälle 35, 37 | 260 / 263, 293 / 289 | 1550 / 1649, 1571 / 1581 | 4534 / 4586, 4600 / 4598 | gleich (#437) |
| Todesbilder 0, 2: Ringstöße | `s7_75`, `s5_60`, `s8_05`; Fälle 35, 37 | 1340 / 1344, 2856 / 2896 | 1201 / 1297, 1152 / 1254 | 4661 / 4994, 4705 / 4997 | gleich |
| Todesbilder 0, 2: Ringe um den Panzer | Fälle 35, 37 | 163 / 166, 146 / 144 | letzter Ton je Ring 84 bis 89 % der Zeit | 4476 / 4965, 4915 / 5000 | gleich |
| Todesbilder 0, 2: Ausblenden | Fälle 35, 37 | 8,2 / 7, 8,1 / 8 | je Ton eine halbe Millisekunde | – | gleich, zu kurz |
| Todesbilder 1, 3 | `s5_108`, `s5_111`, `s8_77`, `s7_46` (§12.12); Fälle 36, 38 | 550 / 501, 486 / 492 | Knistern | 93 / 93, 98 / 92 | gleich (#437) |
| Todesbild 4 | `s7_59`, `s9_16` (§12.12); Fälle 39, 43 | 1923 / 1914 | 2331 / 2328 | 4391 / 4393 | gleich (#437) |
| Todesbild 5 | `s7_32` 1,588 s, `s7_115` 0,978 s, `s9_30` 4,935 s, `s9_51` 3,408 s; Fall 40 | 1624–1626 / 1624 | 2000–12000; bei 10 kHz Pegel 1736 / 1777, **5000** | 3058 / 3120, **5000** | behoben |
| Todesbild 6 | `s7_73` 1,716 s, `s9_63` 2,401 s (mit ES), `s5_106` 1,883 s; Fall 41 | 17,6 / 17,0 | 2000–12000 | 3213 / 3080, **5000** | behoben |
| Zug: Winkel | `s7_01` ab 1,912 s, `s7_119` ab 1,684 s; Fälle 45, 48 | 10,0 / 10,0 | 1752 / 1752 | 4540 / 5000 | gleich |
| Zug: Kraft, Laserkraft begrenzt | `s7_01` 3,024–3,477 s; Fälle 46, 47 | 10,0 / 10,0 | 1501, 2501 / gleiche Teiler | 4338 / 5000 | gleich |
| Zug: Richtung | Fall 49 | 4 × 5 / 4 × 5 | 1750, 2000, 1500, 1250 / gleiche Teiler | 4576 / 5000 | gleich |
| Menüs, Einkauf, Wertung | §3, §11 | stumm | – | – | gleich |

Unter „gleich“ fällt ein Pegelunterschied bis 1,3 dB: Die Rechteckwelle des Remakes hat keine Flanke von 70 µs. Tonhöhen zufälliger Folgen streuen von Runde zu Runde um rund 10 %. Die Zeitprobe liegt beim
CRI tiefer (87–131 Hz) als alle fünf Aufnahmen; maßgeblich sind die Aufnahmen.

**Behoben**

- **Blitz:** Das Original zeichnet den Blitz, nimmt ihn dann Zeile für Zeile zurück und gibt je Zeile einen Ton aus (159 je 52 µs), danach `NoSound`. Das Remake setzt diese Folge an das Ende der Standzeit des Bilds
  (`[APPROX]` A164). Vorher folgte `NoSound` ohne Zeit dazwischen.
- **CRI im Gelände:** alle Töne eines Schritts teilen sich dessen Bild, mit dem Zähler aus §12.12. Eine Halbwelle hat die Länge eines der Töne, tiefe Töne dauern deshalb länger als hohe; daher
  145–160 Hz statt des Mittelwerts 250 Hz der Folge.
- **Große Explosionen (R 30 und 60, Waffen 3 und 4):** ein Ton je Ring (`[APPROX]` A165). Vorher stand ein Ton 49 bzw. 180 ms. **Betrifft einen nach Gehör bestätigten Ton**, aber nur bei diesen Waffen und nur die Zeit bis
  zum ersten Farbschritt. Explosionen bis R 15 sind samplegleich.
- **MIRV mit Flugton:** Das Original spielt die Teile reihum. Core meldet dafür im Flugbild die Zahl der Schritte aller Teile (`ShotFrame.Size`); ohne diese Zahl ließen sich die Töne eines Bilds nicht von
  denen davor trennen.
- **Töne über 2500 Hz mit `Delay`:** bandbegrenzt und mit der Flanke von 70 µs wie die Sirene (`[APPROX]` A163). Vorher war ein Ton von 10 kHz 9 dB zu laut, und Spiegelfrequenzen lagen im ganzen Hörbereich
  (Todesbild 5, Band 500 Hz: 211 statt 8). Bis 2500 Hz (Abschuss, Zug, Ringstöße) bleibt die Rechteckwelle.
- **Ton nach 20 s Wiedergabe** (Review #441, P3-2): §7.

**Farbläufe:** Die Töne vor dem letzten nehmen 3 % (R 10), 5 % (R 15), 9 % (R 30), 16 % (R 60) und 26 % (MIRV) der Zeit ein; die Streuung der Halbwellen ist gleich (R 15: 41 zu 44 %, MIRV im Mittel 77 zu 71 %).
Kein hörbarer Unterschied, nicht geändert.

**Unverändert** (Base `4b13494` gegen Head, 330 Runden mit 2–6 Spielern, 2555 Schüsse, jede Waffe mindestens 113-mal, jedes Todesbild mindestens 96-mal, 3543 Blitze, 119 Sirenen, ES 8 und 0, „Effect“ und Flying an und
aus, 319.263.736 Samples):

- Bildschirm und `RandSeed` an 778.270 Bildern, Energien am Rundenende und 16.784.388 Tonbefehle gleich. Alle Wiedergaben gleich lang, Bild und Ton am Ende höchstens 1,01 ms auseinander.
- 1369 Schüsse samplegleich. In den übrigen liegen die Abweichungen in den genannten Tönen und in späteren Tonfolgen aus §12.12: Der Zähler des PIT läuft über die neuen Folgen weiter und steht danach an
  anderer Stelle seiner Halbwelle. Beginnt er auf beiden Seiten nach jedem `Delay` neu, sind 1485 Schüsse samplegleich, und **kein** Sample weicht außerhalb der genannten Töne ab.
- `PlaybackBench`: jeder Einzelwert gleich, Explosionston Mittel 43,0 ms, Abschusston −53,8 ms, auch in Runden aller sieben Computerarten.

**Aufwand** je Wiedergabe (Release): Median 0,6 statt 0,5 ms, längster Fall 53 statt 34 ms (CRI 20/D mit mehreren Toten, 24,6 s Ton). Er fällt vor dem ersten Bild an.

**Offen**

- **Laser, Tonleiter in der Rampenrechnung:** 100 Töne in 14,5 ms vor dem Aufladen. Sie bräuchten Zeit vor dem ersten Bild; das Aufladen beginnt selbst mit derselben Tonleiter.
- **Todesbild 0 und 2, Scheibe:** 104 Töne unter 500 Hz in 7,2 ms vor dem ersten Splitterflug, im Todesbild 0 dazu 0,5 ms vor jedem Flug. Auch hier fehlt im Remake die Standzeit.
- **Zug, Pause zwischen zwei Tönen:** Original 13,4 ms (Winkel) und 10,6 ms (Kraft): 8 ms `Delay(TS)` und der Rest Rechenzeit; im Remake nur die 8 ms. Der Ton selbst ist gleich, ein Schritt dauert
  mit Ton aber 18 statt 23,4 ms (Winkel) bzw. 20,6 ms (Kraft). Das ist eine Frage des Tempos (Standzeiten), hier nicht geändert.
- **Keine Aufnahme mit Ton** (nur Probe): Explosion R 60 (5 Meg Nuke, Waffe 4), Richtungstöne, begrenzte Laserkraft, Schuss oben aus dem Feld, Xplosive Dirt (eigene Messung nicht abgelegt).

**Tests:** `PictureToneTests` (Datei `PictureToneRestTests.cs`), `MirvFlightTests`, `SpeakerSynthTests`, `SampleQueueTests`.
