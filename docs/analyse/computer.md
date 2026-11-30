# Analyse `computer` – Probe der Computerspieler (Spur `computer-grund`)

Spur `computer-grund`, Runde 4, Teil 1 (Stand 30.11.2026, Claude Opus 5.5). Probe nach R3-D2 = A wie [zug.md](zug.md): Der
Originalcode läuft unverändert im emulierten PC von [feld.md](feld.md) (`feld_machine.py`, `feld_cpu.py`, `tod.py`, nur importiert);
`Core/Computer` wird in den Teilen 2–4 gegen die Ergebnisse geprüft. Grundlage: [runde.md](runde.md) §6.5 (Korrekturen dort mit
Verweis hierher), Intelligenz im Spielstand: [../formate/spielstand.md](../formate/spielstand.md), Einkauf:
[../anforderungen/wertung-einkauf.md](../anforderungen/wertung-einkauf.md) §3.

## 1. Werkzeug

`tools/reverse-engineering/computer.py`; keine Bytes der Originale im Skript (Namen der Intelligenzen werden zur Laufzeit aus
`DS:017C` kopiert); Ausgabe nur nach `analyse/computer/` (Schutzordner). Jeder Fall startet mit frischem Bootvorgang und den
Sätzen `O2:0216(1..10)`.

| Aufruf | Ergebnis |
|---|---|
| `python3 -I tools/reverse-engineering/computer.py befunde` | SHA-256 von `0129:0000–01D0`, `0129:01D0–04EA`, `0129:04EA–06A8` (Mr. Stupid samt Mengen), `O2:0078–020E`, `O7:0EF7–15C8`, `O3:0DBF–23E5` (Einkauf samt Mengen), `O4:15A3–15BE`; 7/7 ok |
| `… init` | `O2:0078(3)` je Name (7) und Startwert (7): Objektfelder, VMT, Zielmethode, `RandSeed`, Zahl der `Random` → `init.tsv` (49 Fälle) |
| `… befehl` | `0129:01D0` einmal je Fall (Objekt und Satz vorgegeben): Befehl, Objekt und Satz danach → `befehl.tsv` (30) |
| `… plan` | Zielmethode von Mr. Stupid `0129:0578` einmal: Befehl, Plan, Kraft im Satz, `RandSeed`, Zahl der `Random` → `plan.tsv` (48) |
| `… zug` | ein Computerzug in einem `feld.py`-Fall ab `O4:479A` bis `O4:4965`: Befehlsfolge, Delays, Objekt, Satz, `RandSeed`, Bild → `zug.tsv` (16) |
| `… einkauf` | `O3:0E1F` mit Computern (Entscheidung +0Eh je Fall), „Computers Can Buy“ an/aus: Punkte, ausgegeben, Bestände → `einkauf.tsv` (34) |
| `… runde [--jobs N]` | ganze Runden ab `O4:479A` bis zum Ende von `O4:44A7`, Prüfpunkte wie `tod.py` → `runde.tsv`, `runde.json` (7) |
| `… folge [--jobs N]` | zwei Spiele von `O3:7847`: Runde, Wertung, Einkauf, Mischen, zweite Runde → `folge.tsv`, `folge.json` (4) |
| `… all [--jobs N]` | alles nacheinander |

Laufzeit (ein Kern): `init`, `befehl`, `plan` je < 10 s, `zug` 40 s, `einkauf` 6 min (davon 11 Fälle je 35 s bis zur Schrittgrenze,
§7), `runde` 10 min, `folge` 12 min.

**Ablauf von `zug`, `runde`, `folge`:** Der Fall läuft wie `feld.py` bis `O4:479A`. Dort legt die Probe die Intelligenzen an
(`O2:0078` mit dem Namen im Satz, Steuerart `DS:E5A6 + 2i` = 3) und stellt `RandSeed` danach zurück – im Spiel entstehen sie in
der Spielerauswahl vor der Schlacht; die Zufallsfolge ab `O4:479A` ist damit die des Falls. Ton ist aus (`DS:E8B3` = 0), außer im
Fall mit Ton; der Fluglärm aus. `Crt.Delay` wird übersprungen und gezählt. Menschen (nur `runde`/`folge`) ziehen wie in `tod.py`
mit vorgegebenem Winkel, Kraft und Waffe (der Zug `O7:040C` wird für sie übersprungen); Computer ziehen mit dem echten `O7:040C`.
`folge` setzt `DS:4812` (alle Spieler Computer, `O2:5A2C`) passend, Wertung mit Enter, Einkauf der Menschen mit Esc.

Prüfpunkte von `runde`/`folge` (je Zeile von `runde.tsv`): `start` (`O4:479A` eines neuen Spiels), `turn` (`O4:4965` mit
Befehlsfolge), `post`, `death`, `bolt`, `next`, `end` wie `tod.py`, dazu `rating` (`O3:7984`), `shop` (`O3:79B2`) und `shuffle`
(`O3:7876`). Je Prüfpunkt: `RandSeed`, Zahl der `Random(n)`/`Random:Real` seit `O4:479A`, SHA-256 von Feld, Bild, DAC, Sätzen und
Schussprotokoll, Steuerarten, Objekte der Intelligenzen und Kurzform der Sätze.

## 2. Intelligenz anlegen (C1)

`O2:0078(n)` vergleicht den Namen im Satz (+01h) mit `DS:017C + 100h · k` und ruft den Konstruktor mit Self = nil (das Objekt
liegt auf dem Heap) und der Spielernummer; der Zeiger kommt nach `DS:3BE8 + 4n`. Ergebnis der Probe (`init`):

| k | Name | Art +00h | Konstruktor | VMT (`DS:`) | Zielmethode (VMT +4) | Menge für +0Eh |
|---:|---|---:|---|---|---|---|
| 0 | Mr. Stupid | 1 | `0129:050A` | `0002` | `0129:0578` | {1, 2, 4} |
| 1 | Lobber | 2 | `0129:06A8` | `000E` | `0129:06F6` | {1, 2, 4} |
| 2 | Rifleman | 3 | `0129:0E9C` | `001A` | `0129:0F0A` | {1, 2, 3, 4} |
| 3 | Lob & Shoot | 4 | `0129:1466` | `0026` | `0129:14D4` | {1, 2, 4} |
| 4 | Windless Wit | 5 | `0129:1612` | `0032` | `0129:1660` | {1, 2, 4} |
| 5 | Twanger | 6 | `0129:2192` | `004A` | `0129:2200` | {1, 2, 3, 4} |
| 6 | Wind Master | 7 | `0129:1B12` | `003E` | `0129:1B60` | {1, 2, 4} |

**Korrektur zu runde.md §6.5:** Twanger ist `2192`/`2200`, Wind Master `1B12`/`1B60` (dort vertauscht). Objekt: 14h Byte, Felder
+00h..+11h wie `spielstand.md`, VMT-Zeiger +12h (`mov di,12h` vor `12CE:04F5`). Init `0129:0000(Menge)` setzt +02h = 0, +03h,
+05h, +07h, +09h = 0, +0Bh = 0, +0Ch = −1, `DS:47AE` und `DS:47B4` = −1,0 (Real), dann +0Eh = `Random(4)` + 1, wiederholt bis in
der Menge (Pascal-Menge als Wertparameter, 32 Byte); danach setzt der Konstruktor +10h (`0129:01BF`) und +00h.

Belegt mit den Startwerten 0, 1, 12345678h, 9E3779B9h, DEADBEEFh (ein Aufruf), 14h (zwei Aufrufe bei Menge {1, 2, 4}: erst 3,
dann 4; bei {1..4} einer) und 10h. Jede Art verbraucht genau die Aufrufe dieser Schleife, sonst keinen Zufall.

## 3. Befehlsumsetzung `0129:01D0` (C2)

Bestätigt wie in runde.md §6.5 beschrieben (30 Fälle, `befehl`): Soll-Waffe ohne Bestand abwärts (unter 0 → 12; Fall 24 läuft 3 →
2 → 1 → 0 → 12), Soll-Kraft ≤ 10 · Energie, beim Laser zusätzlich ≤ Bestand +38h, ≥ 0 (die Kürzungen schreibt 01D0 ins Objekt);
Befehl 5, dann Winkel (1/2 je nach Richtung r), Kraft (3/4), Richtung (6), Waffe (8) – das Letzte gilt. Bei Befehl 3/4 und Abstand
> 99 ändert 01D0 die **Kraft im Satz** um 90, danach bei Abstand > 9 um 9; mit dem ± 1 des Befehls in `O7:040C` also Schritte 100 / 10
/ 1 (Abstand 100 → 201 im Satz, Abstand 10 → 291, Abstand 9 unverändert). Befehl 5 löscht +02h.

**Vor dem Computer** (`O7:0EF7`, Steuerart 3): hat die gewählte Waffe keinen Bestand, oder ist sie der Laser mit Bestand ≤ 100, ist
der Befehl 8, ohne die Zielmethode zu rufen (`O7:0F1C–0F60`); sonst ruft `O7:15A0` die Zielmethode (VMT +4). Beim Computer folgt
**kein** `Delay(TS)` (`O7:15AA`). In `O7:040C` erzeugen Winkel- und Kraftbefehle bei Ton an je einen Ton mit `Delay(10)`
(`O7:0A3E–0A65`, `O7:0B7F–0BA6`), auch beim Computer (Fall 15: 56 Delays zu 10 ms; ohne Ton keine).

## 4. Mr. Stupid `0129:0578` (C3)

Bestätigt (`plan`, `zug`): plant nur bei +02h = 0; Soll-Waffe 11, dann für w = 1..4 jede mit Bestand > 0 (die höchste gewinnt);
Winkel `Random(90)`; bei Wand dieser Runde `DS:47EC` ∈ {1, 2, 3} (Menge `0129:0558`) Richtung `Random(3)` − 1 bis ±1 und Kraft
`Random(5000)` + 20, sonst Richtung +1 bei Spielernummer ≤ N div 2, sonst −1, und Kraft `Random(300)` + 20; +02h = 1; dann `01D0`.
Wand 4 und 5 zählen wie keine Wand. Zufall je Planung: 2 Aufrufe ohne Wand, 3 + Wiederholungen von `Random(3)` mit Wand.
Beispiel: `RandSeed` 12345678h, N = 4, Spieler 1, keine Wand → Winkel 39, Richtung +1, Kraft 51, danach `RandSeed` 79FFB5BEh.

Die Planung kennt weder Ziel noch Wind; die Kraft wird erst in 01D0 auf 10 · Energie gekürzt (`plan` Fälle 40–47).

## 5. Computerzug (`zug`)

16 Züge (2 bis 6 Spieler, Wand 0–3, Waffen 1..4, 11, ohne Bestand, Laser gewählt, Energie 7 und 20, Ton): Ablauf Z1 wie beim
Menschen, dann je Aufruf von `O7:0EF7` ein Befehl bis 5. Beispiel Fall 0 (Fall A, Spieler 2): `3x6,1x50,5` – sechsmal Kraft − 10/− 1
(200 → 167), fünfzigmal Winkel (75 → 25), Feuer; `RandSeed` FE45D765h → 655B54E3h (2 Aufrufe). Fall 13: Laser gewählt (Bestand 300),
Soll-Waffe 1 → dreimal 8 (5 → 11 → 0 → 1). Fall 14: Z1 wechselt die leere Waffe 3 auf 11, der Computer dann zweimal 8.

**MIRV beim Computer** (für Teil 5): `O4:13D4` zeigt den Dialog nur bei Steuerart 1 (`O4:15B4`) oder 2 (`O4:16A2`); sonst bleiben
Muster `[bp−102h]` = 0 (`O4:15A5`) und Zündung `[bp−108h]` = 0 (`O4:18CF`) ohne Eingabe. Mr. Stupid wählt MIRV (7) nur, wenn die
Waffen 8..11 und 1..4 keinen Bestand haben (Abwärtssuche in 01D0).

## 6. Ganze Runden und Übergang (`runde`, `folge`)

Alle 7 Runden und 4 Folgen laufen bis zum Ende (`ok`), zwei Läufe sind gleich. `runde`: zwei, drei, vier, fünf und sechs Mr. Stupid
(Wand 0–3), Mensch gegen Mr. Stupid, Energie 10. Beispiel Fall 0: 54 Züge, ein Tod (Spieler 1 durch eigenen Schuss, −1000), Sieger 2,
`RandSeed` am Ende 12964DD2h.

**Zwischen zwei Runden** (`folge`): Von `end` über Wertung (`rating`) und Einkauf (`shop`) bis vor das Mischen gibt es **keinen**
Zufallsaufruf, auch nicht durch Computer; die Intelligenzen bleiben bestehen (Plan +02h = 0, die Soll-Werte der letzten Planung
bleiben im Objekt), das Mischen tauscht Zeiger und Spielernummer +10h mit (`O3:0000`). Die einzigen Zufallsaufrufe der Computer
sind die ihrer Planungen in der Runde. Für `RoundSequence` heißt das: Es fehlt kein Aufruf zwischen den Runden, es fehlen nur die
Planungen in den Zügen der Computer (`[APPROX]` dort kann mit Teil 4 entfallen).

## 7. Einkauf der Computer (`einkauf`, `O3:0E1F`)

Ein Computer kommt in den Einkauf wie ein Mensch (Geld ≥ billigster Preis, `O3:0E3D–0F19`) und nur, wenn +0Eh ≠ 0 (`O3:0F4F`,
über `0129:018D`) und „Computers Can Buy“ `DS:E8BA` ≠ 0 (`O3:0F5B`). Er durchläuft denselben Bildschirm ohne Tasten und ohne
Zufall; je Durchlauf der Schleife (`O3:11FE`) wählt er eine Kachel und drückt „+“ (`[bp−17h]` = 1), findet er keine, Done
(Cursor `[bp−4]` = Anzahl + 2). Die Wahl hängt von +0Eh ab (Kachel `DS:3BF8 + 20h · k`: +00h Index, +04h Gruppe 0/1/2, +1Ch gewählte
Bündel; Geld = Punkte − `DS:3FE2` − `DS:3FDA`):

| +0Eh | Wahl (`O3:1608–1A43`) |
|---:|---|
| 1 | k abwärts, die **kleinste** Kachel mit Waffe 1..4 (Menge `O3:0DBF`), Bestand + Bündel · gewählt < 20 und Preis ≤ Geld |
| 2 | k aufwärts, die **größte** Kachel mit Waffe 1..4 und Preis ≤ Geld; dann Kachel 1, wenn Bestand Waffe 1 + Bündel · gewählt (Kachel 1) < 20 |
| 3 | wie 2 mit Waffen 1..5 (Menge `O3:0DDF`, mit Laser) |
| 4 | k abwärts, die kleinste Kachel der Abwehr (Gruppe 2, Menge `O3:0DFF` = {0, 1, 2}) mit Preis ≤ Geld; dann Kachel 1 wie bei 2 |

Ergebnisse (`einkauf.tsv`): z. B. +0Eh = 1 mit 60000 Punkten: 2 Mark II Incin. (20) und 7 20 Kilo Nuke (14), ausgegeben 57000;
+0Eh = 3 mit 60000: 6 Laser (6000); +0Eh = 4 mit 60000: 3 Energy Shield (3000). Ohne „Computers Can Buy“ oder mit +0Eh = 0 kein
Besuch.

**Befund: der Einkauf hängt bei viel Geld.** Ist die gewählte Kachel schon bei 9 Bündeln (`O3:1D0F`, „+“ wirkt nicht mehr) und
erfüllt sie die Bedingung weiter, wählt der Computer sie in jedem Durchlauf erneut – die Schleife endet nie (Probe: nach 30 Mio.
Schritten abgebrochen, Spalte `status` „hang“). Betroffen ab etwa 78000 (Strategie 1: 9 × 20 Kilo Nuke), 100000 (2: 9 × 5 Meg
Nuke), 100000 (3: 9 × Laser), 200000 Geld (4: 9 × Energy Shield). Im Original hängt das Spiel. Die Probe hält bei der
Schrittgrenze den Stand fest (Spalte `status`: Spieler, gewähltes Geld `DS:3FDA`, Kacheln Gruppe/Index:Bündel), z. B. Fall 4
(+0Eh = 1, 200000): 71000 gewählt, 2 × Waffe 2 und 9 × Waffe 3; Fall 9 (2, 200000): 90000, 9 × Waffe 4.

**Umsetzung nach Entscheidung R4-D5 = C** (Nutzer 30.11.2026, `docs/entscheidungen.md`): Wirkt „+“ auf die gewählte Kachel nicht
mehr (9 Bündel oder zu wenig Geld), drückt der Computer Done und kauft das bis dahin Gewählte (`Core/Computer/ComputerShopping`,
`[APPROX]` mit Verweis auf R4-D5; im Original hängt der Einkauf). Bis zu dieser Stelle wählt der Nachbau dieselben Bündel wie das
Original: Die Tests prüfen für die acht `hang`-Fälle den Stand der Probe beim Hängen plus Done (ausgegeben + gewähltes Geld,
Bestand + Menge · Bündel), für alle übrigen Fälle die Bestände bitgleich. Fälle 32/33 (Strategie 2, 25000, Bestand Incinerator
20 bzw. 19) prüfen die Grenze „< 20“ für Kachel 1 (Review P3-1).

**Entscheidungsvorlage (R4, Einkauf der Computer bei viel Geld):**

| Option | Vorteil | Nachteil |
|---|---|---|
| A: wie das Original hängen (Endlosschleife) | originalgetreu | Spiel unbenutzbar, sobald ein Computer reich ist |
| B: Ausnahme wie jetzt (Absturz mit Meldung) | sichtbar, nichts erfunden | Schlacht bricht ab |
| C: Wird „+“ abgelehnt, drückt der Computer Done (kauft das Gewählte) | kleinste Abweichung, Ergebnis wie ein Mensch an dieser Stelle | Verhalten nicht aus dem Original belegt |
| D: Die volle Kachel überspringen und die nächste passende wählen | kauft mehr | weicht stärker ab, eigene Regel |

Empfehlung: **C**, mit `[APPROX]` und Test gegen die Probe für alle Fälle ohne Hängen. **Entschieden: C** (R4-D5, 30.11.2026).

## 8. Offen

- Lobber, Rifleman, Lob & Shoot, Windless Wit, Twanger, Wind Master (Welle 2); die Probe legt sie schon an (`init`), plant aber nur
  mit Mr. Stupid.
- Hilfsobjekt-Mechanik (C6): Init mit `Random(4)` ist für alle Arten belegt (§2); Kopie und Rückkopie der ersten 12h Byte bleiben
  synthetisch (R4-D4 = D).
- Entscheidung zum Hängen des Einkaufs (§7).
- Das Schussprotokoll `DS:4A80` wird zu Rundenbeginn nicht geleert (Probe `folge`, zweites Spiel); `Core/Round/RoundPlay` legt es
  je Runde neu an. Eine Runde liest nur Einträge ihrer eigenen Schüsse (+5Eh beginnt bei 0), für Welle 2 (Lobber) prüfen.
- ~~Die Beschreibungen C8 (Twanger) und C9 (Wind Master) in runde.md §6.5 wurden mit den vertauschten Adressen erstellt; ob sie
  der richtigen Zielmethode (`2200` bzw. `1B60`) folgen, prüft Welle 2.~~ Geprüft (§10.4): sie sind vertauscht, C8 beschreibt
  `1B60` (Wind Master), C9 `2200` (Twanger); Entscheidung zur Zuordnung auf die Spuren offen (§10.5).

## 10. Rifleman, Lob & Shoot, Twanger, Wind Master (Spur `computer-sicht`)

Spur `computer-sicht`, Runde 4, Welle 2, Teil 1 (Stand 30.11.2026, Claude Opus 5.5). Probe
`tools/reverse-engineering/computer_sicht.py`: importiert `computer.py` (unverändert) und hängt sich mit eigenen Haltepunkten in
dessen ganze Runden (`run_battle`). Ausgabe nur nach `analyse/computer/` (`sicht.tsv`, `sicht_plans.tsv`, `sicht.json`).

| Aufruf | Ergebnis |
|---|---|
| `python3 -I tools/reverse-engineering/computer_sicht.py befunde` | SHA-256 von `0129:0E9C–1466` (Rifleman), `1466–1612` (Lob & Shoot), `1B12–2192` (Wind Master), `2192–2F4D` (Twanger); 4/4 ok |
| `… runde [--only I …] [--jobs N]` | ganze Runden (25 Fälle, Liste `RUNDEN`), Prüfpunkte wie `computer.py runde`; dazu je Planung (Zielmethode mit +02h = 0): Spieler, `RandSeed` davor und nach dem ersten `01D0`, Objekt (2Ah Byte), Befehl, Hilfsobjekte und jedes Zurückkopieren des Bilds aus dem Puffer `DS:E5BC` (Zahl und SHA-256 der Pixel, die sich vom Puffer unterscheiden: Adresse als Wort, Farbe) |
| `… csharp` | Testdaten `ComputerSichtProbeData.cs` aus `sicht.json` |

Laufzeit: die ersten 20 Runden 9 min auf zwei Kernen. Alle Fälle `ok`. Runden 20–24 (Twanger, Teil 3) siehe §10.6.

### 10.1 Rifleman `0129:0F0A` (C5)

Bestätigt und in `Core/Computer/Rifleman.cs` bitgleich nachgebaut (Runden 0–8, 18, 19: alle Prüfpunkte, jede Planung mit Objekt,
Werten und Sichtlinien-Pixeln). Ergänzungen und **Korrekturen zu runde.md §6.5 C5**:

- Das Objekt ist größer als 14h Byte: Werte je Spieler i als Wort bei +14h + 2i (i = 1..N, also ab +16h). Sie stehen nur im Objekt,
  nicht im Spielstand. Ein Wert kann negativ werden (mehr als 100 Geländepixel, Probe Runde 18: −30).
- Ablauf der Planung: Bildschirm in den Puffer `DS:E5BC` (`Move`, `0129:0F2F`), `SetColor(Spieler + 19)` (bleibt danach gesetzt),
  Soll-Waffe 1. Je Spieler Wert 1000, ÷ 10 (`idiv`), wenn y_i > y + 3; 0 für Tote, sich selbst und das eigene Team (+66h). Bei Wert > 0
  die Linie: d = `Sqrt(dx² + dy²)` (`0DBD:008F`), Schritte k = 1..Trunc(d), Pixel (x + Trunc(dx / d · k), y + Trunc(dy / d · k));
  zuerst `GetPixel` (Farbe 2 → Wert − 1), dann `PutPixel` Farbe i + 19. **Spätere Linien lesen die früheren:** wo sich Linien
  kreuzen, ist das Geländepixel schon umgefärbt und zählt nicht mehr.
- Ziel +0Ch beginnt bei 0, Höchstwert bei −32767; der erste Spieler mit dem höchsten Wert gewinnt (ohne Gegner also Spieler 1).
- **Waffe** (Korrektur): bei Wert > 990 die höchste Waffe w = 2..4 mit Bestand, deren Radius 15 / 30 / 60 **kleiner** als
  `Sqrt(dx² + dy²)` ist (`RealCmp` Abstand gegen Radius, `ja`) – nahe Ziele bekommen die kleinere Waffe. Bei Wert ≤ 990 und
  Laserbestand > 100 der Laser (Runde 6).
- dx = x_Ziel − x, dy = y − y_Ziel + 4 (0 → 1), Winkel |Trunc(Deg(ArcTan(dy / dx)))|, Kraft 1000, Richtung −1, wenn das Ziel eine
  kleinere Nummer hat. y_Ziel − 4 > y: Winkel `Random(70)` + 10, Waffe 1, ohne Wand 1–3 (Menge `0129:0EEA` = {1, 2, 3}) Kraft
  `Random(280)` + 20 und Winkel 45. Zufall je Planung also 0, 1 oder 2 Aufrufe.
- Am Ende Bildschirm aus dem Puffer zurück (`0129:1424`): sichtbar bleibt nichts, aber **der Puffer `DS:E5BC` hält danach das Bild
  vom Beginn der Planung**. Der Nachbau rechnet auf einer Kopie des Bildschirms (`ComputerContext.Screen`), das Ergebnis der Runden
  ist gleich (Prüfpunkte mit Feld-Hash); das Zeichnen im Bild ist Teil 4.

### 10.2 Lob & Shoot `0129:14D4` (C6)

Probe Runden 9–12 (Nachbau Teil 5, nach Merge von `computer-wurf`). Wand der Runde in `0129:14B4` = {1, 2, 3} → Hilfsobjekt
**Rifleman** (`0129:0E9C`), sonst **Lobber** (`0129:06A8`), beide mit Self = nil (Heap) und der Spielernummer +10h. Ergänzungen zu
runde.md §6.5 C6:

- Kopiert wird aus dem **Tabellenobjekt** `DS:3BE8 + 4 · Spieler` (+10h des eigenen Objekts), nicht aus Self; im Spiel ist das
  dasselbe Objekt. Die Kopie umfasst die Art +00h: das Hilfsobjekt plant mit Art 4 (Probe: `helpercmd` zeigt Art 4, VMT 001Ah bzw.
  000Eh bleibt).
- Die Zielmethode des Hilfsobjekts läuft ganz, **mit ihrem eigenen `01D0`**: dessen Befehl wird verworfen, aber `01D0` ändert schon
  die Kraft im Satz (± 90 / ± 9 bei Befehl 3/4) und die Soll-Werte. Danach Rückkopie, `Done` über VMT +8 mit Freigabe, dann `01D0` des
  eigenen Objekts – in einem Planungsaufruf läuft `01D0` also zweimal (Runde 10, Planung 3: Hilfsobjekt Befehl 5, danach eigener
  Befehl 5).
- Das Init des Hilfsobjekts zieht `Random(4)` (Rifleman {1..4}: ein Aufruf; Lobber {1, 2, 4}: einer oder mehr) und setzt
  `DS:47AE`/`DS:47B4` auf −1,0 – das sind Werte des Lobbers (`computer-wurf`), die so bei jeder Planung zurückgesetzt werden.

### 10.3 Ganze Runden

20 Fälle: Rifleman (0–8, 18, 19: Wand 0–3, 2–6 Spieler, Waffen 2..4, Laser, Teams, Mensch gegen Rifleman), Lob & Shoot (9–11),
gemischt mit Mr. Stupid (12), `2200` (13–15), `1B60` (16, 17). Die Waffen 1–5 kommen alle vor (Runden 6, 18, 19). Twanger
(Teil 3): 20–24 (Wand 3, Waffen 2..4, Laser, drei Teams, gemischt).

### 10.4 Befund: Twanger und Wind Master sind in runde.md §6.5 vertauscht beschrieben

§2 hat die Adressen über die Namenstabelle korrigiert (Twanger `2192`/`2200`, Wind Master `1B12`/`1B60`); die Texte C8 und C9 gehören
aber zum Code, nicht zum Namen:

- **`1B60` (Wind Master)** ist der Text von **C8**: Ziel `Random(N)` + 1 bis lebend, nicht er selbst, anderes Team; Zielkreuz
  (`0CC8:017D`, Löschen mit `0CC8:0687` aus dem Puffer); Winkel `Random(180)`; Wurfgleichung mit Wind · 0,5 / 5000 (`DS:E8A2`).
  Kein `Move` zurück, kein Hilfsobjekt (Probe Runden 16, 17: 2–6 Zufallsaufrufe je Planung).
- **`2200` (Twanger)** ist der Text von **C9**: bei Wand 1–3 Sichtlinien mit Spiegelung, zwei Zeichnungen, jede mit Rückkopie aus
  dem Puffer (`0129:2913`, `0129:2DD2`; Probe Runden 14, 15); ohne Wand 1–3 Hilfsobjekt **Rifleman**
  (`0129:2ED6`; Runde 13: Sichtlinien gleich denen des Riflemans in Runde 0). Die Einzelheiten von C9 (Spiegelung, Kraft,
  Winkel über die Decke) prüft die Spur, die `2200` umsetzt.

Die Namen passen dazu: Wind Master rechnet mit Wind, Twanger („Twang“) prallt von Wand und Decke ab.

### 10.5 Entscheidungsvorlage: Zuordnung von Twanger und Wind Master auf die Spuren

Problem: Der Plan (R4-D6 = A) gibt `computer-sicht` „Wind Master (C9: Sichtlinien mit Spiegelung …)“ und `computer-wurf` „Twanger
(C8)“ – nach §10.4 beschreibt C9 aber den Twanger und C8 den Wind Master. Name und Inhalt der Aufträge widersprechen sich.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: nach Inhalt tauschen: `computer-sicht` Twanger `2200` (Sichtlinien, Hilfsobjekt Rifleman) in `Twanger.cs`, `computer-wurf` Wind Master `1B60` (Wurfgleichung mit Wind, wie Windless Wit) in `WindMaster.cs` | Themen der Spuren bleiben (Sichtlinien gegenüber Wurfgleichung), keine neue Abhängigkeit: Twanger braucht den Rifleman dieser Spur, Wind Master den Windless Wit von `computer-wurf` | Dateigrenzen im Plan ändern; `computer-wurf` läuft schon (Leitstelle muss beide Spuren informieren) |
| B: nach Namen wie im Plan: `computer-sicht` Wind Master `1B60`, `computer-wurf` Twanger `2200` | kein Planwechsel | Abhängigkeit in beide Richtungen: Wind Master braucht Wurfgleichung und Zielkreuz von `computer-wurf`, Twanger den Rifleman von `computer-sicht` – je ein Teil wartet auf den Merge der anderen Spur |
| C: beide Arten aus beiden Spuren nehmen, kleine Folgespur nach Merge beider | keine Abhängigkeit jetzt | dritter Lauf und drittes Review |
| D: `computer-sicht` macht beide nach Merge von `computer-wurf` (wie Lob & Shoot) | eine Spur für die Arten mit Hilfsobjekt | `computer-sicht` wird länger, Fortsetzungsgrenze knapp |

Empfehlung: **A**. Bis zur Entscheidung ist Teil 3 von `computer-sicht` blockiert (`AGENTS.md` §2.10).

**Entschieden: A** (Nutzer 30.11.2026, R4-D7): Twanger `2200` in `computer-sicht` (§10.6), Wind Master `1B60` in `computer-wurf`.

### 10.6 Twanger `0129:2200` (C9)

Teil 3 (Stand 30.11.2026, Claude Opus 5.5): in `Core/Computer/Twanger.cs` bitgleich nachgebaut, Probe Runden 13–15 und 20–24
(Wand 0–3, 2–6 Spieler, gewählt Waffe 1, 3, 4 und Laser, Teams, gemischt mit Rifleman und Mr. Stupid): alle Prüfpunkte, jede Planung mit
Objekt, Werten und den Pixeln beider Zeichnungen. Objekt 40h Byte (VMT `DS:004A`, Wort 0): Werte je Spieler +14h + 2i, Rang
+2Ah + 2i. **Korrekturen und Ergänzungen zu runde.md §6.5 C9:**

- Ohne Wand 1–3 (Menge `0129:21E0` = {1, 2, 3}) plant ein **Hilfsobjekt Rifleman** wie bei Lob & Shoot (§10.2): Init mit
  `Random(4)`, Kopie der 12h Byte aus `DS:3BE8 + 4 · Spieler`, Zielmethode samt eigenem `01D0`, Rückkopie, `Done`, dann `01D0` des
  Twangers. Die Wörter +14h.. des Twangers schreibt dann niemand; die Probe zeigt dort Heap-Inhalt (Test vergleicht sie nicht).
- Mit Wand 1–3: Bildschirm in den Puffer (`0129:2238`), `SetColor(Spieler + 19)`, Soll-Waffe 1. Je Spieler i Wert 1000, −1 für
  sich selbst, Tote und das eigene Team (**kein** ÷ 10 für tiefer stehende). Für die übrigen die **gespiegelte Sichtlinie** in
  Farbe i + 19, Richtung −1 bei x_i < x:
  - t = ArcTan(|(y − y_i + 2 · (y_i − 28)) / (x_i − x)|) – Zähler und Nenner sind in runde.md vertauscht; das ist der Winkel zum
    Spiegelbild des Ziels an der Decke y = 28.
  - h = y − 28 (`DS:4748`), w = Trunc(Richtung · h / (Sin t / Cos t)) (`DS:4746`, Wörter): Deckenpunkt (x + w, y − h).
  - Aufwärts Trunc(d) Schritte k (d = Sqrt(w² + h²)): Pixel (Trunc(x + w / d · k), Trunc(y − h / d · k)) – Trunc **der Summe**,
    nicht wie beim Rifleman x + Trunc(…) –, **je Pixel Farbe 2 Wert − 3**; abwärts vom Deckenpunkt (e, f) zum Panzer i
    (w = x_i − e, h = y_i − f) ebenso mit (Trunc(e + w / d · k), Trunc(f + h / d · k)), je Pixel Farbe 2 Wert − 1. Zuerst
    `GetPixel`, dann `PutPixel`: spätere Linien lesen die früheren.
- Auswahl (`26B2–28F5`): laufender Rang (Start 1, Maximum 0) steigt mit jedem neuen Maximum und geht an jeden Spieler auf dem
  Maximum bis dahin; Ränge unter dem höchsten werden gelöscht – übrig bleiben die Spieler mit dem besten Wert. Werte auf 0, für
  diese Spieler 1000 − Trunc(Sqrt((x − x_i)² + (y − y_i)²)); Ziel +0Ch der erste mit dem höchsten Wert über 0 (also der
  **nächste** unter den gleich guten). Ohne Gegner bliebe das Ziel 0 (im Spiel nicht erreichbar, Nachbau wirft).
- Bildschirm zurück (`2913`), Wert des Ziels 1000, dessen Linie **noch einmal** gezeichnet, jetzt mit Richtung −1 bei
  **kleinerer Spielernummer** (nicht nach x), Bildschirm zurück (`2DD2`). Die Probe zeigt zwei Rückkopien je Planung.
- Plan: Kraft `Random(51)` + 950 (einziger Zufall), Winkel Trunc(Deg(ArcTan(|(y − y_t + 2 · (y_t − 28)) / (x_t − x)|))),
  Richtung nach dem Vorzeichen von x_t − x, Waffe 1; bei Wert > 990 die höchste Waffe 2..4 mit Bestand, deren Radius 15 / 30 / 60
  kleiner als Sqrt((x_t − x)² + (y − y_t)²) ist, sonst bei Laserbestand > 100 der Laser (wie Rifleman).
- `DS:4746`/`4748` sind sonst Schleifenzähler der Overlays (dort vor dem Lesen gesetzt); der Nachbau hält sie lokal.

Im Bild (`UI/Screens/PlayfieldComputerSicht.cs`): jede Zeichnung ein Bild lang, beim Twanger mit Wand also zwei Bilder
nacheinander (`[APPROX]` wie §10.1).
