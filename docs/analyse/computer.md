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
  mit Mr. Stupid. Lobber, Windless Wit und Wind Master: §9 (`computer_wurf.py`); Twanger nach R4-D7 bei `computer-sicht`.
- ~~Hilfsobjekt-Mechanik (C6): Init mit `Random(4)` ist für alle Arten belegt (§2); Kopie und Rückkopie der ersten 12h Byte bleiben
  synthetisch (R4-D4 = D).~~ Gegen die Probe geprüft mit Lob & Shoot und Twanger (§10.2, §10.6).
- Entscheidung zum Hängen des Einkaufs (§7).
- Das Schussprotokoll `DS:4A80` wird zu Rundenbeginn nicht geleert (Probe `folge`, zweites Spiel); `Core/Round/RoundPlay` legt es
  je Runde neu an. Eine Runde liest nur Einträge ihrer eigenen Schüsse (+5Eh beginnt bei 0); der Lobber liest bei Schuss S nur
  die Einträge 1..S − 1 dieser Runde (§9.2), das alte Protokoll wirkt also nicht.
- Die Beschreibungen C8 (Twanger) und C9 (Wind Master) in runde.md §6.5 wurden mit den vertauschten Adressen erstellt: C8
  beschreibt Wind Master `1B60`, C9 Twanger `2200` (§9.4, §10.4; Zuordnung R4-D7 = A).

## 9. Lobber, Windless Wit, Wind Master (Spur `computer-wurf`)

Spur `computer-wurf`, Runde 4 Welle 2, Teil 1 (Stand 30.11.2026, Claude Opus 5.5). Werkzeug
`tools/reverse-engineering/computer_wurf.py` (nutzt die Hilfen von `computer.py`, ändert dort nichts); Ausgabe nur nach
`analyse/computer-wurf/` (Schutzordner).

| Aufruf | Ergebnis |
|---|---|
| `python3 -I tools/reverse-engineering/computer_wurf.py befunde` | SHA-256 von `0129:06A8–0E9C` (Lobber), `0129:1612–1B12` (Windless Wit), `0129:2192–2F4D` (Twanger), `0129:1B12–2192` (Wind Master), `0CC8:017D–0351` (Ellipse ohne Viewport), `0B25:00BD–00F4` (Tan in Grad), `12CE:0AB8–0B26` (LongInt-Division); 7/7 ok |
| `… plan` | Zielmethode der Art einmal je Fall (Sätze, Schussprotokoll, Objekt, Wand, Wind, `RandSeed` vorgegeben): Befehl, Objekt beim Eintritt in `01D0` (Plan vor den Kürzungen) und danach, Satz (+5Eh), `RandSeed`, Zahl der `Random(n)`/`Random:Real`, Zeichenaufrufe, Viewport-Kopie `DS:E8FA` → `plan.tsv` (88: Lobber 0–44, Windless Wit 45–62, Twanger 63–66, Wind Master 67–87) |
| `… zug` | ein Computerzug wie `computer.py zug` mit diesen Arten → `zug.tsv` (14; Fall 10 mit Lenkung Herb für #219, 11–13 Wind Master) |
| `… runde [--jobs N]`, `… folge [--jobs N]` | ganze Runden bzw. zwei Spiele wie `computer.py` mit diesen Arten → `runde.tsv`/`.json` (12; 9–10 mit Wind Master, 11 Lobber mit Herb für #219), `folge.tsv`/`.json` (3; 2 mit Wind Master) |
| `… all [--jobs N]` | alles nacheinander |
| `… csharp` | Testdaten `ComputerWurfProbeData.cs` aus `plan.tsv` |
| `… csharp-runden` | Testdaten `ComputerWurfRoundProbeData.cs` aus `zug.tsv`, `runde.json`, `folge.json` (Generator von `computer.py`) |

**Ablauf von `plan`:** Der `feld.py`-Fall A mit N Spielern läuft bis `O4:479A` (Grafikzustand des Spiels: Viewport,
Seitenverhältnis, Puffer); dort legt die Probe die Intelligenzen an, setzt die Sätze 1..N fest (x = 40 + 60 (i − 1), y = 150,
Team i, Energie 100, +5Eh = 1, Bestände 99/30/5 der Waffen 0/1/11, sonst 0), dann die Felder des Falls, und ruft die
Zielmethode einmal (geschachtelter Aufruf).

**Zeichnen in `plan`:** Bildschirm `A000:0000` und Puffer `DS:E5BC` werden vor dem Aufruf mit festen Mustern gefüllt (Bild:
Pixel (x, y) = (7x + 13y) mod 256, Puffer: (3x + 5y + 128) mod 256). Jeder Aufruf einer Zeichenroutine aus `U129` (Graph
`SetColor` `0E26:1DC2`, `Circle` `0E26:11EA`, `Line` `0E26:1C86`, `UCC8:017D`, `UCC8:0687`, `UCC8:0BB6`, `UCC8:0BFF`, `Move`
`12CE:0A81`) steht mit Rücksprungstelle, Argumenten (Pascal-Reihenfolge) und SHA-256 des Bildes beim Eintritt (16 Zeichen) in
der Spalte `draws`; dazu Bild und Puffer am Ende (`screen_restored`: Bild gleich dem Muster, `buffer_is_screen0`: Puffer gleich
dem Bildmuster). Grundlage für den Zeichenweg der Teile 2–4. Die Spalte `viewport` (Kopie `UCC8:0006` in `DS:E8FA`–`E902`:
x1, y1, x2, y2, Clip) ist in allen Fällen (0, 0, 319, 199, 1) (bis 30.11.2026 las die Probe dort versehentlich `DS:E902`).

**Laufzeit:** `plan` 2 min, `zug` 30 s (ein Kern), `runde` 6 min, `folge` 5 min (je zwei Kerne).

### 9.1 Hilfsroutinen

- **`12CE:0AB8`** ist die vorzeichenbehaftete LongInt-Division der Laufzeit (DX:AX durch BX:CX, Quotient DX:AX, **Rest BX:CX**
  mit dem Vorzeichen des Dividenden, Teiler 0 → Laufzeitfehler 200). Der Lobber ruft sie mit BX:CX = 32767 und liest den Rest:
  die „Begrenzung“ ist **`mod 32767`** (Pascal-`mod`, Vorzeichen des Dividenden). Belegt mit `plan` Fälle 30–32 (z. B.
  90 · 900 = 81000 → 15466, −81000 → −15466).
- **`0B25:00BD`** = Tan in ganzen Grad: `0B25:0000(a)` (Sin) / `0B25:005A(a)` (Cos) mit `@RealDiv` (Real48); bei 90° Teiler 0.
- `12CE:0B3E` = Abs(LongInt), `12CE:128F` = Sqrt, `0DBD:008F` = Sqrt(a² + b²), `UCC8:0006` kopiert den Viewport
  (`Core/Numerics/Real48.Trig.cs`, `Core/Graphics/Viewport.cs`).
- **`UCC8:017D(x, y, rx, ry, Farbe)`** ist dieselbe Mittelpunkt-Ellipse wie `UCC8:0351` (Ganzzahlen in 32 Bit, vier Punkte je
  Schritt), aber **ohne Viewport-Versatz und ohne Clipping**: Adresse x + 320 y (16 Bit) in `VideoSeg` `DS:E904`. Nachbau
  `VgaDraw.Ellipse` mit Viewport (0, 0, 319, 199) ohne Clip. `UCC8:0687` (aus dem Puffer zurück) addiert dagegen den Viewport und
  clippt (`VgaDraw.CopyEllipse`).

### 9.2 Lobber `0129:06F6` (C4)

Sätze `DS:402E + 74h · n`: x +0Fh, y +11h, Energie +21h, lebt +23h, Bestand +2Eh + 2w, Schuss +5Eh, Team +66h.
Schussprotokoll `DS:4A80 + 7DAh · n + 10 · k` (k = 1, 2, …): +2 Kraft, +6 Einschlag x, +8 Einschlag y (`runde.md` §5.9).
P = eigener Spieler (+10h), S = +5Eh von P (Z1 zählt es vor dem Zug hoch, §5.9: Nummer des aktuellen Schusses).

1. **Nur bei +02h = 0:** Ziel +0Ch = P, Waffe +09h = 1, bester Abstand = 32767; ist |Richtung +07h| ≠ 1, wird sie 1; d = +07h,
   bei S = 1 **d = −d, wenn `Random:Real` ≤ 0,5** (genau: nicht größer als 0,5).
   - S < 3: Ziel wiederholt um d weiter (über N → 1, unter 1 → N), bis lebend, ≠ P und anderes Team (ohne Gegner endlose Schleife;
     dann ist die Runde aber vorbei).
   - S ≥ 3: für i = 1..N: Abstand = |x des Einschlags k = S − 1 − x_i| (16 Bit); ist er **kleiner** als der beste und i ≠ P,
     lebend, anderes Team, wird i Ziel. Ohne Treffer bleibt das Ziel P.
2. **Immer** (auch bei offenem Plan): Ziel > N → 1. Liegt das Ziel rechts (> P) bei Richtung −1 oder links (< P) bei Richtung +1,
   setzt der Lobber **+5Eh des eigenen Satzes auf 1** (Spielzustand, nicht nur das Objekt). Dann Richtung = +1, wenn Ziel > P,
   sonst −1.
3. Ist jetzt +02h = 0: bei +5Eh = 1 Winkel 75, Kraft `Random(100)` + 100, +02h = 1; bei +5Eh = 2 Winkel 75, Kraft
   `Random(200)` + 200, +02h = 1.
4. Bei +5Eh > 2 und +02h = 0 (**Winkel bleibt unverändert**, also der Wert der letzten Planung; ein neues Objekt hat 0):
   - Bild nach `DS:E5BC` sichern (`Move` 64000 Byte; **der Puffer behält danach diese Kopie**), `SetColor(P + 19)`,
     `Circle(x_Ziel, y_Ziel − 2, 7)`.
   - für i = 1..S − 2, j = i + 1..S − 1: Kreuz am Einschlag i (`Line(x−5, y−5, x+5, y+5)`, `Line(x−5, y+5, x+5, y−5)`, je Paar
     erneut); dx = x_j − x_i (16 Bit, 0 → 1), dp = P_j − P_i (LongInt, 0 → 1), s = Real(dp) / Real(dx), e = x_Ziel − x_i
     (LongInt), v = Trunc(Real(e) · s) **mod 32767**, +02h = 1. Wirksam ist nur das letzte Paar i = S − 2, j = S − 1.
   - Kraft = P_i + v (16 Bit, i = S − 2); negativ → −2 · Kraft.
   - Waffe: 1; |e| > 5 → 2, > 15 → 3, > 30 → 4; solange der Bestand < 1: 4 → 3 → 2 → 1 → 11 → 0 (andere Werte kommen nicht vor).
   - Bild aus `DS:E5BC` zurück (`Move`). Das Bild ist danach wie vorher, der Puffer enthält das Bild (Fälle 21–43).
5. `0129:01D0` (Befehl).

**Abweichung im Nachbau** (`[APPROX]`, R9-D7, #484): siehe §9.11.

Zufall: S = 1: `Random:Real` und `Random(100)`; S = 2: `Random(200)`; sonst keiner. Belege `plan` 0–44, z. B. Fall 0
(`RandSeed` 12345678h, 4 Spieler, P = 1): Ziel 2, Kraft 131; Fall 11 (S = 2, Richtung −1): Ziel 4 zyklisch, +5Eh → 1, Kraft
`Random(100)` + 100 = 159; Fall 21 (S = 3, Einschläge (150, 100), (300, 200)): Ziel 4 (x 220), Kraft 150 + 120 · 150 / 100 = 330,
Waffe 4 → 1 (ohne Bestand 2..4).

**Korrektur zu runde.md §6.5 C4:** die Begrenzung ist `mod 32767`; Kreuze nur an den Einschlägen 1..S − 2; die Fehlweite misst
das Ziel gegen den vorletzten Einschlag (e mit i = S − 2); bei S ≥ 3 setzt der Lobber keinen Winkel; +5Eh wird zurückgesetzt,
sobald die Richtung zum Ziel nicht zur bisherigen passt (auch mitten in der Zählung).

### 9.3 Windless Wit `0129:1660` (C7)

Nur bei +02h = 0 (sonst gleich `01D0`):

1. `UCC8:0006` (Viewport), Bild nach `DS:E5BC` sichern. Ziel = `Random(N)` + 1, wiederholt bis lebend, ≠ P, anderes Team.
2. **Zielkreuz:** `SetColor(P + 19)`; zweimal für c = −15..15: `UCC8:017D(x_Z, y_Z, 15, |c|, P + 19)`,
   `UCC8:017D(x_Z, y_Z, |c|, 15, P + 19)`, `UCC8:0687(x_Z, y_Z, 15, |c|, Puffer)`, `UCC8:0687(x_Z, y_Z, |c|, 15, Puffer)`
   (Ellipsen zeichnen und aus dem Puffer löschen); danach ganzes Bild aus dem Puffer.
3. Bis zu **41 Versuche** (Abbruch, wenn passend oder nach dem 41.): X = x_Z − x_P, Y = y_Z − y_P (16 Bit); Richtung +07h = +1 bei
   X > 0, sonst −1; Winkel +05h = `Random(90)`; X = Trunc(Real(X) − Cos(a) · 8 · r), Y = Trunc(Real(Y) + Sin(a) · 8) − 1 (Gradtabelle
   `0B25`, Rohrspitze); v² = |(Real(X) · 0,05) · Real(X) / (Real(|X|) · Tan(a) + Real(Y))|, v = Sqrt(v²), w = Tan(a) · v;
   Kraft +03h = Trunc(Sqrt((50 · w)² + (50 · v)²)) (`0DBD:008F`). **Verworfen**, wenn Tan(a) < |Y / X| und Y < 0, oder wenn
   10 · Energie < Kraft. Teiler 0 (X = 0 oder Nenner 0) wäre Laufzeitfehler 200 (in den Fällen nicht aufgetreten; Nachbau: §9.10).
4. Waffe 11, überschrieben von jeder Waffe 1..4 mit Bestand > 0 (die höchste gewinnt); +02h = 1, auch wenn alle Versuche
   verworfen wurden (es gelten die Werte des 41.). Dann `01D0`.

Zufall: Zielwahl (≥ 1 Aufruf) plus ein `Random(90)` je Versuch (Fall 55: Energie 1, 2 + 41 = 43). Wind und Wand bleiben
unberücksichtigt (Fall 60 gleich Fall 45). Bild am Ende gleich dem Muster, Puffer gleich dem Bild.

Rechenfolge (Real48, linker Operand zuerst; Teil 3): X = Trunc(Real(X) − Real(Richtung) · (Cos(a) · 8)), Y = Trunc(Real(Y) +
Sin(a) · 8) − 1, Nenner D = Real(Y) + Tan(a) · Real(|X|), v = Sqrt(|((Real(X) · 0,05) · Real(X)) / D|), w = Tan(a) · v,
Kraft = Trunc(Sqrt((w · 50)² + (v · 50)²)); Prüfung Tan(a) < |Real(Y) / Real(X)| (Vergleich `12CE:11D8`). Tan = Sin(a) / Cos(a)
(`0B25:00BD`).

### 9.4 Twanger `0129:2200` – Befund: Inhalt von C9, nicht C8

Die Texte C8 und C9 in runde.md §6.5 entstanden mit vertauschten Adressen (§2). Nach der Disassembly gilt: **Twanger `2200`**
prüft die Wand dieser Runde gegen die Menge `0129:21E0` (`12CE:0E02`); bei Wand plant er mit Sichtlinien (`UCC8:0BFF`/`0BB6`,
Spiegelung), Kraft `Random(51)` + 950, Winkel über ArcTan mit dem Deckenweg (y_Ziel − 28) – das ist der Text **C9**; ohne Wand legt
er ein Hilfsobjekt **Rifleman** an (`0129:0E9C`), kopiert 12h Byte hinein (`12CE:0566`), ruft dessen Zielmethode, kopiert zurück
und gibt es frei (VMT +8) – wie Lob & Shoot (C6). **Wind Master `1B60`** ist dagegen die Wurfgleichung wie Windless Wit mit
Winkel `Random(180)` und halbem Wind (`DS:E8A2` · 0,5 / 5000), Kraft auf ±32767 begrenzt – der Text **C8**. Probe: `plan` 63–66
(ohne Wand Kraft 1000 wie Rifleman), `zug` 8–9, `runde` 8.

Damit gehört Twanger inhaltlich zu den Sichtlinien (`computer-sicht`, braucht Rifleman) und Wind Master zur Wurfgleichung
(`computer-wurf`). Entschieden mit R4-D7 = A (Nutzer 30.11.2026): Wind Master zu `computer-wurf` (§9.7), Twanger zu
`computer-sicht`; die Twanger-Fälle der Probe bleiben als Beleg dieses Befunds.

### 9.5 Züge und ganze Runden

Alle 10 Züge, 9 Runden und 2 Folgen laufen bis zum Ende (`ok`). Beispiele: `zug` 0 (zwei Lobber, Fall A): `3x8,5` – der erste
Schuss mit Kraft 147, Winkel 75; `zug` 3 (zwei Windless Wit): `4x9,1x33,5`, 5 `Random`-Aufrufe; `zug` 6 (Energie 7): 45 Aufrufe
(Zielwahl und bis zu 41 Versuche). In den Runden erreicht der Lobber Schuss 3 und mehr (Runde 1: drei Lobber, 54 Züge, bis
Schuss 18; Runde 5: gemischt mit Windless Wit und Mr. Stupid, 118 Züge) und setzt +5Eh zurück (Runde 1, 2, 5). `folge` 0/1
spielen Lobber bzw. Lobber und Windless Wit über zwei Spiele mit Einkauf.

### 9.6 Nachbau (Teil 2)

`Core/Computer/Lobber.cs` folgt §9.2; das Schussprotokoll liest er über `ComputerContext.Log` (`ShotLog.Entry`, `RoundPlay` gibt
es an `TurnSession.ShotLog`), +5Eh ist `PlayfieldTank.Field5E`. Was eine Art beim Planen zeichnet, sammelt
`ComputerContext.Drawings` (`ComputerDrawing`: Bild sichern/zurück, `SetColor`, `Circle`, `Line`); `TurnSession` gibt es an
`ITurnView.ComputerDrew`, `ComputerCanvas` spielt es auf Bild und Puffer ab (Graph-Viewport ganzer Schirm mit Clip,
Seitenverhältnis 1 : 1). Tests: `ComputerWurfProbeTests` – alle 45 Lobber-Fälle bitgleich (Befehl, Objekt, Satz samt +5Eh,
`RandSeed`) und jeder Zeichenaufruf samt Bild davor, Bild und Puffer danach pixelgleich.

### 9.7 Wind Master `0129:1B60` (C8)

Teil 3 (Fortsetzung 1, 30.11.2026, Claude Opus 5.5). Nur bei +02h = 0 (sonst gleich `01D0`):

1. `UCC8:0006`, Bild nach `DS:E5BC` sichern, Ziel wie Windless Wit (`Random(N)` + 1 bis lebend, ≠ P, anderes Team).
2. **Zielkreuz zehnmal** (statt zweimal) wie §9.3 Schritt 2, danach **kein** `Move` zurück: das Bild ist nur durch die
   Ellipsen aus dem Puffer wiederhergestellt. Wo `UCC8:017D` ungeclippt außerhalb des Viewports zeichnet, `UCC8:0687` aber
   clippt, bleiben Punkte stehen (Fall 78: Ziele bei y = 190, die unteren Punkte laufen über 16 Bit in die oberen Zeilen;
   Fall 85: Ziel am Rand) – im Original sichtbar bis zum nächsten Neuzeichnen.
3. Bis zu **41 Versuche**, je Versuch Kraft R = 1000 (Real), X = x_Z − x_P, Y = y_Z − y_P, Winkel +05h = `Random(180)`,
   X = Trunc(Real(X) − Cos(a) · 8), Y = Trunc(Real(Y) + Sin(a) · 8) − 1 (keine Richtung im Rohrversatz), RX = Real(X),
   RY = Real(−Y), S = Sin(a), C = Cos(a), W = (Real(Wind `DS:E8A2`) · 0,5) / 5000, g = −0,05:
   - verworfen bei S = 0, C = 0 oder W · S − g · C = 0;
   - sonst t² = (RX · S − RY · C) / (W · S − g · C), verworfen bei t² ≤ 0, sonst R = (RX − W · t²) / (Sqrt(t²) · C);
   - R = R · 50, auf ±32767 begrenzt, Kraft +03h = Trunc(R);
   - Richtung +07h = 1; bei Winkel > 90 Winkel = 180 − Winkel, Richtung −1;
   - verworfen bei Kraft < 0 oder 10 · Energie (16 Bit, mit Vorzeichen verglichen) < Kraft.
4. Waffe wie Windless Wit (11, dann die höchste 1..4 mit Bestand), +02h = 1, `01D0`.

Real48-Konstanten: 1000 `U129:1D3A`, −0,05 `1E18`, 0,5 `1E80`, 5000 `1E8C`, ±32767 `2052`/`2079`. Zufall: Zielwahl plus ein
`Random(180)` je Versuch (Fall 80: Energie 1, 2 + 41 = 43; Fall 86: Ziel 2 genau über dem Spieler, 3 + 41 = 44, Kraft 32767).
Wand ohne Wirkung (Fall 84 gleich Fall 71). Beispiele: Fall 67 (`RandSeed` 12345678h, ohne Wind) Ziel 4, Winkel 29, Kraft 223;
Fall 71 (Wind 50) Winkel 89, Richtung −1, Kraft 520.

**Abbruch der Versuche** (#232, `plan` 88–92, Windless Wit und Wind Master): Kraft genau 10 · Energie passt (Fälle 88/90, Energie 12,
Kraft 120 im ersten Versuch, je 2 `Random`); Kraft knapp darüber wird verworfen (Fälle 89/91, Energie 10, erster Versuch 110,
danach alle 41 Versuche); negative Kraft verwirft der Wind Master (Fall 92: Schütze bei y = 30, Ziel tiefer, erster Versuch
Kraft −129 verworfen, Plan im vierten Versuch).

### 9.8 Nachbau (Teil 3)

`Core/Computer/WindlessWit.cs` folgt §9.3, `WindMaster.cs` §9.7 (Zielwahl, Zielkreuz und Waffe teilen sie über interne Hilfen von
`WindlessWit`); Rechenfolge und Operandenreihenfolge wie im Original (Real48). `ComputerDrawing` kennt dazu `Ellipse`
(`UCC8:017D`, ohne Viewport und Clip) und `CopyEllipse` (`UCC8:0687`, mit Viewport aus dem Puffer); der Viewport des
`ComputerCanvas` ist belegt (§9). Der Wind kommt über `ComputerContext.Wind` (`TurnSession.Wind`, gesetzt von `RoundPlay` aus
`RoundSettings.Wind`). Tests: `ComputerWurfProbeTests` – alle 20 Windless-Wit- und 24 Wind-Master-Fälle bitgleich samt jedem
Zeichenaufruf (Bild davor) und Bild/Puffer danach.

### 9.9 Züge, Runden und Bild (Teil 4)

Alle 14 Züge, 12 Runden und 3 Folgen der Probe laufen bis zum Ende (`ok`). Neu: `zug` 11–13 (zwei bzw. vier Wind Master,
Energie 7), `runde` 9 (zwei Wind Master: der erste Schuss trifft), 10 (sechs Spieler gemischt mit allen drei Arten und
Mr. Stupid, 16 Züge), 11 (vier Lobber mit Herb: die gelenkten Schüsse fliegen zum Ziel +0Ch, das der Lobber über `U129:01A6`
übergibt – #219), `folge` 2 (Wind Master und Windless Wit über zwei Spiele mit Einkauf).

Nachbau: `ComputerWurfRoundProbeTests` vergleicht jeden Zug (Befehle, Objekt, Satz, `RandSeed`, Feld, DAC) und jede Runde und
Folge an allen Messpunkten mit den Prüfungen von `ComputerRoundProbeTests` (dort als `CheckTurn`/`CheckRound`/`CheckBattle`
geöffnet; ein Zug bekommt jetzt Wind und ein leeres Schussprotokoll wie die Probe nach dem Start). Ohne die Zeile
`GuidanceTarget = Target` in `TurnSession` (O9:0D8F) scheitert Runde 11 (#219). Die Twanger-Fälle (`zug` 8–9, `runde` 8)
prüft die Spur `computer-sicht`. Bild: `PlayfieldTurnView.ComputerDrew` spielt die Zeichenbefehle auf dem Schirm ab
(`PlayfieldComputerWurfViewTests`): das Zielkreuz von Windless Wit und Wind Master hinterlässt nichts, am unteren Rand bleiben bei
Wind Master die Punkte wie im Original stehen (§9.7).

### 9.10 Teiler 0 in der Planung (R8-D2, #467)

Stand 24.12.2026 (Fixlauf `teiler-null`, Claude Opus 5.6). Das Original endet bei Teiler 0 mit Laufzeitfehler 200 (`12CE:11CE`). Im
Nachbau ersetzt `Divisor.NonZero` (`Core/Computer/Divisor.cs`, `[APPROX]`) einen Teiler von **genau 0** durch 0,001; jeder andere,
auch sehr kleine, und `Real48` selbst bleiben unverändert. Reguläre Partien erreichen den Fall: Panzer rutschen an Hängen
(`AfterShot`), auch X = 0 kommt vor. Alle Divisionen in `Core/Computer`:

| Stelle | Teiler | Befund |
|---|---|---|
| Windless Wit, v² | Y + Tan(a) · \|X\| | **kann 0 werden:** a = 0 und Y = 0 (Ziel ein Pixel tiefer); a = 45 und Y = −\|X\| (Tan(45) ist genau 1); X = Y = 0 → ersetzt |
| Windless Wit, Steigung | X (Rohrspitze) | **kann 0 werden:** Ziel höchstens 8 Pixel neben dem Schützen → ersetzt |
| Windless Wit, Tan(a) | Cos(a) | nie 0: a = `Random(90)` ≤ 89 |
| Wind Master, Wind | 5000 | Konstante |
| Wind Master, t² | W · Sin − g · Cos | im Original abgesichert (`0129:1EA2–1F1C`), 0 etwa bei Wind −500 und 45° |
| Wind Master, Kraft | Sqrt(t²) · Cos | im Original abgesichert (Cos ≠ 0, t² > 0) |
| Lobber, Steigung | dx der letzten Einschläge | im Original abgesichert (0 → 1) |
| Lobber, Rest; Konstante 0,5 | 32767; 2 | Konstanten |
| Rifleman, Sichtlinie | d = Sqrt(dx² + dy²) | nie 0: Die Schleife läuft nur bei Trunc(d) ≥ 1 |
| Rifleman, Winkel; Wertung | dx; 10 | im Original abgesichert (0 → 1); Konstante |
| Twanger, Steigung | x_Z − x | **kann 0 werden:** Ziel in derselben Spalte → ersetzt |
| Twanger, w | Sin(t) / Cos(t) | **kann 0 werden:** Steigung 0, also y + y_Z = 56 → ersetzt |
| Twanger, Tan(t) | Cos(t) | nie 0: t = ArcTan(Steigung) < π/2, auch mit ersetztem Teiler (Test über alle 16-Bit-Zähler) |
| Twanger, Sichtlinie | d | nie 0 wie Rifleman |
| Mr. Stupid, `01D0` | 2 | Konstanten |
| Lob & Shoot, Einkauf | – | keine eigene Division (Helfer: Rifleman, Lobber) |

**Folgewerte bei Windless Wit:** Mit dem Nenner 0,001 ist die Kraft rund 354 · |X| / Cos(a), immer unter 2³¹ (kein Fehler 205 oder
207), aber oft über 16 Bit; das niedrige Wort wäre negativ oder schiene zu passen. Im Ersatzfall wird die Kraft deshalb wie beim Wind
Master (`0129:2052`) auf 32767 begrenzt statt gekürzt: Sie liegt über 10 · Energie, der Versuch gilt als unpassend, der nächste
folgt. Nur bei |X| von wenigen Pixeln passt die ungekürzte Kraft wirklich; dann gilt der Versuch. Ist es der
**41. Versuch**, kürzt `01D0` auf 10 · Energie: voller Schuss mit dem Winkel dieses Versuchs, wie im Original bei jedem anderen
41. Versuch mit zu großer Kraft. Bei X = 0 ist die Kraft 0: Ein Ziel darunter oder auf gleicher Höhe passt (das Geschoss fällt auf
es), ein Ziel darüber ist „zu flach“; als 41. Versuch bleibt es ein Schuss mit Kraft 0.

**Folgewerte bei Twanger:** Gleiche Spalte ergibt 89° und w ≈ 0, Steigung 0 ergibt Winkel 0; w behält wie bei jeder flachen Linie das
niedrige Wort und betrifft nur die Sichtlinie. Die Kraft kommt aus `Random` und hängt nicht am Teiler.

Tests: `ZeroDivisorTests` (Ersatzfälle, dazu 23500 Planungen bitgleich zum Stand davor), `ComputerRandomBattlesTests`.

### 9.11 Waffenwahl ohne brauchbares Ergebnis (R9-D7, #484)

Stand 28.12.2026 (`p3-runde-9`, Claude Opus 5.6). In zwei Fällen endet die Waffenwahl des Originals nicht; der Nachbau nimmt dort eine
Waffe, die der Computer noch hat (`[APPROX]`). Dass das Original hängt, folgt aus dem Code und ist nicht in DOSBox nachgestellt.

| Stelle | Original | Nachbau |
|---|---|---|
| `01D0`, Abwärtssuche | nimmt auch einen Laser mit 1 bis 100; der Zug lehnt ihn ab (`O7:0EF7`, erst ab 101) und schaltet endlos weiter | überspringt ihn, außer er ist schon die gewählte Waffe (Probe `befehl`, Fall 28) |
| Lobber, `0DD9`: 4 → 3 → 2 → 1 → 11 → 0 | sucht bei 0 endlos weiter, auch wenn noch 2 bis 4 da sind | danach einmal 12, 11, …, 2 (Laser erst ab 101) |

Betroffen sind Rifleman und Twanger (nur sie kaufen Laser) sowie Lobber und Lob & Shoot, wenn 0, 1 und 11 aufgebraucht sind. Hat ein
Computer nur noch Waffen aus 13 bis 17, die er nicht kauft, bleibt es bei der Ausnahme (A087, A089). Sonst ändert sich nichts:
Proben gleich, `ComputerRandomBattlesTests.Play(0..2999)` vor und nach der Änderung bitgleich. Tests: `ComputerWeaponChoiceTests`.

## 10. Rifleman, Lob & Shoot, Twanger, Wind Master (Spur `computer-sicht`)

Spur `computer-sicht`, Runde 4, Welle 2, Teil 1 (Stand 30.11.2026, Claude Opus 5.5). Probe
`tools/reverse-engineering/computer_sicht.py`: importiert `computer.py` (unverändert) und hängt sich mit eigenen Haltepunkten in
dessen ganze Runden (`run_battle`). Ausgabe nur nach `analyse/computer/` (`sicht.tsv`, `sicht_plans.tsv`, `sicht.json`).

| Aufruf | Ergebnis |
|---|---|
| `python3 -I tools/reverse-engineering/computer_sicht.py befunde` | SHA-256 von `0129:0E9C–1466` (Rifleman), `1466–1612` (Lob & Shoot), `1B12–2192` (Wind Master), `2192–2F4D` (Twanger); 4/4 ok |
| `… runde [--only I …] [--jobs N]` | ganze Runden (27 Fälle, Liste `RUNDEN`), Prüfpunkte wie `computer.py runde`; dazu je Planung (Zielmethode mit +02h = 0): Spieler, `RandSeed` davor und nach dem ersten `01D0`, Objekt (2Ah Byte), Befehl, Hilfsobjekte und jedes Zurückkopieren des Bilds aus dem Puffer `DS:E5BC` (Zahl und SHA-256 der Pixel, die sich vom Puffer unterscheiden: Adresse als Wort, Farbe) |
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

Nachbau (Teil 5, `Core/Computer/LobAndShoot.cs`): Hilfsobjekt nach der Wand, `Intelligence.PlanThrough` (Kopie, Zielmethode mit
eigenem `01D0`, Rückkopie; auch vom Twanger ohne Wand genutzt), dann `01D0` des eigenen Objekts. `ComputerSichtProbeTests` vergleicht
die Runden 9–12 an allen Prüfpunkten und je Planung Objekt, Werte, Pixel jeder Rückkopie und den verworfenen Befehl des
Hilfsobjekts (`helpercmd`); die Kreise und Kreuze des Lobbers als Hilfsobjekt laufen über `ComputerContext.Drawings` wie beim Lobber
selbst (§9.9) und werden im Test je Rückkopie gegen die Probe gezählt und gehasht. Die Wörter +16h.. nach der Planung zeigt die
Probe gleich den Werten des Hilfsobjekts Rifleman bzw. 0 beim Lobber (Mechanik nicht verfolgt, kein Leser bekannt).
`DS:47AE`/`47B4` liest der Nachbau des Lobbers (§9.2) nicht; die Runden 9–11 sind trotzdem bitgleich. Mit Teil 5 laufen alle 25 Runden der Probe, auch
die Wind-Master-Runden 16 und 17 (Planungen dort prüft `ComputerWurfProbeTests`).

### 10.3 Ganze Runden

20 Fälle: Rifleman (0–8, 18, 19: Wand 0–3, 2–6 Spieler, Waffen 2..4, Laser, Teams, Mensch gegen Rifleman), Lob & Shoot (9–11),
gemischt mit Mr. Stupid (12), `2200` (13–15), `1B60` (16, 17). Die Waffen 1–5 kommen alle vor (Runden 6, 18, 19). Twanger
(Teil 3): 20–24 (Wand 3, Waffen 2..4, Laser, drei Teams, gemischt). Wand 4 (Warp, #238): 25 drei Rifleman, 26 drei Lob & Shoot
(Startwert und Feld wie Runde 11); Warp zählt für die Computer nicht als Wand (Mengen `0129:0EEA`/`14B4`/`21E0` = {1, 2, 3}):
der Rifleman plant ohne Wand, Lob & Shoot mit dem Hilfsobjekt Lobber; beide Runden bitgleich (Mutation „Warp als Wand“ rot).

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

### 10.7 Zwei Zeichenwege im Bild (#236, begründet geschlossen)

Stand 30.11.2026 (Spur `p3-runde-4a`, Claude Opus 5.5). Was die Computer beim Planen zeichnen, kommt auf zwei Wegen ins Bild:

- **Weg A** (Lobber, Windless Wit, Wind Master; §9.6/§9.8): Zeichenbefehle in `ComputerContext.Drawings`, `TurnSession` reicht sie
  an `ITurnView.ComputerDrew`, `PlayfieldTurnView` spielt Zeichnen und Rückkopie in einem Update ab – im Bild nie sichtbar
  (`[APPROX]` dort); nur die Reste des Wind Master bleiben (§9.7). Test über den ganzen Weg: `PlayfieldComputerWurfViewTests` (#233).
- **Weg B** (Rifleman, Twanger, Lob & Shoot mit Wand 1–3; §10.1/§10.6): Pixel der Sichtlinien in `ISightLines.Drawings`,
  `PlayfieldRoundScreen` fragt sie über den Zähler `Plans` ab und zeigt jede Zeichnung **ein Bild lang**
  (`PlayfieldComputerSicht`, `[APPROX]`); `PlayfieldTurnScreen` hat den Helfer nicht.

Im Original sind beide dasselbe: Zeichnen in A000h während der Planung, Rückkopie aus `DS:E5BC` am Ende; sichtbar sind die
Zeichnungen nur für die Rechenzeit der Planung, ohne `Delay` (§10.1). Ein gemeinsamer Weg (etwa die Pixel je Rückkopie als
`ComputerDrawing` über `ITurnView`) müsste eine gemeinsame Anzeigedauer festlegen; die ist nicht belegt, beide heutigen Dauern
(kein Bild bzw. ein Bild) sind schon `[APPROX]`, eine dritte wäre ein neues. Deshalb nach Plan (`arbeitspakete.md`, Spur
`p3-runde-4a`) nur dokumentiert, nicht umgebaut; #236 bleibt offen. Zu entscheiden mit einer späteren Runde: Anzeigedauer der
Computerzeichnungen (Weg A sichtbar machen, Weg B verkürzen oder beide gleich) und ob `PlayfieldTurnScreen` den Helfer bekommt.

**Nachprüfung nach R4-B3** (11.12.2026, Spur `p3-runde-4b`, Claude Opus 5.5): R4-B3 legt beide Wege auf denselben Speicher
(`Playfield.Screen` = A000h): Weg A spielt die Befehle dort ab und stellt in demselben Update wieder her, Weg B legt die Pixel für ein
Bild darüber und stellt vor dem nächsten Schritt von Core wieder her (`PlayfieldRoundScreen.Update`, Tests #283). Der Unterschied
im Speicher ist damit weg; offen bleibt nur die **Anzeigedauer**. Ein Umbau auf einen Weg ginge nur mit einer gemeinsamen Dauer:
Weg A mit „ein Bild je Rückkopie“ zeigte Lobber, Windless Wit (eine Rückkopie je `CopyEllipse`, also viele Bilder je Planung) und
Wind Master erstmals sichtbar und verlängerte ihre Züge um diese Bilder; Weg B ohne Bild nähme die Sichtlinien aus `computer-sicht`
zurück. Beides ist durch nichts im Original belegt (die Dauer ist die Rechenzeit der Planung) und wäre eine neue `[APPROX]`-Annahme;
ein Umbau nur der Schnittstelle (beide Datenformen über `ITurnView`, Dauer je Weg wie bisher) beseitigte den Befund – Lob & Shoot
mit und ohne Wand verschieden sichtbar – nicht. Deshalb nach Plan (`arbeitspakete.md`, Spur `p3-runde-4b`: „sonst begründet
schließen“) **ohne Umbau geschlossen**. Wird die Anzeigedauer später entschieden (Weg A sichtbar, Weg B ohne Bild oder eine belegte
Dauer), ist das ein neues Paket; dabei auch `PlayfieldTurnScreen` (nur in Tests benutzt, im Spiel läuft jede Runde über
`PlayfieldRoundScreen`).
