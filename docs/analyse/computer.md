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
- Die Beschreibungen C8 (Twanger) und C9 (Wind Master) in runde.md §6.5 wurden mit den vertauschten Adressen erstellt; ob sie
  der richtigen Zielmethode (`2200` bzw. `1B60`) folgen, prüft Welle 2.
