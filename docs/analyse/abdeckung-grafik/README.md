# Abdeckungsüberblick `BOMB.EXE` / `BOMB.OVR`

Erstellt nach [docs/vorlagen/abdeckung-grafik.md](../../vorlagen/abdeckung-grafik.md) (übernommen aus
`kaaasi/eishockey-manager-redone`). Erststand 26.11.2026 (Leitstelle, `main` `af4ad17`, Draft-PR #183); neu erzeugt in Runde 5,
Spur `abdeckung` (Claude Opus 5.5), Teile 1–3 auf `main` `b8628b2` (11.12.2026, nach Merge der Spur `ton`). **Stand:** `main`
`a96fe0b` (15.12.2026, Rundenende Runde 6: nach Merge von `marker-abschluss` Teile 1–3 #350, `p3-runde-6` #356 und
`abgleich-s8` #351; Schlusslauf `marker-abschluss` Teil 4, PR #361) – Grundlage für die Abschlussprüfung der originalgetreuen
Fassung. Vorheriger Stand: `f1b025a` (13.12.2026, Schlusslauf Runde 5, PR #332).

- [abdeckung.html](abdeckung.html) – selbständige Seite (Legende, Gesamtbalken, Karte je Bereich mit Filter, Tabellen).
- [farben.csv](farben.csv) – je Funktion Dateioffset, Adresse, Bereich, Größe, Status, Farbe, Klassen, Grund, Fundstellen.
- Erzeugt mit `python3 tools/reverse-engineering/abdeckung_grafik.py ~/referenz/original/gamedata --out docs/analyse/abdeckung-grafik
  --stand origin/main` (nutzt `funktionskarte.py` und `markerliste.py`); Klassen aus
  [../restliste-v1-klassen.csv](../restliste-v1-klassen.csv), Restliste [../restliste-v1.md](../restliste-v1.md).
- **Keine Texte aus dem Original** (`AGENTS.md` §2.1, Review `docs/reviews/2026-12-11-plan-abdeckung.md` P1): Seite, CSV und
  Bericht nennen nur Adressen, Größen, Aufrufer und Fundstellen im Remake; Funktionen sind mit eigenen Worten beschrieben.

## Ergebnis

514 Funktionen und Datenblöcke, 204.655 Byte.

| Farbe | Bytes | Anteil | Funktionen | 13.12.2026 (`f1b025a`) | 26.11.2026 (`af4ad17`) |
|---|---:|---:|---:|---:|---:|
| grün | 147.778 | 72,2 % | 223 | 138.309 (196) | 69,8 % |
| gelb | 922 | 0,5 % | 3 | 973 (3) | 0,5 % |
| blau | 29.533 | 14,4 % | 16 | 29.520 (15) | 2,8 % |
| grau | 26.422 | 12,9 % | 272 | 25.539 (256) | 12,5 % |
| rot | 0 | 0,0 % | 0 | 10.314 (44) | 14,3 % |

**Abdeckungsprobe der Leitstelle (16.12.2026, nach Fixlauf #378 und `abgleich-s10` #381, `079ba2a`+):** rot 0; grün 144.421, blau
32.890 Byte; neue Marker A142–A148 im Fixlauf klassifiziert, A119 entfallen, `markerliste.py` 0 unklassifiziert. `O2:6611` (5659 Byte)
bleibt blau: die Funktion wertet zuerst `BOMB.CFG` aus (umgesetzt, A029) und danach die Befehlszeile; den Teil Befehlszeile
(`NEW`, `SKIP`, `PT`/`PV`, `SHOWMEM` u. a.) übernimmt das Remake nach **R6-D6 = C** bewusst nicht (`docs/entscheidungen.md`). Die
Karte färbt je Funktion; „blau“ heißt hier nicht „vollständig umgesetzt“.

**Abdeckungsprobe der Leitstelle (16.12.2026, nach `abgleich-s9` #369, `556a5bc`):** Summen unverändert, rot 0; neuer Marker
A141 (Wischen nach Exit, K wie A134) klassifiziert, sonst nur Fundstellen verschoben. Toter Marker A119 (P3-2 aus Review #370) bleibt
bis zum Fixlauf der Abschlussprüfung.

**Schlusslauf Runde 6 (15.12.2026, `marker-abschluss` Teil 4):** **kein Rot mehr.** Gegenüber `f1b025a` wechselten 52
Funktionen die Farbe: rot → grün 20 (8.348 Byte; Statistik und Dialog Add aus `statistik` #340, Tastenübersicht und
Meldungen aus `tastenhilfe` #341, Fundstellen aus `marker-abschluss` #350), rot → grau 23 (1.867 Byte; Liste `GREY_FUNC`,
Beleg je Funktion in `re-grundlagen.md` §10), rot → gelb 1 (99 Byte; Schlussblende des Einkaufs, A135 K), grau → grün 6
(971 Byte; Fundstellen im Quelltext, darunter die zwei Crt-Routinen aus M-2 unten), grau → blau 1 (13 Byte; A130 E an der
Maus `0E11`), gelb → grün 1 (150 Byte). Neue Marker aus `abgleich-s8` #351 (A138, A139, A140; Nachfolger von A131/A132 bzw.
neu) und `p3-runde-6` #356 (keiner) sind klassifiziert (K, `restliste-v1-klassen.csv`); sie liegen in Funktionen, die
schon grün sind, und färben nichts um.

**M-2 (Issue #355, Review `docs/reviews/2026-12-14-marker-abschluss.md`):** `funktionskarte.py` erkannte eine Adresse direkt
vor einem Doppelpunkt (`SSSS:XXXX:`, z. B. „U431:0D6B: colour 15“) nicht; `SEGREF` schließt jetzt nur noch einen Doppelpunkt
mit folgender Hexziffer aus (dritter Teil, wie `BARE`). Probe: `funktionskarte.py --selbsttest` (9 Fälle ohne Originaldaten,
vor der Änderung 3 rot). Auswirkung: 32 Fundstellen in `src/` und `tests/` kommen neu dazu; nur zwei Funktionen ändern die
Farbe, beide **grau → grün**: `11F8:029C` (Crt.Delay, 35 Byte) und `11F8:02F4` (Crt.NoSound, 7 Byte: Lautsprecherbits in Port 61h löschen),
umgesetzt als `SoundCommandKind.Delay`/`NoSound` wie schon `11F8:02C7` (Crt.Sound, grün). Keine Fundstelle war dadurch rot
oder zu schwach; die übrigen neuen Treffer liegen in Funktionen, die schon grün, blau oder grau sind.

**Schlusslauf (13.12.2026):** Farben, Bytes und Funktionen sind gegenüber `b8628b2` unverändert (jede Funktion behält Farbe und
Größe). `abgleich-s7` hat keine Marker geändert, `p3-runde-5` Teil 2 (#328) hat A107–A110 von `Desktop/DesktopGame.cs` nach
`Desktop/GameFlow.cs` verschoben (gleicher Wortlaut, gleiche ID); in `farben.csv` ändern sich daher nur Fundstellen: Zeilennummern
und neue Fundstellen aus `abgleich-s7`/#328 (7 Funktionen, u. a. `docs/analyse/bildvergleich-s7.md`, `Desktop/GameFlow.cs`), keine
Farbänderung. **Funktionskarte nach #327:** #327 hat `bombre.far_calls` korrigiert (Treffer dürfen sich überlappen; mehr
Aufrufe: `Random(n)` 141 statt 140, `11DC` 248 statt 238, `Sound` 108 statt 105). `funktionskarte.py` nutzt `far_calls` nicht,
sondern erkennt Fernaufrufe im Listing von `ndisasm` (Befehle `9A`); dort waren die Aufrufe schon vorher vollständig (gezählt
141 / 248 / 108, 5.365 Fernaufrufe gesamt). Probe: `abdeckung_grafik.py` mit dem `bombre.py` von `01826dc` (vor #327) ergibt
dieselben Bytes für `abdeckung.html`, `farben.csv` und dieselbe Ausgabe – **keine Auswirkung auf Karte, Aufrufer und Farben**.

Rot ging von 29.358 auf 10.314 Byte zurück (Computergegner `0129` und Speichern/Laden in O3 aus Runde 4). Blau wuchs, weil
Runde 4 bewusste Abweichungen markiert hat (Entscheidungen R4-D5, R4-B4; abgefangene Endlosschleifen und Nullzeiger des
Originals, Takt aus der Maschine); blau hat Vorrang vor grün, daher sank grün etwas.

**Einschränkung:** Die Overlays haben wenige, sehr große Prozeduren (z. B. O4: 5 Funktionen auf 20 KB). Schon eine
`[ORIGINAL]`-Fundstelle färbt die ganze Prozedur grün; der Grünanteil der Overlays ist dadurch eine Obergrenze. Die Restlücken
der Runde 5 (Feld nach dem Todesbild, Maus-Zielwahl, Todesexplosionen, Blitz) liegen in solchen grünen bzw. blauen Prozeduren
von O4–O7 und erscheinen deshalb nicht rot.

## Zuordnung der roten Bereiche

**Stand `a96fe0b`: keine rote Funktion.** Verbleib der 44 roten Funktionen von `f1b025a` je Gruppe (Entscheidung):

| Gruppe (Stand `f1b025a`) | Verbleib | Entscheidung |
|---|---|---|
| Offen, nicht geplant: Statistik Spieler/Team, Dialog Add | grün | R6-D1 = A, Spur `statistik` (#340) |
| Offen, nicht geplant: Tastenübersicht | grün | R6-D1 = A, Spur `tastenhilfe` (#341) |
| Offen, nicht geplant: Meldung beim Programmende | grau (Startabfrage `DEBUG`, P4) | R6-B1 = C |
| Offen, nicht geplant: Meldung beim Abbruch | grün | R6-D1 = A, Spur `tastenhilfe` (#341) |
| Umgesetzt, Fundstelle fehlt | grün; eine Funktion gelb (A135 K), sechs grau (P1, P6, P8) | R6-D2 = B, `marker-abschluss` Teil 1/2 |
| Plattform, Kandidat grau | grau mit Beleg je Funktion (P2–P8); Teile mit Spielfunktion grün | R6-D2 = B, `marker-abschluss` Teil 2 |
| Ohne Aufrufer | grau (über Zeiger gerufen, P8) | R6-D2 = B, `marker-abschluss` Teil 2 |

Die folgende Tabelle ist der Stand `f1b025a` (Runde 5) und bleibt zur Nachverfolgung stehen.

### Stand `f1b025a` (10.314 Byte, 44 Funktionen)

| Gruppe | Funktionen | Bytes | Zuordnung |
|---|---|---:|---|
| Offen, nicht geplant | O3:2508 (Statistik eines Spielers), O3:2C8B (Statistik eines Teams), O3:5443, O3:5587 (Hilfen des Dialogs Add O3:5717) | 4.862 | Lücke **„Statistik Spieler/Team, Dialog Add“**, fehlt im Remake: `ScoreScreen` erkennt nur die Auswahl (`ScoreChoice.Statistics`/`Add`), `ScoreBattleFlow.cs:137` lässt den Bildschirm dann stehen; die Mehrspiel-Logik `BattleSequence.AddGames` (`BattleSequence.cs:148`) hat keinen Aufrufer; `ScoreTeamScreen` ohne Teamstatistik („not part of this package“). Marker A065 (Klasse V) ist **zutreffend**, nicht veraltet. O3:5717 selbst ist nach der Vorlage grün (Status `umgesetzt` über die `[ORIGINAL]`-Fundstelle an `AddGames`, Klasse V färbt nicht) – Grün ist dort nur eine Obergrenze, Farbe bleibt. In Runde 5 nicht geplant → **Entscheidung Nutzer** beim Gesamtabschluss. |
| Offen, nicht geplant | 0431:1A63 (Tastenübersicht, gerufen vom Jederzeit-Handler 0C02:00BC) | 2.724 | keine Fundstelle im Remake; Bildschirm mit Maus und Palettenrotation. Nicht geplant → **Entscheidung Nutzer**. |
| Offen, nicht geplant | 0431:0241 (Meldung beim Programmende), 0431:0C38 (Meldung beim Abbruch, gerufen von 0431:0C98) | 198 | ohne Fundstelle; Kandidaten für den Gesamtabschluss (**Entscheidung Nutzer**). |
| Umgesetzt, Fundstelle fehlt | 0C79:0000, 0C79:001E, 0C79:0027, 0C79:0346 (kleine Hilfen der Rotation), 0431:0006, 0129:00B7, 0129:1612, 0CC8:011A, 0CC8:02F5, 0CC8:0CEB, 0CC8:0DCF, 0CC8:0F17, O10:0161, O10:021C | 1.014 | Aufrufer sind umgesetzt bzw. nur in `docs/analyse/` beschrieben; Fundstelle im Quelltext nachtragen; in Runde 5 nicht geschehen (`p3-runde-5` ohne diesen Punkt) → **Gesamtabschluss** bzw. Spur, die die Datei ohnehin ändert. |
| Plattform, Kandidat grau | 0C48 (8 Funktionen, Tastatur-Handler INT 09h), 0C02:0000, 0C02:044B (Einhängen des Handlers), O2:05D8 (Prozessorprüfung), 0129:2F4D, 0129:2FA1 (gerufen vom Hauptprogramm, vermutlich Initialisierung), 0CC8:0000, 0CC8:0025, O2:0000 | 1.279 | ersetzt durch .NET/MonoGame; grau erst mit Beleg in `GREY` (`abdeckung_grafik.py`). Bisher bewusst nicht grau (Tastentabelle im Remake nachgebildet). Im Schlusslauf **nicht** umgefärbt (Wahl ohne Beleg, `AGENTS.md` §2.10) → **Entscheidung Leitstelle/Nutzer beim Gesamtabschluss** (Optionen in der Übergabe von PR #332). |
| Ohne Aufrufer | 0CC8:0C6E, 0CC8:0CC2, 0CC8:0D32, 0CC8:0D59, 0CC8:0D71, 0CC8:0D98, 0CC8:0DB0 | 237 | kein naher oder ferner Aufruf gefunden; vermutlich ungenutzt (oder über Zeiger gerufen). Nicht geplant. |

Veraltete Marker ohne rote Funktion (A059, A063, Teil „kein Ton“ von A122; Spalte Verdacht der Restliste): Marker anpassen →
**Gesamtabschluss** (Spur, die die Datei ändert); A065 gehört nicht dazu (s. o.).

Keine rote Funktion gehört zu `ton` oder `abgleich-s7` (beide gemergt). Die offenen Prüflücken von `abgleich-s7` (#312 Gegenprobe
Ton Spiel 3 und Zufallsteil, #318 Nr. 2 Vorlauf- und Optionsbilder) betreffen Prozeduren, die schon grün oder blau sind (O4–O7, Ton
`11F8:02C7`); sie ändern keine Farbe.

## Graue Bereiche (26.422 Byte, 272 Funktionen)

Alle grau mit Beleg, Plattformersatz ohne Gegenstück, **nicht geplant**. Bereiche aus `docs/analyse/re-grundlagen.md` §1–§4 (Liste
`GREY`): Borland Graph 11.459 Byte (95), System 4.950 (80), Speicherübersicht `0059` 3.328 (4), Overlay-Manager 1.856 (17), Crt
1.481 (21), Grafikstart `0DBD` 907 (11), Dos 288 (7), Maus `0E11` 222 (12), Printer 64 (2). Einzelne Funktionen aus
`re-grundlagen.md` §10 (Liste `GREY_FUNC`, R6-D2 = B, R6-B1 = C; geprüft von `belege.py befunde`, 58 von 58): 1.867 Byte (23).
Gegenüber `f1b025a` sind System, Crt und Maus kleiner, weil Funktionen mit Fundstelle grün bzw. blau wurden (umgesetzt hat
Vorrang vor grau).

## Nicht erfasste Bytes

Die Karte deckt 84.688 von 106.192 Byte von `BOMB.EXE` und 119.967 von 127.951 Byte von `BOMB.OVR` ab. Nicht erfasst
(`re-grundlagen.md` §1–§2):

- `BOMB.EXE`: Kopf mit Relokationstabelle 0x00000–0x0169F (5.792 Byte), Overlay-Stubs `0054` 0x01BE0 (80 Byte) und `0B02`–`0B20`
  0x0C6C0–0x0C8EF (560 Byte), Datensegment `14D5` ab 0x163F0 (15.072 Byte).
- `BOMB.OVR`: Dateikopf (8 Byte), je Overlay die Fixup-Tabelle hinter dem Code (zusammen 7.968 Byte), 8 Byte am Dateiende.

## Probe

- Summe der Bytes aller Farben = Summe `groesse` (204.655); Anzahl Funktionen gleich (514); Ausgabe „Probe: Bytes True Anzahl True“.
- Deterministisch: zwei Läufe hintereinander geben dieselben Bytes für `abdeckung.html`, `farben.csv` und die Restliste
  (`cmp`); SHA und Datum kommen aus `--stand`.
- Stichprobe (Ausgabe des Skripts, Zufall fest) gegen Quelltext und Disassembly geprüft: Anfang an Dateioffset (Prolog `55 89 E5`
  bzw. `55 8B EC`, sonst Sprungziel eines Aufrufs der Laufzeitbibliothek), Fundstelle liegt in der Funktion (Adresse, Bereich oder
  Dateioffset der Markerzeile), Klasse des Markers passt zur Farbe. Schlusslauf `f1b025a`, je Farbe:
  - **grün** (10 von 196): `12CE:0EB2`, `0431:0A04`, `O10:018B`, `0CC8:0088`, `O10:0171`, `O2:52DD`, `12CE:0EAE`, `0E26:290C`,
    `0CC8:0BD8`, `12CE:111B` – je Fundstelle `[ORIGINAL]` bzw. beschrieben, kein `[APPROX]`.
  - **gelb** (3 von 3): `O2:04D0` (A054, K, `PlayerSelectScreen.cs:621`), `12CE:1BDE` (A068, K, `ScoreTeamScreen.cs:239`),
    `0E26:217D` (A081, K, `GraphText.cs:172`).
  - **blau** (10 von 15): `0129:0F0A` (A121), `0129:01D0` (A087), `0129:0135` (A098), `0129:2200` (A090, A121), `0C02:00BC`
    (A025, A113), `O4:44A7` (A122, A071), `O3:4D97` (A106), `0C48:0008` (A025), `0129:06F6` (A088, A089, A096), `O3:0E1F` (A086) –
    je mindestens ein Marker der Klasse E.
  - **grau** (10 von 256): `12CE:0D8D`, `12CE:1220`, `12CE:120C` (System), `0E26:13F2`, `0E26:26F3`, `0E26:2608`, `0E26:2CC1`,
    `0E26:3008` (Graph), `0DBD:04EE` (Grafikstart), `0E11:00C8` (Maus) – je Bereich aus `GREY`.
  - **rot** (10 von 44): `0431:0241`, `0431:1A63`, `0129:2FA1`, `0C48:02FA`, `0CC8:0025`, `O2:0000` (ohne Fundstelle), `0129:00B7`,
    `0CC8:02F5`, `O10:021C` (nur in `docs/analyse/` bzw. Kommentar ohne Marker), `O3:2508` (A065, V) – Gruppen wie oben.

  Schlusslauf Runde 6 (`a96fe0b`, `--sample 10`, Zufall fest): rot 0 von 0. **grün** u. a. `0C79:001E` (`PaletteRotation.cs:140`,
  Fundstelle aus #350), `O5:0000`, `O10:018B`, `0DBD:00D9`, `0CC8:0006`; **gelb** 3 von 3: `0E26:217D` (A081), `O2:04D0` (A054),
  `0CC8:011A` (A135) – je K; **blau** je mindestens ein Marker E (u. a. `0E11:005A` A130); **grau** u. a. `0C79:0000`, `0C79:0346`,
  `0CC8:0F17` (je `GREY_FUNC` mit Befund aus §10), Rest Bereiche aus `GREY`. M-2-Funktionen gegen die Bytes geprüft (s. o.).

  Erstlauf (11.12.2026): Befund und behoben: `0000:0000` aus einem Kommentar (Nullzeiger, A101) färbte das Hauptprogramm `0000:0000`
  blau; `funktionskarte.py` wertet `0000:0000` nicht mehr als Adresse. Bekannte Unschärfen: `0B25:00BD` ist eine Tabelle, wird
  aber als Funktion gezählt; O3:2508 ist rot, weil die Spielerstatistik fehlt (A065 zutreffend, Review #333 P2-1).
- Probe auf Originaltexte (`abdeckung_grafik.py <gamedata> --textprobe …`, Ergebnis im PR): 0 Treffer ohne Begründung (Schlusslauf
  Runde 6: Seite, CSV, Restliste, Klassen, `funktionskarte.py`). Seit dem
  Schlusslauf (#314) trennt `TEXT_SEP` auch an `( ) [ ] { } =`; die so gefundenen Einzelwörter `Interrupt`, `Rotation`,
  `hardware` stehen mit Begründung in `TEXT_OK`, `continue` auch für das Skript der Seite.

## Abweichungen von der Vorlage

1. **Zwei Dateien:** Funktionen in `BOMB.EXE` (Segmente) und `BOMB.OVR` (Overlays O1–O10); Dateioffset immer mit Dateiname.
   `funktionskarte.py` bekommt den Ordner `gamedata` statt eines EXE-Pfads.
2. **Aufbau Turbo Pascal 6** statt Borland C++/VROOMM: Layout aus `bombre.Game` (re-grundlagen), Prolog `55 89 E5`, Fernaufrufe
   über Stub-Einsprünge in die Overlays. Hinweise nennen nur Aufrufer nach Adresse, keine Texte (Vorlage: Bildnummern und
   DGROUP-Globale; die erste Fassung hier: geladene Pascal-Texte, entfernt wegen `AGENTS.md` §2.1).
3. **BGI-Dateien in `0431`:** VGA256-Treiber und Schriften LITT, EURO, TINY als je ein Datenblock (keine Funktionen).
4. **Adressformen:** `On:XXXX`, `On[k]`, `[U]SSSS:XXXX` (auch direkt vor „:“, nicht vor „:“ mit Hexziffer), `BOMB.EXE 0x…`/`BOMB.OVR 0x…` (blanke Werte im selben Satz gehören zur
   zuletzt genannten Datei). Ein blanker Wert ohne Dateinamen zählt nur als genauer Funktionsanfang in genau einer Datei.
   `0000:0000` ist der Nullzeiger, keine Adresse.
5. **Systembereiche** (`BASE_KIND`) nach re-grundlagen §1; **grau** mit Beleg je Bereich: Borland System, Crt, Dos, Printer,
   Graph (Laufzeitbibliothek, Befunde A2, C1–C6), Overlay (B3), Maus `0E11` (G6), Grafikstart `0DBD` (F6), VGA256-Treiber (F1),
   Speicherübersicht `0059`. **Nicht grau:** Tastatur `0C48` (in der Vorlagenliste nicht genannt, Remake bildet die
   Tastentabelle nach) und `0C02` (Jederzeit-Tasten, Spielfunktion, im Zweifel nicht grau).
6. **Gelb ohne Adresse:** Das Ziel hat keine Lückenliste mit Spalte „Remake“ (`docs/re-abdeckung.md` der Vorlage); keine
   solchen Fälle.
7. **Gelb bei gemischten Klassen:** gelb nur, wenn die `[APPROX]`-Treffer K oder D sind und keiner V oder ohne Klasse ist
   (sonst rot, „im Zweifel rot“).
8. **Zuordnungsskript im Repo** (`tools/reverse-engineering/abdeckung_grafik.py`) statt nur im Arbeitsordner; Ergebnis
   zusätzlich hier abgelegt, nicht nur als Artifact. Dazu `--stand` (deterministischer Kopf) und `--textprobe`.
9. **Restliste:** [../restliste-v1.md](../restliste-v1.md), Klassen wie Vorlage (V = offene Lücke statt v1.0-Blocker); Zitate
   in Markerzeilen maskiert. `funktionskarte.py --write` schreibt nach `docs/analyse/re-abdeckung.md` (Vorlage:
   `docs/re-abdeckung.md`); nicht ausgeführt.
10. **Artifact:** Der Typ „Data“ (Dashboards) passt nicht zur Adresskarte mit Rechteck je Funktion; ins Repo kommt die HTML-Seite.
