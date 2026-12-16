# Runde 6 – Abschluss der originalgetreuen Fassung (Entwurf 14.12.2026, abgeschlossen 16.12.2026)

Entscheidungen R6-D1 bis R6-D3 und R6-B1 vom 14.12.2026, R6-D4 bis R6-D6 und E7 (geändert) vom 15./16.12.2026 (`entscheidungen.md`).
Ergebnis: **originalgetreue Fassung abgeschlossen** – Abschlussprüfung (ChatGPT #373, Claude #376) mit gemeinsamem Fixlauf #378 und
Nachprüfung #380 (ja); Abdeckung rot 0 (#383).

| Ergebnis | Stand |
|---|---|
| Welle 1 | `statistik` #340 (Review #344), `tastenhilfe` #341 (Review #345) |
| DOSBox-Sitzung 8 | bomb-referenz#25, Issue #357 |
| Welle 2 | `abgleich-s8` #351 (Review #359), `marker-abschluss` Teile 1–3 #350 (Review #354) |
| Rundenende | `p3-runde-6` #356 (Review #358), `marker-abschluss` Teil 4 #361 (Review #367); `feld-s7e` entfallen (#363, R6-D5 hinfällig) |
| Abnahmespiel | DOSBox-Sitzung 9 bomb-referenz#26 (#368), `abgleich-s9` #369 (Review #370) |
| Abschlussprüfung | ChatGPT #373, Claude #376 (beide nein) → Fixlauf #378, Nachprüfung #380 (ja) |
| Nachaufnahme | DOSBox-Sitzung 10 bomb-referenz#27 (#379, Jederzeit-Tasten, Programmende), `abgleich-s10` #381 (Review #382), Fix #385 (#384) |
| Leitstelle | Plan #336 (Review #339), Sitzung-8-Vorlage #342 (Review #343), #349, Pläne #352, #362 (Reviews #353, #364, #366); Abdeckungsproben #371, #383; Entscheidungen #375, #377 |

**Bekannte, entschiedene Grenzen:** `BOMB DEBUG` (R6-B1), Befehlszeilenparameter (R6-D6), Klassen K/D/E in
`analyse/restliste-v1-klassen.csv`, nicht aufgenommene Teile in `analyse/bildvergleich-s9.md` §8. Offene Issues am Rundenende: keine.

## Plan und Status (Stand Rundenende)

## Runde 6 – Abschluss der originalgetreuen Fassung (Entwurf 14.12.2026, R6-D1 bis R6-D3 entschieden 14.12.2026)

Runde 5 abgeschlossen: [archiv/runde-5.md](runde-5.md) (Übernommenes oben dort). Grundlage: Abdeckungskarte
[analyse/abdeckung-grafik/README.md](../analyse/abdeckung-grafik/README.md) (rot 10.314 Byte, 5,0 %; Zuordnung der roten Bereiche),
Wertung [anforderungen/wertung-einkauf.md](../anforderungen/wertung-einkauf.md). Spuren und Startaufrufe schneidet die Leitstelle nach den
Entscheidungen; Regeln wie Runde 5.

### Entscheidungen der Runde (Vorlage Leitstelle 14.12.2026; entschieden vom Nutzer 14.12.2026)

**R6-D1 – Umfang – entschieden: A (Nutzer 14.12.2026).** Problem: Dem Remake fehlen noch drei Teile des Originals (Abdeckung, Gruppe „Offen, nicht geplant“): die
Statistik eines Spielers bzw. Teams und der Dialog „Add“ der Wertung (4.862 Byte; gewählt bleibt der Bildschirm stehen), die
Tastenübersicht (2.724 Byte, Bildschirm mit Maus und Palettenrotation) und zwei Meldungen beim Programmende bzw. Abbruch (198 Byte).
Danach steht die Abschlussprüfung der originalgetreuen Fassung an. Vorhandene Originalbilder: Statistik eines Spielers (`s7_20`); für
Teamstatistik, Add-Dialog und Tastenübersicht keines.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: alle drei Lücken nachbauen, danach Abschlussprüfung | Original vollständig | zwei Wellen, braucht Bilder von Teamstatistik, Add und Tastenübersicht |
| B: Statistik/Add nachbauen, Tastenübersicht und Meldungen als bekannte Lücke | spielrelevanter Teil vollständig, eine Welle | Tastenübersicht fehlt |
| C: keine Lücke nachbauen, nur dokumentieren, Abschlussprüfung | schnell | Wertung bleibt unvollständig |
| D: A und parallel erste Erweiterungen | schneller Fortschritt | vermischt Originaltreue und Erweiterung vor der Abschlussprüfung |

Empfehlung: **A**.

**R6-D2 – Plattformgruppe in der Abdeckung – entschieden: B (Nutzer 14.12.2026).** Problem: Funktionen, die das Remake durch die Plattform ersetzt, sind rot (1.279 Byte,
Gruppe „Plattform, Kandidat grau“): der Tastatur-Handler INT 09h (`re-grundlagen.md` §1, G5; einzelne Funktionen derselben Einheit sind
schon blau oder grün, weil die Tastentabelle nachgebildet ist), dazu Funktionen, die laut Abdeckungs-README den Handler einhängen, den
Prozessor prüfen oder initialisieren – deren Zweck ist in `docs/analyse/` noch nicht belegt.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: rot lassen | ehrlich, kein Aufwand | Rot überzeichnet die Lücken |
| B: grau mit Beleg je Funktion (Liste `GREY`, Disassembly-Nachweis) | sachlich, gleiche Regel wie Borland/Crt | Nachweis je Funktion nötig |
| C: nur den INT-09h-Handler grau (Beleg G5), Rest rot | ein Beleg liegt vor | nur je Funktion möglich, Rest bleibt unklar |
| D: neue Farbe „ersetzt“ | klar getrennt | Vorlage und Werkzeuge ändern |

Empfehlung: **B**.

**R6-D3 – Reste aus Sitzung 7 (#312, #318 Nr. 2) – entschieden: A (Nutzer 14.12.2026).** Problem: Gegenprobe Ton für Spiel 3 und den Zufallsteil sowie Vorlauf- und
Optionsbilder sind nicht verglichen; die betroffenen Prozeduren sind schon grün oder blau.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: kurze DOSBox-Sitzung 8 (automatisch) mit Bildern von Teamstatistik, Add und Tastenübersicht für R6-D1 und den Resten, danach Abgleich | ein Aufnahmegang für alles | Aufnahmezeit |
| B: Reste ohne neue Aufnahme mit vorhandenen Bildern auswerten, Rest als bekannte Lücke | keine Aufnahme | Lücken bleiben teils; für R6-D1 = A/B fehlen Bilder |
| C: Reste schließen als „nicht nötig“ | kein Aufwand | Ton Spiel 3 unbelegt |

Empfehlung: **A** (bei R6-D1 = A oder B sind ohnehin Bilder nötig).

### Ablauf (Plan Leitstelle 14.12.2026)

Regeln wie Runde 5 (Base aktueller `main`, reproduzieren → roter Test → grün, `[ORIGINAL]`/`[APPROX]`, höchstens drei Fortsetzungen je
Spur, Originalmaterial nur in Schutzordnern bzw. im Referenz-Repo). Pläne und Statuszeilen nennen keine Adressen roter Funktionen (die
Abdeckungskarte zählt sie sonst als „dokumentiert“); Adressen stehen in den Analysen der Spuren.

| Schritt | Inhalt | Voraussetzung |
|---|---|---|
| Welle 1 | Spuren `statistik` und `tastenhilfe` (parallel) | Go Nutzer |
| Sitzung 8 | DOSBox-Aufnahme `runde-1`, Sitzung 8, automatisch (`docs/vorlagen/dosbox-aufnahme.md`) | Go Nutzer; Taste der Tastenübersicht aus `tastenhilfe` Teil 1 in der Vorlage |
| Welle 2 | Spuren `abgleich-s8` und `marker-abschluss` Teile 1–3 (parallel) | Merge Welle 1, Ablage Sitzung 8 (nur `abgleich-s8`) |
| Rundenende | P3-Lauf `p3-runde-6` (u. a. #331 Rest, #338) | Merge Welle 2 außer Schlusslauf |
| Rundenende | `marker-abschluss` Teil 4 = Schlusslauf der Abdeckung | Merge `abgleich-s8` und `p3-runde-6` |
| Sitzung 9 | DOSBox-Aufnahme `runde-1`, Sitzung 9 = Abnahmespiel, automatisch (R6-D4 = C) | Merge dieses Plans; Start durch den Nutzer auf dem NUC |
| Rundenende | Spur `abgleich-s9` (Bildvergleich Abnahmespiel) | Ablage Sitzung 9, Merge `marker-abschluss` Teil 4 |
| Rundenende | Abdeckungsprobe der Leitstelle (Werkzeuge der Spur `abdeckung`, ohne ungeplantes Rot; Ablage wie Teil 4) | Merge `abgleich-s9` |
| Rundenende | Abschlussprüfung: Gesamtreview (ChatGPT) und Claude-Review (Opus) parallel, danach gemeinsamer Fixlauf (R6-D4 = C) | Abdeckungsprobe |

### Welle 1

#### Spur `statistik` – Statistik eines Spielers und eines Teams, Dialog „Add“ (R6-D1 = A)

- **Ziel:** In der Wertung öffnen Ziffer/Klick auf eine Zeile die Statistik des Spielers (Einzelwertung) bzw. des Platzes (Teamwertung),
  `A`/Knopf „Add“ den Dialog „# TO ADD:“ mit Erhöhung der Spielzahl – wie das Original (`anforderungen/wertung-einkauf.md`, Bedienung der
  Wertung und der Teamwertung).
- **Inhalt:** Probe (Emulator wie `speichern.py`) für beide Statistikbildschirme und den Dialog samt Eingabe, Grenzen und Rückkehr;
  Ablauf in `ScoreBattleFlow` (heute bleibt der Bildschirm stehen) und `BattleSequence.AddGames` (heute ohne Aufrufer) anschließen;
  Bildschirme pixelgleich zur Probe, Statistik eines Spielers zusätzlich gegen `s7_20`.
- **Teile:** 1. Probe und Analyse (`docs/analyse/statistik.md`); 2. Statistik eines Spielers; 3. Statistik eines Teams; 4. Dialog „Add“.
- **Dateien:** `tools/reverse-engineering/statistik*.py`, `docs/analyse/statistik.md`, `docs/analyse/README.md` (eigene Zeile),
  `docs/anforderungen/wertung-einkauf.md` (Abschnitte der Wertung), `src/BombRedone.UI/Screens/Score*`, `ScoreBattleFlow.cs`,
  `src/BombRedone.Core/Battle/*` bzw. die Datei von `AddGames`, neue `Statistic*`-Dateien in Core/UI, Tests dazu. **Minimal, Begründung im PR:**
  `src/BombRedone.Core/Economy/*` (Summen der Teamstatistik), `src/BombRedone.Desktop/GameFlow.cs` (Konstruktor von `ScoreBattleFlow`);
  `GameFlow.cs` ändert auch `tastenhilfe` – wer später mergt, rebased.
- **Abnahme:** Bildschirme und Werte bitgleich zur Probe (mehrere Spieler, Teams, Grenzfälle der Eingabe); `s7_20` pixelgleich oder
  begründete Abweichung; Rückkehr in die Wertung wie im Original; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

#### Spur `tastenhilfe` – Tastenübersicht und Meldungen beim Programmende/Abbruch (R6-D1 = A)

- **Ziel:** Die Tastenübersicht des Originals (Bildschirm mit Maus und Palettenrotation, aus dem jederzeit aktiven Tastenhandler) und die
  beiden Meldungen beim Programmende bzw. Abbruch wie im Original.
- **Inhalt:** Probe: auslösende Taste(n), Zustand davor/danach, Bildschirm, Maus und Palettenrotation, Rückkehr; Meldungen samt Auslöser
  (Text, Modus, Ausgabe auf Konsole oder Bildschirm). **Teil 1 meldet die Taste der Leitstelle** (Übergabe), damit Sitzung 8 sie aufnimmt.
- **Teile:** 1. Probe und Analyse (`docs/analyse/tastenhilfe.md`); 2. Bildschirm samt Palettenrotation und Maus; 3. Meldungen.
- **Dateien:** `tools/reverse-engineering/tastenhilfe*.py`, `docs/analyse/tastenhilfe.md`, `docs/analyse/README.md` (eigene Zeile),
  neue Dateien `UI/Screens/KeyHelp*` und Tests, Weitergabe der Taste in `src/BombRedone.Desktop/GameFlow.cs` bzw. `DesktopGame.cs` (minimal,
  Begründung im PR; `GameFlow.cs` ändert auch `statistik` – wer später mergt, rebased), `docs/anforderungen/bildschirme.md` (eigener Abschnitt).
- **Abnahme:** Bildschirmfolge und Palette bitgleich zur Probe; Taste wirkt in denselben Zuständen wie im Original; Meldungen
  wortgleich mit Auslöser; nach Sitzung 8 Bildvergleich in `abgleich-s8`; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

### DOSBox-Sitzung 8 (R6-D3 = A)

Plan und Blöcke in `docs/vorlagen/dosbox-aufnahme.md` („Sitzung 8“); die Leitstelle trägt die Taste der Tastenübersicht nach Teil 1 von
`tastenhilfe` ein, erst dann Kurzaufruf an den Nutzer. Ablage durch den Aufnahme-Agenten (P-0912); Issue „… Sitzung 8: abgelegt“. Dazu die Leitstelle per Daten-PR im Referenz-Repo:
Vermerk zu `s7_09` in `ton/runde-1/README.md` (Flugton aus dem geladenen Stand, #312).

### Welle 2

#### Spur `abgleich-s8` – Bildvergleich Sitzung 8 und Reste aus Sitzung 7

- **Inhalt:** Statistik Spieler/Team, Dialog „Add“, Tastenübersicht gegen Sitzung 8; #312 (Ton Spiel 3 mit Rundenbild, Einkauf);
  #318 Nr. 2 (Game Options und Spielerauswahl aus Sitzung 7 mit vorhandenen Bildern; Vorlauf-Bilder mit den Ständen der Sitzung 8).
- **Dateien:** Tests `tests/**/*S8*`, `docs/analyse/bildvergleich-s8.md`, `docs/analyse/ton.md` (Abschnitt Gegenprobe), `docs/analyse/README.md`
  (eigene Zeile); Fixes in den Dateien der Befunde mit rotem Test (Begründung im PR).
- **Abnahme:** je Bild bzw. Video ein Test oder begründete Abweichung/Issue; #312 und #318 geschlossen oder Rest begründet;
  `tools/pruefen.sh --schnell` mit Originaldaten. **Modell:** Claude Opus 5.5.

#### Spur `marker-abschluss` – Fundstellen, Marker, Plattformgruppe, Schlusslauf (R6-D2 = B)

- **Teile:** 1. Fundstellen; 2. Ohne Aufrufer und Plattformgruppe (Belege); 3. Marker; 4. **Schlusslauf** erst nach Merge von `abgleich-s8` und
  `p3-runde-6` (eigener kleiner PR, rebased auf den dann aktuellen `main`).
- **Inhalt:** Gruppe „Umgesetzt, Fundstelle fehlt“ mit `[ORIGINAL]`-Fundstellen versehen; Gruppe „Ohne Aufrufer“ per Disassembly als
  ungenutzt belegen (grau mit Beleg) oder Aufruf über Zeiger finden; veraltete Marker A059/A063/A122 anpassen; Startabfrage `DEBUG` grau mit Beleg „nur mit `DEBUG`, Entwicklerfunktion“
  (R6-B1 = C); Plattformgruppe grau mit
  Beleg je Funktion (`re-grundlagen.md` erweitern, Liste `GREY`); danach Schlusslauf der Abdeckung (Werkzeuge der Spur `abdeckung`).
- **Dateien:** Marker-Kommentare in `src/**` (nur Kommentare), `docs/analyse/re-grundlagen.md`, `tools/reverse-engineering/abdeckung_grafik.py`
  (Liste `GREY`), `tools/reverse-engineering/bombre.py` bzw. ein neues Beleg-Skript `tools/reverse-engineering/belege*.py`,
  `docs/analyse/abdeckung-grafik/*`, `docs/analyse/restliste-v1*`.
- **Abnahme:** jedes verbleibende Rot einer Entscheidung zugeordnet; jede graue Funktion mit Beleg; Werkzeuge deterministisch, Summen-
  und Textprobe wie Spur `abdeckung`; nur Kommentare im Quelltext geändert (Beleg im PR: Diff ohne Kommentarzeilen
  leer oder IL bytegleich mit `-p:DebugType=none`); `tools/pruefen.sh --schnell`. **Modell:** Claude Opus 5.5.

### Rundenende

- **P3-Lauf `p3-runde-6`** (Plan Leitstelle 14.12.2026, Go Nutzer nötig):
  - **Inhalt:** #331 Rest – `docs/analyse/ton.md` §10.1 „höchstens 2,5 %“ auf den nachgerechneten Wert (2,52 %) bringen; Test in
    `GameFlowTests`: Boss-Taste in der Runde, danach Rundenabschluss wie ohne Boss-Taste. #338 – Testlücke Flying im Desktop (Übergang
    Menü/Spielstand → `FlySound` → ausgegebene Tonbefehle; Mutation `FlySound: false` muss rot werden) und WAV-Suchpfad in
    `SoundS7Recording` (Pfad neben dem aufgelösten `gamedata` umsetzen oder Kommentar berichtigen). Restpunkt aus #328: Übersetzung der
    MonoGame-Eingabe in `ScreenInput` (`DesktopGame`) in eine testbare Funktion ohne MonoGame-Typen im Ergebnis ziehen und testen
    (Tastenzuordnung, Maus); Verhalten gleich, Beleg im PR.
  - **Dateien:** `docs/analyse/ton.md` (§10.1), `tests/BombRedone.Desktop.Tests/**`, `src/BombRedone.Desktop/DesktopGame.cs`,
    `src/BombRedone.Desktop/GameFlow.cs` (minimal), neue Datei für die Eingabeübersetzung in `src/BombRedone.Desktop/`,
    `tests/BombRedone.UI.Tests/Screens/SoundS7Recording.cs`, `tests/BombRedone.UI.Tests/Screens/*Original*` (nur Kommentare); in `docs/arbeitspakete.md` nur „Status p3-runde-6“.
  - **Abnahme:** je Befund roter Test bzw. Mutation vor dem Fix, reine Doku mit Beleg im PR; `Fixes #331`, `Fixes #338`. Mutationen
    mindestens: Flying – `FlySound: false` in `GameFlow` (beide Wege: Menü und Spielstand); Boss-Taste – Zurücksetzen der Runde nach
    der Boss-Rückkehr entfernen (Test: Boss-Taste in der Runde, Leertaste zurück, Runde zu Ende wie ohne Boss-Taste). Eingabe: die
    neue Funktion nimmt alle Eingaben als Werte (Tastenzustand, Vorzustand, getippte Zeichen, Mausposition/-tasten, Fenster- und Bildgröße,
    Seitenverhältnis) und ist `public` (kein `InternalsVisibleTo`); Tabellentest je Zeile der Tastenzuordnung (`BiosKey`, Scancode),
    Grenzwerte der Maus (0..639 bzw. 0..199 an Rand und Ecke), Mutation einer Zeile rot. `tools/pruefen.sh --schnell` mit Originaldaten.
    Veraltete Kommentare „No DOSBox image … yet“ in `tests/BombRedone.UI.Tests/Screens/*Original*` mit erledigen (Hinweis aus #351).
    **Modell:** Claude Opus 5.5. Läuft parallel zu `abgleich-s8`; gemeinsam ist nur `docs/analyse/ton.md` (P3-Lauf §10.1, `abgleich-s8`
    Abschnitt Gegenprobe) – wer später mergt, rebased.
- **`feld-s7e` entfällt** (R6-D5 hinfällig, 15.12.2026): #318 Nr. 1 ist durch #321 erledigt; #318 Nr. 2 durch `abgleich-s8` (#351).
- **DOSBox-Sitzung 9 – Abnahmespiel** (R6-D4 = C): Plan in `docs/vorlagen/dosbox-aufnahme.md` („Sitzung 9“); Ablage durch den
  Aufnahme-Agenten (P-0912), Issue „Aufnahme runde-1 Sitzung 9: abgelegt“.
- **Spur `abgleich-s9` – Bildvergleich des Abnahmespiels** (R6-D4 = C):
  - **Inhalt:** das Abnahmespiel der Sitzung 9 im Port nachspielen: Optionen und Spieler wie aufgenommen, Startwert je Spiel aus dem ersten
    Rundenbild (Bildmethode `bildvergleich-s5.md` §1: Sätze, Startspieler, `RandSeed`), Arten der Computer aus der Spielerauswahl,
    Eingaben der Menschen laut README (Tasten; Maus mit Hotspot, Taste und Bild je Klick). Pixelvergleich je Spiel: erstes Rundenbild, Bild vor jedem Menschenschuss, letztes Bild
    jedes Schussvideos, Wertung, Einkauf, Schlusswertung bis zum Programmende (berichtigt im Fixlauf der Abschlussprüfung: das
    Original kehrt nicht ins Menü zurück). Abweichung → reproduzieren, roter Test, Fix; unklar →
    `spur-wartet` mit Optionen.
  - **Dateien:** Tests `tests/**/*S9*`, `docs/analyse/bildvergleich-s9.md`, `docs/analyse/README.md` (eigene Zeile); Fixes nur in
    `src/BombRedone.Core/**`, `src/BombRedone.UI/**`, `src/BombRedone.Desktop/**` und den zugehörigen Bestandstests, je Datei mit rotem
    Test (Begründung im PR); liegt eine Ursache anderswo (z. B. `Formats`, `Audio`), `spur-wartet` mit Optionen. Nicht: Abdeckungswerkzeuge und -ablage (`tools/reverse-engineering/*`, `docs/analyse/abdeckung-grafik/*`,
    `docs/analyse/restliste-v1*`), die führt die Leitstelle in der Abdeckungsprobe nach.
  - **Abnahme:** jedes Spiel des Abnahmespiels vollständig verglichen (je Bild bzw. Video ein Test oder begründete Abweichung); keine
    offene Abweichung ohne Issue; neue `[ORIGINAL]`/`[APPROX]`-Marker im PR aufgelistet (die Leitstelle klassifiziert sie in der
    Abdeckungsprobe); `tools/pruefen.sh --schnell` mit Originaldaten. **Modell:** Claude Opus 5.5.
- **Abschlussprüfung der originalgetreuen Fassung** (R6-D4 = C): Gesamtreview (ChatGPT, `docs/prozess/anhang.md` C) und unabhängiges
  Claude-Review (Opus) parallel über die ganze Fassung, beide auf demselben Head von `main`; Befunde beider in einem gemeinsamen Fixlauf,
  danach Nachprüfung. Voraussetzung: Abdeckung ohne ungeplantes Rot.

### Zuständigkeit für gemeinsame Dateien (Runde 6)

- `AGENTS.md`, `CLAUDE.md`, `docs/prozess/*`, `docs/vorlagen/*`, `docs/entscheidungen.md`, `docs/originaldateien.md`, `tools/pruefen*.sh`,
  `tools/originalschutz-selbsttest.sh`, `tools/claude/*`, `.gitignore`, `.github/*`, `tests/**/Support/`: allein die Leitstelle.
- Welle 1: `statistik` und `tastenhilfe` nur ihre Dateien; gemeinsam nur `docs/analyse/README.md` (je eigene Zeile, wer später mergt,
  rebased). Welle 2: `abgleich-s8` und `marker-abschluss` nur ihre Dateien; `marker-abschluss` ändert in `src/**` nur Kommentare.
- Rundenende: `p3-runde-6` nur seine Dateien (gemeinsam mit `abgleich-s8` nur `docs/analyse/ton.md`, wer später mergt, rebased).
- Rundenende (Teil 2): `abgleich-s9` nach Merge von Teil 4, nur ihre Dateien (oben); Abdeckungswerkzeuge und -ablage danach allein die
  Leitstelle (Abdeckungsprobe).
- `docs/arbeitspakete.md`: jede Spur nur ihr eigener Statusabschnitt.

### Status

- 14.12.2026: Runde 5 archiviert; Entwurf Runde 6 (Leitstelle).
- 14.12.2026: R6-D1 = A, R6-D2 = B, R6-D3 = A (Nutzer). Welle 1, Sitzung 8, Welle 2 und Rundenende geplant (Leitstelle).
- 15.12.2026: R6-D4 = C, R6-D5 = A (Nutzer). Sitzung 9 (Abnahmespiel), `abgleich-s9` und Abschlussprüfung geplant (Leitstelle).
- 15.12.2026: R6-D5 hinfällig – #318 Nr. 1 schon durch #321 erledigt (Fehler der Vorlage); `feld-s7e` entfällt.

### Status statistik

- 14.12.2026: geplant.
- 14.12.2026: Teile 1–4 fertig (Claude Code, PR #340): Probe und Analyse, Statistik Spieler und Team, Dialog „Add“; Review offen.

### Status tastenhilfe

- 14.12.2026: geplant.
- 14.12.2026: Teil 1 (Probe und Analyse, `docs/analyse/tastenhilfe.md`) fertig; Taste F1, nur in der Runde (PR #341).
- 14.12.2026: Teil 2 (Tastenübersicht `KeyHelpScreen`/`KeyHelpKeyScreen`, F1 im Desktop) fertig, bitgleich zur Probe.
- 14.12.2026: Teil 3: Strg+Q mit Abfrage und „Game Aborted......“ fertig; Startabfrage `DEBUG` nach R6-B1 = C (Nutzer
  14.12.2026) nicht nachgebaut, Beleg und Grau in `marker-abschluss`. Spur fertig.
- 14.12.2026: Fixlauf zum Erstreview (#345): T-1 (F1/Strg+Q bei offener Mass-Kill-Abfrage aus), T-2 (Tests Rundenende und
  Wiedergabe), T-3 (dieser Status, PR-Text) behoben.

### Status abgleich-s8

- 14.12.2026: geplant (Welle 2).
- 14.12.2026: Teil ohne Sitzung 8 (Claude Code): Game Options `s7_16`/`s7_48`/`s7_81`/`s7_107` und Spielerauswahl `s7_108`
  pixelgleich bis auf den Zeiger (#318 Nr. 2, erster Teil); Statistik `s7_20` bestätigt. Wartet auf Sitzung 8.
- 15.12.2026: Fortsetzung 1 (Claude Code): Sitzung 8 verglichen (`bildvergleich-s8.md` §4–§9): Statistik, Teamstatistik, Add,
  SAVE GAME, Menüs, Rundenbilder (RandSeed aus den Sternen), Ton D1 (#312) und Einkauf D2, Vorlauf E (#318 Nr. 2), Tastenübersicht
  und Strg+Q. Befunde behoben: Rotation in der Strg+Q-Abfrage, „Game Aborted“ Farbe 7, Teamaufstellung auf dem Menüpuffer, Rohr
  7 Pixel; Doku `DEBUG`. Fertig – Review.

### Status marker-abschluss

- 14.12.2026: geplant (Welle 2).
- 14.12.2026: Teile 1–3 fertig (Claude Code, PR #350): Fundstellen nachgetragen, Plattformgruppe und Funktionen ohne direkten
  Aufruf grau mit Beleg (`re-grundlagen.md` §10, `belege.py`), Startabfrage `DEBUG` grau (R6-B1 = C), Marker A059/A063/A122 angepasst,
  neue Marker klassifiziert; Probelauf der Abdeckung ohne Rot. Teil 4 (Schlusslauf) nach Merge von `abgleich-s8` und `p3-runde-6`.
- 15.12.2026: Teil 4 (Schlusslauf) fertig (Claude Code, PR #361): Abdeckung auf `a96fe0b` abgelegt, **rot 0**; neue Marker
  A138–A140 aus `abgleich-s8` klassifiziert (K); #355: M-2 (`SSSS:XXXX:` in `funktionskarte.py`, `--selbsttest`), M-1, R-1. Spur fertig – Review.

### Status p3-runde-6

- 14.12.2026: geplant (Leitstelle).
- 14.12.2026: gestartet (Claude Code, geplanter Lauf).
- 14.12.2026: Teile 1–3 fertig (Claude Code, PR #356): #331 Rest (`ton.md` §10.1 2,52 %, Tests Boss-Taste in der Runde), #338
  (Flying im Desktop über Menü und Spielstand, WAV-Suchpfad), Rest #328 (`DesktopInput` mit Tabellentests, Kommentare
  „No DOSBox image … yet“ berichtigt). Spur fertig, Review offen.

### Status abgleich-s9

- 15.12.2026: geplant (R6-D4 = C).
- 16.12.2026: Teile 1–4 fertig (Claude Code, PR #369): Abnahmespiel ganz nachgespielt, alle Bilder, Videos, Wertungen,
  Spielstände und Endtext gleich (`bildvergleich-s9.md`); Befund Programmende nach der Schlusswertung behoben. Spur fertig – Review.
