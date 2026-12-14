# Runde 5 – Ton und Restlücken (Entwurf 11.12.2026, abgeschlossen 14.12.2026)

Entscheidungen R5-D1 bis R5-D3 vom 11.12.2026, R5-D4 vom 11.12.2026 (`entscheidungen.md`). Beim Archivieren kamen die Statuszeile
„14.12.2026 (Leitstelle): Runde 5 abgeschlossen …“ und die Korrekturen aus #326 und #331 (Teil `arbeitspakete.md`) hinzu.

| Ergebnis | Stand |
|---|---|
| Welle 1 | `ton` #299 (Review #303) – Tonbefehle bitgleich zur Probe, 108 Aufrufstellen, Effect/Flying, Sound Options, WAV-Auswerter |
| DOSBox-Sitzung 7 | Block A (Ton) bomb-referenz#23, Blöcke B–E (Vorlauf-Stände, R5-D4) bomb-referenz#24 |
| Welle 2 | `abgleich-s7` #310 (Review #319), Block E #321 (Review #324) – Bildvergleich B–E und Blitz, Gegenprobe Ton |
| Nebenspur | `abdeckung` #309 (Review #313), Schlusslauf #332 (Review #333); #183 geschlossen |
| P3-Lauf | `p3-runde-5` #327 (Review #329), #328 Desktop-Ablauf `GameFlow` mit Testprojekt (Review #330) |
| Leitstelle | Schutz Tonaufnahmen #296, Pläne #294, #297, #308, #315, #322; Gesamtreview Runde 4 #298 |

**In Runde 6 übernommen:** Lücke „Statistik Spieler/Team, Dialog Add“ (O3:2508, O3:2C8B, O3:5443, O3:5587, O3:5717; `ScoreBattleFlow`
lässt den Bildschirm stehen); Tastenübersicht 0431:1A63; Meldungen 0431:0241/0C38; Plattformgruppe der Abdeckung (rot, 1.279 Byte);
veraltete Marker A059/A063/A122; Gruppe „Umgesetzt, Fundstelle fehlt“ (14 Funktionen, 1.014 Byte) und Gruppe „Ohne Aufrufer“ (7 Funktionen,
237 Byte); Restlücke Eingabe MonoGame → `ScreenInput` in `DesktopGame` (#328, Review #330 §3); #312 (Gegenprobe Ton Spiel 3, Zufallsteil);
#318 Nr. 2 (Vorlauf- und Optionsbilder); #331 (Rundung `ton.md` §10.1, Boss-Taste Rundenabschluss im Test). Grundlage:
`analyse/abdeckung-grafik/README.md`.

## Plan und Status (Stand Rundenende)

## Aktuelle Runde: Runde 5 – Ton und Restlücken (Entwurf 11.12.2026, R5-D1 bis R5-D3 entschieden 11.12.2026)

Runde 4 abgeschlossen: [archiv/runde-4.md](runde-4.md) (Übernommenes oben in der Tabelle dort). Grundlagen:
[analyse/re-grundlagen.md](../analyse/re-grundlagen.md) §5 (Ton nur über `Crt.Sound`/`NoSound`, PIT-Kanal 2; 105 Aufrufe laut Stand 11.12.2026, richtig 108 – #306/#327, fast alle in
O4–O7), [analyse/bildvergleich-s5.md](../analyse/bildvergleich-s5.md) (Restlücken), E5 in [entscheidungen.md](../entscheidungen.md).
Spuren und Startaufrufe schneidet die Leitstelle nach den Entscheidungen; Regeln wie Runde 4.

### Entscheidungen der Runde (Vorlage Leitstelle 11.12.2026; entschieden vom Nutzer 11.12.2026)

**R5-D1 – Umfang – entschieden: A (Nutzer 11.12.2026).** Problem: Nach Runde 4 fehlen zum Original noch der Ton (E5: eigene Synthese aus belegten Tonfolgen) und die Restlücken
aus Sitzung 5 (`s5_60`, Maus-Zielwahl, Todesexplosionen, Blitz).

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Ton und Restlücken, danach Gesamtabschluss „originalgetreue Fassung“ | schließt den originalgetreuen Teil ab | Restlücken brauchen DOSBox-Sitzung 7 |
| B: nur Ton | eine Baustelle, keine Aufnahme nötig | Restlücken bleiben offen |
| C: nur Restlücken, Ton später | kleine Runde | Partie bleibt stumm |
| D: Ton, Restlücken als `[APPROX]` dokumentieren statt nachstellen | schnell fertig | Originaltreue dort unbelegt |

Empfehlung: **A**.

**R5-D2 – Beleg für den Ton – entschieden: B (Nutzer 11.12.2026).** Problem: Ton entsteht nur über `Crt.Sound`/`NoSound` mit `Delay` (`re-grundlagen.md` §5). Die Probe (`tools/reverse-engineering/`)
schaltet bisher nur `opt.Sound` (`DS:E8B3`) und lässt `Delay` laufen; dass sie Frequenz und Dauer je Ereignis mitschreiben kann, ist
zu prüfen (Teil 1 der Ton-Spur). Offen ist außerdem, ob zusätzlich gegen eine Tonaufnahme geprüft wird.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Probe bitgleich (Folge aus Frequenz und Dauer je Ereignis), Klang im Desktop als Rechteckwelle | wiederholbar, wie Runden 3/4 | Probe muss erst um das Mitschreiben von `Sound`/`NoSound`/`Delay` erweitert werden; Klangfarbe des PC-Lautsprechers nur angenähert (`[APPROX]`) |
| B: A und Tonaufnahme aus DOSBox (Sitzung 7, WAV im Referenz-Repo) als Gegenprobe | Frequenzen und Längen zusätzlich am Klang belegt | Voraussetzung: Vorlage `dosbox-aufnahme.md` um Tonaufnahme erweitern (bisher nur Bild und Video, Agent hört nichts) und Auswerter für Frequenz/Dauer schreiben; DOSBox-Lautsprecher ist selbst emuliert |
| C: nur Aufnahme vergleichen | kein Emulatorskript | nicht bitgleich, schwer zu automatisieren |

Empfehlung: **A** (B nur, wenn Sitzung 7 ohnehin läuft).

**R5-D3 – Restlücken – entschieden: A (Nutzer 11.12.2026).** Problem: `s5_60` (Feld nach dem Todesbild) ist ohne Befund am Remake offen, Ursache unbekannte Reste von Schild/Repulser aus Runde 1
(`analyse/bildvergleich-s5.md` §2); Maus-Zielwahl und Zuordnung der Todesexplosionen wurden in Sitzung 5 nicht aufgenommen (#260);
der Blitz ist nicht nachstellbar, weil die Vorgeschichte fehlt (mehr als 20 nicht aufgenommene Schüsse, 11 Videos nicht abgelegt; §6).

| Option | Vorteil | Nachteil |
|---|---|---|
| A: DOSBox-Sitzung 7 (automatisch) für die Lücken, danach eine Bildvergleich-Spur | Beleg aus dem Original | Aufnahmezeit, zweite Welle; Voraussetzung: bekannter Ausgangsbestand (Spielstand) und vollständig abgelegte Vorgeschichte, sonst bleibt dieselbe Lücke |
| B: Analyse aus dem Disassembly ohne Aufnahme, Bildvergleich nur, wo Bilder schon da sind | keine Aufnahme | Maus-Zielwahl ohne Bild |
| C: als `[APPROX]`/bekannte Lücke dokumentieren | kein Aufwand | Originaltreue unvollständig |

Empfehlung: **A**.

### Ablauf (Plan Leitstelle 11.12.2026)

Welle 1 und DOSBox-Sitzung 7 laufen parallel; Welle 2 startet nach Ablage der Sitzung 7. Regeln wie Runde 4: Base aktueller `main`
(tatsächlichen SHA in den Draft-PR), reproduzieren → roter Test → grün, `[ORIGINAL]`/`[APPROX]`, höchstens drei Fortsetzungen je Spur,
Originalmaterial (auch Tonaufnahmen) nur in Schutzordnern bzw. im Referenz-Repo (`AGENTS.md` §2.1).

| Schritt | Inhalt | Voraussetzung |
|---|---|---|
| Welle 1 | Spur `ton` | Go Nutzer |
| Sitzung 7 | DOSBox-Aufnahme `runde-1`, Sitzung 7, automatisch (lokale Sitzung, `docs/vorlagen/dosbox-aufnahme.md`) | Go Nutzer, Start durch den Nutzer |
| Welle 2 | Spur `abgleich-s7` (Bildvergleich und Gegenprobe Ton) | Merge `ton`, Ablage Sitzung 7 |
| Nebenspur | `abdeckung` Teile 1–3 (Draft-PR #183 übernehmen, Nutzer 11.12.2026: B) | Go Nutzer (gilt für Teile 1–4) |
| Rundenende | P3-Lauf `p3-runde-5` (#291, #302, #305, #306, #320, #325) | Welle 2 (inkl. #321), Go Nutzer |
| Nebenspur | `abdeckung` Teil 4 (Schlusslauf, einzelner Folgeteil, Branch `paket/abdeckung-schluss`, mit #314) | Merge `p3-runde-5` (beide PRs) |
| Rundenende | Gesamtabschluss | Merge `abdeckung` Teil 4 |

### Welle 1

#### Spur `ton` – Tonfolgen und Ausgabe (R5-D2 = B)

- **Ziel:** Jeder Ton des Originals entsteht im Remake als gleiche Folge von Tonbefehlen; der Desktop gibt sie als Rechteckwelle aus.
  Ton-Optionen wie im Original: „Effect“ (`DS:E8B3`, `RoundSettings.Sound`/`TurnSettings.Sound`) und „Flying“ (`DS:E8B2`, Flugton nur bei
  beiden an, `runde.md` §5; bisher nur in `Save/SaveGlobals.cs`), Voreinstellung Effect ON, Flying OFF (`anforderungen/bildschirme.md` B2a).
- **Ereignismodell:** Ein Ton ist **kein** Paar aus Frequenz und Dauer: er läuft von `Sound(Hz)` bis zum nächsten `Sound` oder `NoSound`,
  dazwischen liegen `Delay(ms)` und Zeichenzeit (Flug: `Sound(600 − 2·iy)` je Schritt, `runde.md` §5). Core gibt deshalb die
  **Befehlsfolge** `Sound(Hz)` / `NoSound` / `Delay(ms)` aus (wie die Probe sie mitschreibt); Dauern rechnet erst die Ausgabe. `Delay` ist
  im Original kein festes Millisekundenmaß (`DelayCnt` `DS:EC44` sättigt, `re-grundlagen.md` §5); Abspieldauer im Desktop = ms
  (`[APPROX]`).
- **Architektur (`AGENTS.md` §4):** Core definiert den Befehlstyp selbst (`Core/Sound/*`) und kennt `Audio` nicht. `Audio` bekommt eine
  Referenz auf `Core` und übersetzt die Befehlsfolge in PCM; der vorhandene `Tone` wird dabei ersetzt oder zum Ausgabetyp von `Audio`.
  Nur der Desktop kennt `Audio`. Neue Projektreferenz `Audio → Core` (in `BombRedone.Audio.csproj`) ist erlaubt; die Pfeilliste in
  `AGENTS.md` §4 ergänzt die Leitstelle mit dem Merge.
- **Inhalt:** Probe `tools/reverse-engineering/ton.py` (Emulator wie `computer.py`/`speichern.py`): `Crt.Sound` `11F8:02C7` (Hz aus dem
  Argument), `Crt.NoSound` `11F8:02F4` und `Crt.Delay` `11F8:029C` (ms) mitschreiben statt überspringen, je Aufrufstelle; Verzeichnis
  aller 105 `Sound`-Aufrufe nach Ereignis (Menü, Winkel/Kraft, Flug, Einschlag je Waffe, Laser, Tod, Blitz, Einkauf, …) und **je Stelle
  ihre Bedingung** (Effect, Flying, keine) in `docs/analyse/ton.md`. Dass alle Stellen an `DS:E8B3` hängen, ist eine Annahme, die die
  Probe prüft (Sitzung 1: im Titel kein Ton gehört). `BombRedone.Audio`: PCM-Puffer (Rechteckwelle, deterministisch; Klangfarbe
  `[APPROX]`). Desktop: Ausgabe über MonoGame (`DynamicSoundEffectInstance` o. ä.), Menü „Sound Options“ (B2a: zwei Zeilen Effect/Flying,
  Bilder `00011`–`00014`). Auswerter `tools/reverse-engineering/ton_wav.py` für Welle 2: Frequenzfolge und Reihenfolge der Töne aus einer
  WAV, toleriert führende und endende Stille.
- **Teile:** 1. Probe und Verzeichnis (`ton.md`); 2. Befehlsfolgen in Core, bitgleich zur Probe; 3. Synthese in `Audio`; 4. Weitergabe an
  den Desktop, Ausgabe und „Sound Options“; 5. WAV-Auswerter (synthetisch getestet).
- **Dateien:** `tools/reverse-engineering/ton*.py` (neu), `docs/analyse/ton.md` (neu), `docs/analyse/README.md` (Eintrag),
  `docs/anforderungen/menue.md` (Sound Options), `src/BombRedone.Audio/**`, `tests/BombRedone.Audio.Tests/**`, `src/BombRedone.Core/Sound/*`
  (neu), `tests/BombRedone.Core.Tests/Sound/*` (neu), UI `UI/Screens/SoundOptions*` (neu) mit Tests `tests/BombRedone.UI.Tests/**/SoundOptions*`,
  `src/BombRedone.Desktop/*`. **Minimal, Begründung im PR:** Aufrufstellen und Einstellungen in `Core/Turn/*` (Winkel/Kraft,
  `TurnTypes.cs`, `TurnSession.cs`), `Core/Shot/*`, `Core/Round/*`, `Core/Computer/*`, `Core/Economy/*`, `Core/Save/*` (Flying aus dem
  Spielstand); Weitergabe der Befehle in `UI/Screens/PlayfieldTurnScreen.cs`, `PlayfieldRoundScreen.cs`, `PlayfieldTurnDriver.cs`,
  `MenuScreen.cs` samt deren Tests (nur neue Fälle).
- **Abnahme:** (1) je Ereignisart die Befehlsfolge bitgleich zur Probe samt `RandSeed`, für Effect/Flying an und aus (je Stelle wie im
  Verzeichnis; aus = Ablauf wie bisher); (2) alle 105 Aufrufstellen zugeordnet oder begründet offen; (3) Synthese: Puffer für feste Folgen
  bytegleich zu erwarteten Werten (synthetisch); (4) „Sound Options“ pixelgleich zu den Bildern B2a; Desktop: Ton hörbar, abschaltbar;
  (5) WAV-Auswerter erkennt synthetische Folgen samt Stille am Rand; (6) `tools/pruefen.sh --schnell` grün mit Originaldaten.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

### DOSBox-Sitzung 7 (R5-D2 = B, R5-D3 = A)

Plan und Blöcke in `docs/vorlagen/dosbox-aufnahme.md` („Sitzung 7“). Ablage im Referenz-Repo durch den Aufnahme-Agenten (P-0912);
Issue „DOSBox-Aufnahme runde-1, Sitzung 7: abgelegt“. #260 schließt die Leitstelle danach.

**Vorher (Leitstelle, eigener PR mit `tools/originalschutz-selbsttest.sh`):** Tonaufnahmen schützen und abrufbar machen – Schutzordner
`ton/` in `AGENTS.md` §2.1 und `.gitignore`, `.wav` in `GUARDED_SUFFIXES` (`.github/scripts/originalschutz_pruefen.py`),
`tools/claude/fetch-reference.sh ton`, `docs/originaldateien.md`. Sitzung 7 startet erst nach diesem Merge.

### Welle 2 (nach Ablage der Sitzung 7; Teil Ton zusätzlich nach Merge von `ton`)

#### Spur `abgleich-s7` – Bildvergleich und Gegenprobe Ton

- **Ziel:** Restlücken aus Sitzung 5 schließen und die Tonfolgen gegen die Aufnahme belegen.
- **Inhalt:** (a) Ton: Auswerter `ton_wav.py` auf die WAV-Aufnahmen der Sitzung 7 anwenden, Frequenzfolge und Reihenfolge gegen die
  Befehlsfolge aus Core vergleichen (Frequenztoleranz aus PIT-Teiler `1234DDh / Hz` und Abtastrate; Dauern nur grob, da Zeichenzeit und
  `DelayCnt` unter DOSBox nicht belegt sind); (b) Bildvergleich der Sitzung-7-Bilder und -Videos wie
  `bilder-s5`: Partie mit bekanntem Schild (`s5_60`-Fall), Blitz mit vollständiger Vorgeschichte, Lenkung (Kopfzeilen, Lenkspuren, Men),
  Maus-Zielwahl (Panzer und Name in der Leiste; Klick auf den Namen ohne eigenen Fall, R3-G2/#207), Zuordnung der Todesexplosionen.
- **Dateien:** Tests `tests/**/*S7*` (neu), Bericht `docs/analyse/bildvergleich-s7.md` (neu), `docs/analyse/README.md` (Eintrag), Abschnitt „Gegenprobe“ in `docs/analyse/ton.md`;
  Fixes in den Dateien der Befunde mit rotem Test (Begründung im PR).
- **Teile:** 1. Bildvergleich (startet nach Ablage der Sitzung 7); 2. Gegenprobe Ton (nach Merge von `ton`).
- **Abnahme:** je abgelegtem Bild bzw. Video ein Test (pixelgleich oder begründete Abweichung mit `[APPROX]`/Issue); als „offen“ oder
  „unsicher“ vermerkte Blöcke mit Issue; je aufgenommenem Ton Frequenzfolge und Reihenfolge wie aus Core; jeder Befund mit rotem Test; `tools/pruefen.sh --schnell` grün mit Originaldaten.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

### Nebenspur `abdeckung` – Abdeckungsüberblick BOMB.EXE/BOMB.OVR (Draft-PR #183; Nutzer 11.12.2026: B)

- **Ziel:** Aktueller Überblick, welche Teile von `BOMB.EXE`/`BOMB.OVR` im Remake belegt, angenähert oder offen sind – Grundlage für den
  Gesamtabschluss nach Runde 5 und die Abschlussprüfung vor v1.0 (`docs/prozess/anhang.md` C).
- **Übernahme:** Vor dem Go schreibt die Leitstelle in #183 einen Übergabekommentar (`docs/handoffs/VORLAGE.md`, Head `aa1341b`,
  `Bearbeiter: frei`, Übernahme durch Spur `abdeckung`). Die Spur prüft Head = `aa1341b`, legt wie jede Spur `paket/abdeckung` von aktuellem
  `main` an und übernimmt die Dateien von #183 per `git checkout aa1341b -- <dateien>` (kein Rebase des alten Branches, kein Force-Push); für die gemeinsamen
  `docs/analyse/README.md` und `tools/reverse-engineering/README.md` nur die Zeile bzw. den Abschnitt aus #183 auf den aktuellen Stand
  anwenden, nicht die ganze Datei.
  #183 bleibt Draft; die Leitstelle schließt ihn mit Verweis, wenn der PR der Spur gemergt ist.
- **Inhalt:** `funktionskarte.py`, `markerliste.py`, `abdeckung_grafik.py` gegen den aktuellen Stand laufen lassen (seit 26.11. neue
  `[ORIGINAL]`/`[APPROX]` aus Runden 3/4); Restliste `docs/analyse/restliste-v1.md` und Klassen neu (`markerliste.py --write`); rote und graue
  Bereiche den offenen Punkten zuordnen (Runde 5 `ton`/`abgleich-s7`, bekannte Restlücken, nicht geplant). **Keine Texte aus dem Original
  in Ergebnisdateien** (`AGENTS.md` §2.1; Review #301 P1): die Spalte „Hinweis“ in `abdeckung.html` und alle übrigen Ausgaben nennen nur
  Adresse, Größe, Aufrufer und Fundstelle im Remake, keine Zeichenketten aus `BOMB.EXE`/`BOMB.OVR`; die Vorlage
  `docs/vorlagen/abdeckung-grafik.md` wird entsprechend geändert (Schritt 6 „kurze Texte“ streichen), dazu Modell (Opus), Schreibmodus
  (`--write` für die Restliste) und Stand (aktueller Base-SHA statt `af4ad17`) in Vorlage, README und HTML nachziehen.
- **Teile:** 1. Übernahme, Werkzeuge lauffähig, Originaltexte aus den Ausgaben entfernt; 2. Neu erzeugen, Restliste und Klassen
  aktualisieren; 3. Zuordnung der offenen Bereiche, Bericht im README des Überblicks – damit PR fertig und Review; 4. **Schlusslauf** nach
  Merge von `abgleich-s7` und `p3-runde-5` – zuletzt, da `p3-runde-5` Quelltext und `bombre.py` ändert; einzelner Folgeteil, Branch `paket/abdeckung-schluss`, eigener kleiner PR und Statuseintrag, das Go der Spur gilt
  auch für diesen Teil: Werkzeuge erneut laufen lassen, Ergebnis und Zuordnung auf den Stand
  am Rundenende bringen (Grundlage für den Gesamtabschluss).
- **Dateien:** die 11 Dateien von #183 (`docs/analyse/abdeckung-grafik/*`, `docs/analyse/restliste-v1.md`, `docs/analyse/restliste-v1-klassen.csv`,
  `tools/reverse-engineering/{funktionskarte,markerliste,abdeckung_grafik}.py`, `tools/reverse-engineering/README.md` (Abschnitt),
  `docs/vorlagen/abdeckung-grafik.md` – neue Vorlage, hier ausnahmsweise die Spur) sowie eine eigene Zeile in `docs/analyse/README.md`
  (gemeinsam mit `ton` und `abgleich-s7`, je eine eigene Zeile; wer später mergt, rebased). Kein C#-Code; Marker im Quelltext nur lesen.
- **Abnahme:** (1) Werkzeuge deterministisch (zweimal hintereinander gleicher Inhalt; das Erzeugungsdatum ist ausgenommen oder kommt
  aus dem Base-Commit); (2) Summe der Farben = Summe der Funktionsgrößen der Karte (Ausgabe „Probe“ wahr), nicht erfasste Bytes von
  `BOMB.EXE`/`BOMB.OVR` im Bericht benannt;
  (3) Stichprobe je Farbe gegen Quelltext und Disassembly im Bericht; (4) **Probe auf Originaltexte:** jeder maximale Lauf aus druckbaren
  Zeichen (getrennt an Trennzeichen der Ausgabe wie Komma, Tabulator, Tags) mit mindestens 8 Zeichen aus allen eingecheckten Ergebnisdateien (`docs/analyse/abdeckung-grafik/*`, `restliste-v1*`) in
  `BOMB.EXE`/`BOMB.OVR` (cp437) suchen – 0 Treffer oder jeder Treffer einzeln als eigenes Wort begründet, Befehl und Ergebnis im PR; (5) Originalschutz grün; `tools/pruefen.sh --schnell` grün
  (keine Codeänderung, nur Nachweis).
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen. Läuft parallel zu `ton`; gemeinsam nur
  `docs/analyse/README.md` (s. o.).

### Rundenende: Spur `p3-runde-5` – gesammelte P3 (Plan Leitstelle 13.12.2026)

- **Inhalt Teil 1 (Branch `paket/p3-runde-5`, eigener PR):** #291 (Leerzeile in `SaveSessionTests`), #305 (`docs/analyse/ton.md` §1:
  Laser-Delays beim Aufladen bleiben ohne Ton), #306 (`bombre.far_calls` ohne Überlappung korrigieren, 108 statt 105 `Sound`-Aufrufe in
  `docs/analyse/re-grundlagen.md` §5; vorher/nachher alle Zählungen von `bombre.py` vergleichen – nur die `Sound`-Zahl darf sich ändern –
  und `tools/reverse-engineering/ton.py` (Prüftext T1 mit 105) sowie `ton.md` §1 stimmig halten), #320 (Obergrenze mit `Assert.Fail` für
  **alle** `while (NextWait())` ohne Grenze in `PlayfieldS5Session` – auch `Shoot`; in `ton.md` §10.1 die Toleranzen 3 % und 6 % aus
  PIT-Teiler und Abtastrate herleiten und die Abweichung vom Plan „Dauern nicht verglichen“ nennen), #325 (Blitz in `PlayfieldLightningS7SessionTests`: Bolzenpixel ⊂ Remake-Pfade und Bolzenzahl je Blitz für beide
  Blitze festhalten; Waffenwechsel in `bildvergleich-s7.md` §5 vollständig beschreiben).
- **Inhalt Teil 2 (Branch `paket/p3-runde-5-desktop`, eigener PR):** #302 in zwei Schritten. **A:** `FolderSaveStorage` gegen einen temporären
  Ordner testen (Schreiben, Lesen, Liste, Fehlerfälle wie SP-R3). **B:** Ablauf Speichern, Beenden, Laden, Fortsetzen und F10/Esc aus
  `DesktopGame` in eine Klasse ohne MonoGame-Typen verschieben (Eingabe, Zeit und Ordner von außen) und mit simulierter Eingabe testen;
  Verhaltensgleichheit im PR belegen (Methoden unverändert verschoben, Diff mit `--color-moved`). Gelingt B nicht ohne Verhaltensänderung:
  nur A, `Refs #302` statt `Fixes #302` und Rest-Issue; Entscheidung über den Rest legt die Leitstelle dem Nutzer vor (`AGENTS.md` §2.10).
- **Belege:** je Befund roter Test bzw. Mutation vor dem Fix; reine Doku: Beleg im PR; Formatfehler (#291): Diff genügt. `Fixes #<nr>` im PR-Text.
  Nicht enthalten: #314 (Teil 4 von `abdeckung`), #312 und #318 Nr. 2 (brauchen Aufnahmen; Leitstelle entscheidet am Rundenende).
- **Branch / Base:** beide von `main` nach Merge dieses Plans (#321 ist gemergt); Teil 2 nach Teil 1 oder parallel (keine gemeinsamen Dateien
  außer „Status p3-runde-5“).
- **Dateien Teil 1:** `tests/BombRedone.Core.Tests/Save/SaveSessionTests.cs`, `tests/BombRedone.UI.Tests/Screens/PlayfieldS5Session.cs`,
  `tests/BombRedone.UI.Tests/Screens/PlayfieldLightningS7SessionTests.cs`, `docs/analyse/bildvergleich-s7.md`,
  `docs/analyse/ton.md`, `docs/analyse/re-grundlagen.md`, `tools/reverse-engineering/bombre.py`, `tools/reverse-engineering/ton.py` (nur der
  Prüftext T1). **Dateien Teil 2:** `src/BombRedone.Desktop/*`, neues Testprojekt `tests/BombRedone.Desktop.Tests/` samt Eintrag in
  `BombRedone.slnx` (gemeinsame Datei, Begründung im PR; mindestens ein Test, `AGENTS.md` §5; Verweis Desktop.Tests → Desktop ist erlaubt).
  Beide: in `docs/arbeitspakete.md` nur „Status p3-runde-5“.
- **Abnahme:** jeder Befund belegt (s. o.); Teil 1 `tools/pruefen.sh --schnell` mit Originaldaten; Teil 2 alle drei Läufe (neues Testprojekt) und
  das Testprojekt läuft in `tools/pruefen.sh` und in der CI; alle Bild-, Video- und Probetests unverändert grün.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen. Startet nach Go des Nutzers.

### Zuständigkeit für gemeinsame Dateien (Runde 5)

- `AGENTS.md`, `CLAUDE.md`, `docs/prozess/*`, `docs/vorlagen/*` (außer der neuen `abdeckung-grafik.md`, Spur `abdeckung`),
  `docs/entscheidungen.md`, `docs/originaldateien.md`, `tools/pruefen*.sh`, `tools/originalschutz-selbsttest.sh`, `tools/claude/*`,
  `.gitignore`, `.github/*`, `tests/**/Support/`: allein die Leitstelle.
- Welle 1: Bereiche unter „Dateien“ nur `ton`; Welle 2 nur `abgleich-s7`; Nebenspur nur `abdeckung`; Rundenende nur `p3-runde-5`.
- `docs/arbeitspakete.md`: jede Spur nur ihr eigener Statusabschnitt.

### Übernommenes und Aufräumen

- #291 (P3, Leerzeile im Test) kommt in den P3-Lauf der Runde 5.
- Issues „DOSBox-Aufnahme … abgelegt“ #89, #120, #121, #184, #250, #252: am 11.12.2026 mit Beleg je Issue geschlossen (Leitstelle);
  #260 (Sitzung 5 C/D: abgelegt) am 12.12.2026 nach Sitzung 7 geschlossen; #307 und #317 nach Auswertung (`abgleich-s7`, #310, #321) am 13.12.2026 geschlossen.
- Draft-PR #183 (`prozess/abdeckung-grafik`, 26.11.2026): Nutzer 11.12.2026 = B, Nebenspur `abdeckung` (oben).

### Status

- 11.12.2026: Runde 4 archiviert; Entwurf Runde 5 (Leitstelle).
- 11.12.2026: R5-D1 = A, R5-D2 = B, R5-D3 = A (Nutzer). Welle 1 `ton`, DOSBox-Sitzung 7 und Welle 2 `abgleich-s7` geplant (Leitstelle).
- 11.12.2026: Plan gemergt (#294, Review #295). Schutz der Tonaufnahmen (`ton/`, `.wav`) per Leitstellen-PR; Sitzung 7 erst danach.
- 11.12.2026: Sitzung 7 Block A abgelegt (bomb-referenz#23, #307; ohne eigene WAV für Einkauf, Titel/Menü, Tod und Wertung getrennt, Baby Missile – gibt es nicht, ersetzt durch Incinerator). B–D blockiert (kein Geld für Einkäufe), E nicht gewählt. R5-D4 = A (Nutzer 11.12.2026): Vorlauf-Stand laden, Vorlage angepasst. Go Nutzer 11.12.2026 22:28 für `abdeckung` und Welle 2 (`abgleich-s7` Teil 2 sofort, Teil 1 nach B–E).
- 14.12.2026 (Leitstelle): `abdeckung` Teil 4 gemergt (#332, Review #333); Runde 5 abgeschlossen und archiviert, Entwurf Runde 6.

### Status ton

- 11.12.2026: geplant.
- 11.12.2026: begonnen (Claude Code, geplanter Lauf), Branch `paket/ton`, Base `121f089`, PR #299.
- 11.12.2026: Teil 1 (Probe, Verzeichnis: 108 Tonstellen) und Teil 2 (Befehlsfolgen in Core, 51 Fälle bitgleich) fertig.
- 11.12.2026: Teil 3 (Synthese `SpeakerSynth` in `Audio`, `Tone` ersetzt) fertig.
- 11.12.2026: Teil 4 (Sound Options pixelgleich zu s2_02–s2_04, Weitergabe an den Desktop, MonoGame-Ausgabe) fertig.
- 11.12.2026: Teil 5 (WAV-Auswerter `ton_wav.py`, Selbsttest synthetisch) fertig; Spur fertig, Review offen (PR #299).

### Status abgleich-s7

- 11.12.2026: geplant (Welle 2).
- 11.12.2026: begonnen mit Teil 2 (Claude Code, geplanter Lauf), Branch `paket/abgleich-s7`, Base `b8628b2`; Teil 1 offen, wartet auf Sitzung 7 B–E.
- 11.12.2026: Teil 2 (Gegenprobe Ton) fertig: keine Abweichung gegen Core (`ton.md` §10), PR #310 (Draft). Teil 1 offen, wartet auf Sitzung 7 B–E.
- 12.12.2026: Teil 1 (Bildvergleich B–E) fertig: 55 von 73 Bildern und 27 von 31 Videos gleich, kein Befund gegen Core; Zweifel aus #317 geklärt; Restlücken (E ab Videobild 1001, Vorlauf- und Optionsbilder) #318. Spur fertig, Review offen (PR #310).
- 13.12.2026: Folgeteil #318 Nr. 1 (Block E ab Videobild 1001) begonnen (Claude Code, Fortsetzung 1), Branch `fix/s7-block-e`, Base `ebbb178`.
- 13.12.2026: #318 Nr. 1 erledigt: Menschen schießen in E den Lead Ball (Waffenleiste), nicht den Incinerator; damit passen `s7_113`–`s7_116`, `s7_119` (Blitz) und die Wertung `s7_117`/`s7_118`; kein Befund gegen Core. Review offen (PR #321).

### Status abdeckung

- 11.12.2026: geplant (Übernahme von #183; Nutzer 11.12.2026: B). Go für `ton` und DOSBox-Sitzung 7 am selben Tag (Nutzer).
- 11.12.2026: begonnen (Claude Code, geplanter Lauf), Branch `paket/abdeckung`, Base `b8628b2`, PR #309; #183 übernommen (Head `aa1341b`).
- 11.12.2026: Teile 1–3 fertig (Werkzeuge ohne Originaltexte, Restliste A084–A127, Zuordnung rot/grau im README); Review offen (PR #309). Teil 4 nach Merge `abgleich-s7`.
- 13.12.2026: Teil 4 (Schlusslauf) begonnen (Claude Code, geplanter Lauf), Branch `paket/abdeckung-schluss`, Base `f1b025a`.
- 13.12.2026: Teil 4 fertig: Stand `f1b025a`, Farben unverändert (#327 ohne Auswirkung auf die Karte), Zuordnung auf Rundenende, #314 erledigt (Textprobe 0 Treffer ohne Begründung); Review offen (PR #332).
- 14.12.2026: Fixlauf zu Review #333 (P2-1, P3-1): O3:2508/Dialog Add als offene Lücke „Statistik Spieler/Team, Dialog Add“ (Entscheidung Nutzer), A065 zutreffend; Farben unverändert. Delta-Prüfung Leitstelle offen.

### Status p3-runde-5

- 13.12.2026: geplant (Leitstelle).
- 13.12.2026: Teil 1 begonnen (Claude Code, geplanter Lauf), Branch `paket/p3-runde-5`, Base `01826dc`.
- 13.12.2026: Teil 1 fertig (#291, #305, #306, #320, #325), PR #327; Review offen.
- 13.12.2026: Teil 2 begonnen (Claude Code, geplanter Lauf), Branch `paket/p3-runde-5-desktop`, Base `01826dc`.
- 13.12.2026: Teil 2 fertig (A und B, `Fixes #302`): Testprojekt `BombRedone.Desktop.Tests`, Ablauf in `GameFlow`; Review offen (PR #328).
