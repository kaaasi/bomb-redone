# Erstreview Spur `marker-abschluss` Teile 1–3 (PR #350)

- **Reviewer:** Claude Code (Opus 5.5), geplanter Lauf „Bomb R6 marker-abschluss – Erstreview“, ohne Implementierungskontext
- **Base:** `45c3bde62963e35784c452d73e7d210b2602f328` (`main`) · **Head:** `279939c2225985e596299327c5d1c4293a7b6e23`
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; Originaldaten, Bilder und Ton aus
  `kaaasi/bomb-referenz` (Prüfsummen stimmen)

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Kein Befund P0–P2. Die vier Prüfpunkte halten:

1. **Rot 0:** Alle 37 auf Base roten Funktionen sind zum Head zugeordnet – 23 grau (genau `GREY_FUNC`, je Beleg P1–P9), 12 grün,
   1 gelb (A135, K), 1 blau (A130, E). Keine andere Funktion wechselt die Farbe; grau steigt von 251 auf 274 (+23). Fünf grüne
   Fundstellen im Disassembly nachgeprüft (§3), alle zutreffend.
2. **Nur Kommentare in `src/**`:** Diff ohne Kommentarzeilen leer; deterministischer Release-Build von `BombRedone.Desktop` auf
   Base und Head **bytegleich** (alle fünf DLLs, Prüfsummen identisch mit denen im PR).
3. **R6-D2 = B / R6-B1 = C:** `re-grundlagen.md` §10 belegt jede graue Funktion einzeln, `belege.py befunde` 58/58 und prüft den
   Gleichlauf mit `GREY_FUNC`; die Startabfrage `DEBUG` (`0431:0241`) ist grau mit Beleg „nur mit `DEBUG`, Entwicklerfunktion“
   (P4), nicht nachgebaut.
4. **Originaltexte/Dateigrenzen:** Textprobe ohne neue Treffer (§3); alle 21 Dateien in den Dateigrenzen der Spur bzw. eigener
   Statusabschnitt in `docs/arbeitspakete.md`.

**Erwartet offen (bestätigt):** Teil 4 (Schlusslauf) – `abgleich-s8` (#351) und `p3-runde-6` (Plan #352) sind nicht gemergt;
`docs/analyse/abdeckung-grafik/*` ist unverändert (zeigt noch die 37 roten Funktionen des Base-Stands), das ist Teil 4.

## 2. Befunde

### M-1 (P3, Hinweis): veralteter Satz außerhalb der Spur

`docs/anforderungen/wertung-einkauf.md` §4 nennt die Schlussblende nach dem letzten Einkauf weiter „fehlt“; jetzt steht sie als
A135 (K) im Code. Datei der Spur `statistik`, im PR bereits als Hinweis genannt – Leitstelle beim Rundenende bzw. Teil 4 nachziehen.
Kein Merge-Hindernis.

### M-2 (P3, Hinweis): Erkennung `SSSS:XXXX:` in `funktionskarte.py`

Wie im PR beschrieben, erkennt `funktionskarte.py` eine Adresse direkt vor „:“ nicht; die Spur hat nur den Kommentar in
`PaletteRotation.cs` umgestellt. Weitere solche Fundstellen würden im Schlusslauf (Teil 4) als rot oder zu schwach auffallen –
dort prüfen. Kein Beleg für einen aktuellen Fehlgriff (Probelauf rot 0).

## 3. Ausgeführte Prüfungen

**Gegenbeispiele / Werkzeuge**

- `python3 -I tools/reverse-engineering/belege.py befunde --gamedata gamedata` → `Belege: 58 von 58 bestätigt`, Rückgabe 0.
  Gegenprobe in temporärer Kopie: Eintrag `O2:05D8` aus `GREY_FUNC` gelöscht → `FAIL – Liste GREY_FUNC … passt zu FUNCS`,
  57/58; eine Prüfsumme (`0129:00B7`) verändert → `FAIL P1 Prüfsumme`, Rückgabe 1.
- `bombre.py befunde` → 40 von 40; `markerliste.py` Rückgabe 0, `markerliste.py --write` erzeugt keinen Diff.
- Abdeckung zweimal: `abdeckung_grafik.py gamedata --out <tmp>/head{1,2} --repo .` → `abdeckung.html` (`d78d819f…`) und
  `farben.csv` (`df33e6ad…`) beider Läufe bytegleich, Konsolenausgabe gleich. Summen Head: grün 147.736 (221), gelb 922 (3),
  blau 29.533 (16), grau 26.464 (274), rot 0 (0); Base: rot 2.630 (37); `Probe: Bytes True Anzahl True`.
- Textprobe (`--textprobe`): Ergebnisdateien `head1/` und `belege.py`/`abdeckung_grafik.py` ohne unbegründeten Treffer;
  `re-grundlagen.md`, `restliste-v1*`, `arbeitspakete.md` und die 15 geänderten `src`-Dateien ergeben auf Base und Head dieselben
  Treffer (re-grundlagen: dieselben Bildschirmnamen, §10 ohne neue; `src`: 40 = 40, Liste identisch).

**Unabhängige Nachprüfung im Disassembly** (eigenes `ndisasm`-Skript, Dateioffset `0x16A0 + Seg·16 + Ofs`, Suche nach
`9A ofs seg` in EXE und OVR und `E8 rel16` im Segment)

| Klasse | Funktion | Befund |
|---|---|---|
| Plattform (P7) | `0CC8:0000` | `mov ax,13h; int 10h; retf`; ein Fernaufruf, `0000:0415` (Hauptprogramm, Einsprung CS:IP = 0000:00FA) |
| Plattform (P5) | `0C48:0179` | `GetIntVec(9, DS:472C)`, dann `SetIntVec(9, 0C48:0000)` bzw. `(9, 0C48:008F)` je `DS:4738`; ein Fernaufruf, `0000:0343` |
| Ohne Aufrufer (P8) | `0CC8:0CC2` | kein direkter Aufruf; wartet an 3DAh, `out 3C8h`, `rep outsb` an 3C9h; `0DCF` lädt `mov ax,0CC2h` → `[E8F2]` |
| Ohne Aufrufer (P8) | `0CC8:0D59` | kein direkter Aufruf; `ax=1010h; int 10h`; `0DCF` lädt `mov ax,0D59h` → `[E8F6]`; indirekte Aufrufe `call far [E8F2]`/`[E8F6]` vorhanden (EXE 1/4, OVR 10/82) |
| DEBUG (P4) | `0431:0241` | genau acht Fernaufrufe, alle im Hauptprogramm (`0000:01B5`…`045B`), z. B. `0000:01A0 cmp [E8C0],0; jz` davor |
| DEBUG (P4) | `DS:E8C0` | Schreiber: `0000:0168 mov byte [E8C0],0` (EXE) und `mov byte [E8C0],1` nur in BOMB.OVR (0x7731) |

**Stichproben grün** (vorher rot, Fundstelle gegen Disassembly): `0129:1612` Konstruktor (`12CE:04F5`, Menge 20h Byte kopiert,
`0129:0000`, `0129:01BF`, `[es:di] := 5`) = `WindlessWit`; `0C02:044B` setzt `DS:4766 := 0` = `KeyHelpKeyScreen.Enabled`;
`0CC8:0025` `(DX:AX)·CX`, untere 32 Bit = `VgaDraw`-Kommentar; `0E11:005A` blau über A130 (E): `int 33h` AX = 2 (Mauszeiger
ausblenden), passt zur Begründung „Mauszeiger ohne Gegenstück“. A135 (gelb) ist ein ehrliches `[APPROX]`, keine Fundstelle.

**Bytegleicher Build:** je Worktree `dotnet build src/BombRedone.Desktop -c Release -p:DebugType=none -p:Deterministic=true
-p:PathMap=<wt>=/src -p:IncludeSourceRevisionInInformationalVersion=false` → `BombRedone.{Audio,Core,Formats,UI}.dll` und
`BombRedone.dll` auf Base und Head gleich (`c0262dff…`, `3ce1d0df…`, `266b1aa4…`, `0d9a6119…`, `017a3368…`).
`git diff -U0 45c3bde 279939c -- src | grep '^[+-]' | grep -v '^+++\|^---' | grep -v '^[+-]\s*//'` → 0 Zeilen.

**`tools/pruefen.sh` (alle drei Läufe, Head `279939c`):**

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3177 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2695 | 0 | 205 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2695 | 482 | 0 |

Ergebnis: bestanden. (Ein erster Lauf ohne die Referenzbilder ergab 153 Fehler in `BombRedone.UI.Tests` – fehlende Bilder der
Umgebung, nach `fetch-reference.sh bilder`/`ton` grün; kein Befund.)

**Akzeptierte `[APPROX]`:** A135 (K, Schlussblende nicht animiert, Endbild gleich); A136 (E, Nachfolger A122 ohne „kein Ton“);
A137 (K, Zug-Bildschirm nur für Tests, Nachfolger A063); Klassen A128–A134 plausibel. Grau nach R6-D2 = B auch für die Option
`X-` (P5, im Remake ohne Wirkung) – Entscheidung des Nutzers, so umgesetzt.

**Annahmen (nicht geprüft):** Inhalt der Prüfsummen in `belege.py` nur über die Gegenprobe (Änderung wird rot), nicht über eigene
Hashes; Zuordnung von BOMB.OVR 0x7731 zu O2 nach `belege.py`, nicht eigenständig aus der Overlay-Tabelle.
