# Review: marker-abschluss Teil 4 – Schlusslauf der Abdeckung (PR #361)

- **Reviewer:** Claude Code (Claude Opus 5.5), geplanter Lauf „Bomb R6 marker-abschluss Teil 4 – Erstreview“, ohne
  Implementierungskontext
- **Geprüft:** Base `a96fe0bb10190e555e23de08e96e1e9473246de0`, Head `2f0e6b6ddb8faa352a3825c3ad3d1ca40a5be2bc`
  (Checkout: `git rev-parse HEAD` = Head, `git status --porcelain` leer); Originaldaten, Bilder und Ton per `fetch-reference.sh`

## 1. Merge-Empfehlung

**Ja** für Head `2f0e6b6`. Abdeckung auf dem Head nachgerechnet: rot 0, Summen wie im PR, zweimal bytegleich, `farben.csv`
gleich der abgelegten. Alle 44 roten Funktionen von `f1b025a` sind zugeordnet; jede graue Funktion (272) hat einen Grund,
`belege.py befunde` 58/58. M-2 belegt: Selbsttest 6/9 → 9/9, einzige Farbfolge Crt.Delay/Crt.NoSound grau → grün, gegen die
Bytes richtig. `src/**` unverändert, in `tests/**` nur Kommentar. Nur zwei P3-Hinweise, kein Merge-Hindernis.

## 2. Befunde

### T4-1 (P3, Hinweis): A056 entfällt ohne Vermerk in der Klassenliste

- **Stelle:** [`restliste-v1-klassen.csv` Z. 57](https://github.com/kaaasi/bomb-redone/blob/2f0e6b6ddb8faa352a3825c3ad3d1ca40a5be2bc/docs/analyse/restliste-v1-klassen.csv#L57);
  PR-Text und README nennen nur „A131/A132 entfallen“.
- **Beleg:** `python3 tools/reverse-engineering/markerliste.py` (Rückgabe 0) meldet „A056: Klasse ohne Marker (entfallen)“ neben
  A131/A132; Zählung 14 → 17 entfallene IDs. Der Marker wurde in `abgleich-s8` (#351, `acca4b6`) durch `[ORIGINAL]` ersetzt
  (`PlayerSelectTeamScreen.cs:131`). A131/A132 haben in der CSV den Vermerk „erledigt (abgleich-s8 …)“, A056 nicht.
- **Folge:** keine Farbänderung (Klasse K ohne Marker wird nicht gezählt). Vorschlag: Vermerk „erledigt (abgleich-s8, 15.12.2026):
  Rohr nach Real48 als `[ORIGINAL]`“ ergänzen, gesammelt mit dem nächsten Lauf der Runde.

### T4-2 (P3, Hinweis): Teamwertung nennt Schlussblende „fehlt“ ohne Marker im Quelltext

- **Stelle:** [`wertung-einkauf.md` Z. 140](https://github.com/kaaasi/bomb-redone/blob/2f0e6b6ddb8faa352a3825c3ad3d1ca40a5be2bc/docs/anforderungen/wertung-einkauf.md#L140)
  (§7): „Die Schlussblende (`O3:7472–74B6`, `UCC8:0687` …) fehlt“.
- **Beleg:** `grep -rn "7472" src` → kein Treffer; `O3:6696` ist in `farben.csv` grün (umgesetzt). Die Abweichung ist damit nur
  in der Anforderungsdoku, nicht als `[APPROX]` im Code markiert, und die Karte zeigt sie nicht. Vom PR selbst als Hinweis
  genannt, außerhalb von M-1 und der Spurdateien. Für die Abschlussprüfung: Marker (K, wie A135) an der Teamwertung setzen oder
  Satz berichtigen.

### Geprüft ohne Befund

- **(1) Verbleib der 44 roten Funktionen:** Vergleich `farben.csv` Base ↔ Head: 52 Farbwechsel = rot → grün 20, rot → grau 23,
  rot → gelb 1 (`0CC8:011A`, A135 K), grau → grün 6, grau → blau 1, gelb → grün 1 – genau die Zahlen im README. Alle 23 neu
  grauen Funktionen und alle übrigen grauen haben einen Grund (`grund` leer: 0 von 272); `GREY_FUNC` passt zu §10
  (`belege.py befunde`: 58 von 58). Gruppentabelle im README ordnet jede Gruppe R6-D1 = A, R6-D2 = B bzw. R6-B1 = C zu.
- **M-2-Folge:** Lauf mit alter Regex (temporäre Kopie, nur `SEGREF` zurückgesetzt) gegen den Head: Unterschied nur
  `11F8:029C` und `11F8:02F4` (`dokumentiert`/grau → `umgesetzt`/grün), keine Klasse, kein Rot, kein Blau geändert; 32 neue
  Treffer in `src/`/`tests/` (30 Zeilen) – wie im PR. Bytes `BOMB.EXE 0x13914`: `e4 61 24 fc e6 61 cb` (in al,61h; and al,FCh;
  out 61h,al; retf) = NoSound; `0x138BC` (35 Byte) endet mit `ca 02 00` (retf 2, ein Wortargument) = Delay(ms). Umsetzung
  `SoundCommandKind.NoSound`/`Delay` in `SoundCommand.cs` Z. 13–17, genutzt in 7 Stellen in `src/`. Grün ist richtig.
- **(2) Nur Kommentare:** `git diff --stat a96fe0b 2f0e6b6 -- src` leer; `tests/**` nur `MenuScreenOriginalTests.cs` Z. 12 →
  Z. 12–14, nur `///`-Zeilen. R-1-Aussage stimmt: `MenuScreensS8Tests` vergleicht das Hauptmenü mit s8_28/66/86/87,
  `LoadDialogPictureTests`/`SoundOptionsPictureTests` mit Menü dahinter, `PlayfieldRotationPictureTests` nutzt `MenuScreen` nur
  für Konstanten (Z. 59–74). M-1: ein Satz in §4, A135 steht als `Core/Battle/BattleSequence.cs:271` in der Restliste.
- **(3) A138–A140:** in `restliste-v1-klassen.csv` je K, Wortlaut der Marker (`GameFlow.cs:97`, `KeyHelpQuitScreen.cs:33`,
  `PlayerSelectScreen.cs:214`) trägt K (ohne Spielwirkung bzw. Endbild gleich s8_30). `markerliste.py` Rückgabe 0, generierte
  Tabelle gleich `restliste-v1.md`. Rot ist 0, daher nennt der Plan keine Adresse einer roten Funktion.
- **Selbsttest-Mutation:** Lookahead auf `(?![\w])` (ohne Ausschluss „:Hex“) → `dump 1234:5678:9ABC` rot (8/9); der Test fängt
  das zu weite Muster.

## 3. Ausgeführte Prüfungen

| Befehl | Ergebnis |
|---|---|
| `python3 tools/reverse-engineering/funktionskarte.py --selbsttest` (Head) | 9 von 9 |
| dasselbe mit `SEGREF` der Base (temporäre Kopie) | 6 von 9 (die drei „:“-Fälle rot) |
| `abdeckung_grafik.py gamedata --out <tmp>/abd{1,2} --sample 10` (zweimal, Head) | grün 147.778 (223), gelb 922 (3), blau 29.533 (16), grau 26.422 (272), rot 0 (0); Probe Bytes/Anzahl True; beide Läufe `cmp`-gleich; `farben.csv` = abgelegte Datei; `abdeckung.html` nur „Stand 2f0e6b6“ statt „a96fe0b“ (`--stand`) |
| `abdeckung_grafik.py gamedata --textprobe` (Seite, CSV, README, Restliste, Klassen, `funktionskarte.py`) | 0 Treffer ohne Begründung |
| `belege.py befunde` | 58 von 58 |
| `markerliste.py` | Rückgabe 0 |
| `.github/scripts/originalschutz_pruefen.py` | keine Originaldateien |
| CI auf Head (`check-runs`) | `build` success |

`tools/pruefen.sh` (alle drei Läufe, Erstreview), Commit `2f0e6b6`, SDK 10.0.402:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3337 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2784 | 0 | 242 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2784 | 553 | 0 |

**Akzeptierte `[APPROX]`:** keine neuen im Quelltext; A138–A140 (K) wie klassifiziert.
**Annahmen:** Die Gruppenzuordnung im README (welche Gruppe welcher Entscheidung) ist gegen die Farbwechsel und `belege.py`
geprüft, nicht gegen jede einzelne Entscheidungsnotiz in `docs/entscheidungen.md`. Dateigrenze `funktionskarte.py`: durch
Issue #355 („ggf. Erkennung erweitern mit Test“) gedeckt.
