# Runde 3 – spielbare Partie Mensch gegen Mensch (Plan 15.11.2026, abgeschlossen 29.11.2026)

Daten laut Überschrift der Base: R3-D1/D2 entschieden 15.11.2026, Go Welle 1 15.11.2026; Welle 1 gemergt 16.11.2026; Folgespuren
geplant 29.11.2026, R3-D3/D4 entschieden 29.11.2026. Die Statuszeile „29.11.2026 (Leitstelle): Review #202 ja …“ unter `p3-runde-3b`
kam beim Archivieren hinzu.

| Ergebnis | Stand |
|---|---|
| Welle 1 | `waffen` #147 (Review #162), `zug` #148 (#154), `spielfolge` #149 (#150) – gemergt 16.11.2026 |
| Welle 2 | `runde` #170 (#171) – gemergt 16.11.2026; `p3-runde-3` #180 (#181) vorgezogen |
| Folgespuren Sitzung 4 (R3-D3 = B, R3-D4 = A) | `bilder-s4-feld` #190 (#192), `bilder-s4-zug` #191 (#193), `p3-runde-3b` #201 (#202) – gemergt 29.11.2026 |
| Gesamtreview (Codex) | `reviews/2026-11-29-gesamtreview-runde-3.md` (#204): nein an `773e3c3` – R3-G1 (#205, P2), R3-G2 (#206, P3); Fix #207, Delta geprüft durch Leitstelle, gemergt |
| DOSBox-Aufnahme `runde-1` | Sitzung 4 Punkte 1–5 (bomb-referenz #13, #14, #15); Rest → Sitzung 5 |

**In Runde 4 übernommen:** #203 (P3), #102 (Hinweis); Sitzung 5: Punkte 6–13 von Sitzung 4 (Bildvergleich Krater, Erdrutsch, Waffen,
Laser, MIRV, Lenkung, Tod, Blitz, Wertung nach Toten; Spielstände Nr. 2–8), Hintergrund None neu (`s4_14` zeigt Sky), Wand NO links bei
Wind < 0; Klick auf den Namen in der Leiste der Maus-Zielwahl ohne eigenen Fall (#207); `[APPROX]`: Takt der Palettenrotation (R3-D4),
`MaxFrameMs` 100 ms, Spurpunkt/Erdrutsch jenseits 64000 Byte, 15 ms je Flugtick, DAC 0..15 Grundpalette. Runde 4: Computer
(`analyse/runde.md` §6.5, offen §6.6), Speichern und Laden (`tws-abgleich` zuerst, nach Sitzung 5), Ton (E5).

## Plan und Status (Stand Rundenende)

Runde 2 abgeschlossen: [archiv/runde-2.md](runde-2.md). Grundlagen: [analyse/runde.md](../analyse/runde.md) (Spielfolge §1,
Rundenbeginn §2, Waffen §5, Zug und Eingaben §6), [analyse/feld.md](../analyse/feld.md) (Probe, Bildvergleich),
[anforderungen/wertung-einkauf.md](../anforderungen/wertung-einkauf.md). Übernommen: #71 (R2-D4 = A), #39, #102 (Hinweis), #140, #141,
Sitzung 4 und Restlücken (unten).

Regeln wie Runde 2: Base aktueller `main` (bei Planung `aec025a`; tatsächlichen SHA in den Draft-PR), reproduzieren → roter Test →
grün, `[ORIGINAL]`/`[APPROX]`, höchstens drei Fortsetzungen je Spur, Originalmaterial nur in Schutzordnern (`AGENTS.md` §2.1).
Pascal-`=` auf Real48 nur über `Real48.PascalEquals` (#96); Abnahme ist die Probe gegen den Originalcode bzw. das Bild, nicht
`runde.py befunde` allein (#102). Zufall nur über die eine `TurboPascalRandom`-Instanz, Aufrufreihenfolge wie im Original.
Erstreview je Spur: Claude Opus 5.5, frische Sitzung; Gesamtreview am Rundenende: ChatGPT/Codex (`prozess/anhang.md` C).

### Entscheidungen der Runde (Vorlage Leitstelle; R3-D1, R3-D2 entschieden vom Nutzer 15.11.2026: wie empfohlen)

**R3-D1 – Umfang der Runde – entschieden: A (Nutzer 15.11.2026).** Problem: R2-D1 hat „spielbare Runde und Waffen“ nach Runde 3 gelegt; dazu gehören Zug, 18 Waffen samt
Lenkung, Tod und Rundenende, die Spielfolge mit Wertung und Einkauf, sieben Computerarten (`runde.md` §6.5) und Speichern/Laden.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Partie Mensch gegen Mensch vom Titel bis zum Endergebnis: Zug mit Tastatur und Maus, alle Waffen samt Laser, MIRV, Lenkung und Abwehr, Tod, Blitz, Rundenende, Spielfolge mit Wertung, Einkauf und #71; Computer und Speichern/Laden in Runde 4 | erste vollständig spielbare Fassung, jeder Baustein per Probe prüfbar | Computer fehlen noch; vier Spuren |
| B: A + alle Computerarten | Partie wie im Original | Computer hängen an Schussprotokoll und Sichtlinien (§6.6 offen); zu groß für eine Runde |
| C: A ohne Laser, MIRV und Lenkung (nur ballistische Waffen) | kleinere Spur `waffen` | Zug und Zielwahl müssten in Runde 4 erneut angefasst werden |
| D: A + Speichern (Autosave, Dialog `O3:46DE`) und Laden | Spielstände im Kreis prüfbar (R1-D3: Schreiben „später“) | Stände Nr. 2–8 fehlen noch (Sitzung 4); größerer Spielfolge-Teil |

Empfehlung: **A**; Computer, Speichern und Laden in Runde 4.

**R3-D2 – Abnahme, solange Sitzung 4 fehlt – entschieden: A (Nutzer 15.11.2026).** Problem: Für Hintergründe, Wandarten, Waffen, Tod, Laser, MIRV und die Stände Nr. 2–8
gibt es noch keine Bilder; Sitzung 4 macht der Nutzer.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: wie R2-D7/D9/D10 – Spuren sofort nach Go, Abnahme bitgleich gegen die Probe (8086-Emulator mit Graph und Treiber); Bildvergleich und Abgleich der Stände als Folgespuren nach Sitzung 4 | Runde läuft unabhängig von der Aufnahme, in Runde 2 bewährt | Bilder bestätigen erst nachträglich; Folgespuren |
| B: erst Sitzung 4, dann alle Spuren | gleich gegen Bilder prüfbar | Runde wartet auf den Nutzer |
| C: Spuren ohne Probe nach `runde.md`, Bildbezogenes `[APPROX]` | schnell | Lesefehler der Analyse bleiben unentdeckt (#102) |

Empfehlung: **A**.

### DOSBox-Aufnahme `runde-1`, Sitzung 4 (Nutzer, parallel zu Welle 1)

Schrittliste in [vorlagen/dosbox-aufnahme.md](../vorlagen/dosbox-aufnahme.md) „Sitzung 4“ – übernommen aus „Restlücken Welle 2“ (Archiv
Runde 2), `analyse/runde.md` §7 Nr. 1–11 (Nr. 8–10 jetzt fällig) und `formate/spielstand.md` „Benötigte Originalstände“ Nr. 2–8,
ergänzt um Zug, Panzerinfo, Zielwahl, MIRV-Dialog, Wertung nach Toten. Kurzaufruf (Modell Claude Sonnet 5.5):

> Repo kaaasi/bomb-redone. Arbeite nach `docs/vorlagen/dosbox-aufnahme.md`. Aufnahme: `runde-1`, Sitzung 4.

### Welle 1 (parallel, eigenes Go) – gemergt 16.11.2026: #147, #148, #149

Integrationsfolge: `waffen` → `zug` → `spielfolge`. Gemeinsame Dateien: Abschnitt „Zuständigkeit“ unten.

#### Spur `waffen` – alle Waffen, Lenkung, Abwehr (R3-D1 = A)

- **Inhalt:** `Core/Shot` nach `runde.md` §5: Abschuss §5.1 (Bestand − 1, Herb/Vick − 1), Sprengwaffen {1, 2, 3, 4, 7, 11} mit
  Radien §5.5 (Baby Missile vorhanden), CRI, Sonic Blaster, Dirt, Xplosive Dirt §5.7 (dafür BGI-`Circle` `0E26:11EA` vollständig
  statt nur Radius 1), Laser §5.10 samt Aufladebild, MIRV §5.11 (Muster und Detonation als Eingabe; Dialog in `zug`, Vorzeichen bei
  Muster 3/4 per Probe klären, §5.13), Lenkung Herb/Vick §5.12 G1 (Ziel als Eingabe), Abwehr Schild/Inertia/Repulser in `O10:0000`
  (Q11) vollständig. **Bestand** (Review #145 P2-1): `waffen` legt Bestand, Lenk- und Abwehrwerte im Panzer (`PlayfieldTank`) an, samt
  Übertrag aus dem Konto beim Rundenbeginn und zurück beim Rundenende über die vorhandene öffentliche API von `PlayerAccount`
  (unverändert) und Lesezugriff; `zug` und `spielfolge` nutzen nur diese API. `bombtool render playfield --shot` mit Waffe, Muster, Detonation, Lenkung, Ziel.
- **Probe:** `feld_schuss.py` um Waffe, Muster, Lenkung, Ziel und Abwehr erweitern (Originalcode `O4:01B7`, `O4:3426`, `O4:13D4`,
  `O6`, `O10:0000`); `0E26`-Graph mit emuliert wie in Runde 2.
- **Teile:** 1. Probe für alle Waffen; 2. Sprengwaffen, Dirt, Xplosive Dirt, `Circle`; 3. CRI, Sonic, Abwehr; 4. Laser; 5. MIRV,
  Lenkung; 6. Darstellung (`PlayfieldShotScreen`) und `bombtool`.
- **Dateien:** `src/BombRedone.Core/Shot/*`, `src/BombRedone.Core/Playfield/*` (außer `RoundSequence.cs`), `src/BombRedone.Core/Graphics/*`,
  `src/BombRedone.Core/Numerics/*` (nur neue Einsprünge), `tests/BombRedone.Core.Tests/{Shot,Graphics,Numerics}/*`,
  `tests/BombRedone.Core.Tests/Playfield/*` (außer `RoundSequence*`), `src/BombRedone.UI/Screens/PlayfieldShot*`,
  `tests/BombRedone.UI.Tests/Screens/PlayfieldShot*`, `src/BombRedone.Tools/RenderCommand.cs`, `tests/BombRedone.UI.Tests/Tools/Render*`,
  `tools/reverse-engineering/feld*`, `tools/reverse-engineering/real48.py` (nur neue Einsprünge), `docs/analyse/feld.md`,
  `docs/analyse/runde.md` (nur §5, Korrekturen mit Beleg).
- **Abnahme:** je Waffe 0..17 bitgleich zur Probe (Feld, Hintergrund, DAC, Sätze, `RandSeed`) in festen Fällen je Wandart, mit und ohne
  Ton; Laser durch Gelände und gegen Panzer mit und ohne Schild; MIRV je Muster und Detonation; Herb, Vick, beide; Abwehr bis zum
  Verbrauch; alle bisherigen Probe-Hashes unverändert; ohne Beleg je Punkt `[APPROX]`.
- **Modell:** Claude Opus 5.5.

#### Spur `zug` – Zug, Eingaben, Panzerinfo, Zielwahl

- **Inhalt:** `Core/Turn` (neu) nach `runde.md` §6: Zugbeginn Z1 (Panzer neu, +5Eh/+70h, Waffenwechsel ohne Bestand, Kraft ≤ 10 ·
  Energie), Waffenleistenfarben `O4:0000` Z2, Zug `O7:040C` Z3 (Befehle 1–10, Laser-Grenze +38h, Lenkbits), Eingaben `O7:0EF7` Z4/Z5
  als abstrakte Eingabe (gehaltene Tasten, Alt-Wiederholung, BildAuf/BildAb, Maus x/y/Tasten, `Delay(TS)` als Takt) samt
  Schummeltaste, Zugfolge `O4:4770` R5 (Durchgang `DS:47EA`, Tote überspringen), Panzerinfo `O9:0040` I1, Zielwahl `O9:092E` I2
  (Tastatur, Maus), MIRV-Setup-Dialog (`O4:13D4`, liefert Muster und Detonation). `UI`: Felder Winkel/Kraft/Richtung/Energie, Rohr
  löschen und neu, Panzerinfo-Fenster, Zielwahlleiste, MIRV-Dialog. Desktop: Vorschau → echter Zug mit Tastatur und Maus (Schuss über
  `Core/Shot`), noch ohne Tod und Rundenende (→ `runde`). Restlücke R2 „Desktop-Zug ohne Kopfzeile“ damit erledigt.
- **Probe:** `tools/reverse-engineering/zug*` (neu) auf `feld_machine` (nur Import; Änderungen an `feld*` gehören `waffen`, sonst im PR
  anfordern) führt `O7:040C`, `O9:0040`, `O9:092E` und den MIRV-Dialog mit eingespeisten Tasten- und Mauszuständen aus.
- **Teile:** 1. Probe; 2. `Core/Turn` (Befehle, Eingaben, Zugfolge); 3. `UI` (Kopfzeile, Panzerinfo, Zielwahl, MIRV-Dialog); 4. Desktop.
- **Dateien:** `src/BombRedone.Core/Turn/*` (neu), `tests/BombRedone.Core.Tests/Turn/*` (neu), `src/BombRedone.UI/Screens/Playfield*`
  (außer `PlayfieldShot*`), `src/BombRedone.UI/Screens/{TankInfo,TargetSelect,MirvSetup}*` (neu),
  `tests/BombRedone.UI.Tests/Screens/` zu diesen Namen, `src/BombRedone.Desktop/*`, `tools/reverse-engineering/zug*` (neu),
  `docs/analyse/zug.md` (neu), `docs/analyse/runde.md` (nur §6, Korrekturen mit Beleg).
- **Abnahme:** je Befehl und Eingabeart bitgleich zur Probe (feste Eingabefolgen: Pfeile mit und ohne Alt, BildAuf/BildAb, jedes
  Mausfeld, Schummeltaste C/W/G/D, Winkel über 90°, Waffenwechsel ohne Bestand); Zugfolge mit Toten und Durchgangswechsel; Fenster,
  Leiste und Dialog pixelgleich zur Probe; Bildvergleich in `bilder-s4`.
- **Modell:** Claude Opus 5.5.

#### Spur `spielfolge` – Schlacht, Satzreihenfolge, Wertung, Einkauf (`Fixes #71`)

- **Inhalt:** `Core/Battle` (neu) nach `runde.md` §1: Schlacht über die Spiele 1..`DS:E8A6` (S1), Mischen `O3:2417` mit Tausch `O3:0000`
  über Satz, Steuerart, Intelligenz und Nummern (S3, S4; #71, R2-D4 = A; `RoundSequence` darauf umstellen, Zähler +72h wandern mit
  dem Satz), Teamsieg-Bonus S2, Wertung `O3:5AEF` mit Sortierung S5, Teamwertung `O3:6696`, Einkauf `O3:0E1F` je Spieler in
  Satzreihenfolge (vorhandener `ShopScreen`), Wischbild, Endergebnis (Add, Exit; Save ohne Wirkung `[APPROX]` bis Runde 4); alle
  `Random`-Aufrufe zwischen den Runden. Die Runde ist eine Schnittstelle (Eingabe: Sätze, Ausgabe: Sätze nach der Runde, Teamsieger
  `DS:47E0`) mit Testdouble; Desktop bindet erst `runde` an.
- **Probe:** `tools/reverse-engineering/folge*` (neu) führt `O3:2417`, `O3:0000`, `O3:5AEF`, `O3:6696` und den Bonus auf gesetzten
  Sätzen aus (Einkauf bis zur Eingabe).
- **Teile:** 1. Probe; 2. Tausch, Mischen, Wertung, Teamwertung, Bonus; 3. Ablauf der Schlacht mit Bildschirmen gegen das Testdouble.
- **Dateien:** `src/BombRedone.Core/Battle/*` (neu), `src/BombRedone.Core/Economy/*`, `src/BombRedone.Core/Setup/*`,
  `src/BombRedone.Core/Playfield/RoundSequence.cs`, `tests/BombRedone.Core.Tests/{Battle,Economy,Setup}/*`,
  `tests/BombRedone.Core.Tests/Playfield/RoundSequence*`, `src/BombRedone.UI/Screens/{Score*,Shop*,StatusWindow.cs}`,
  `tests/BombRedone.UI.Tests/Screens/{Score*,Shop*,Status*}`, `tools/reverse-engineering/folge*` (neu),
  `docs/anforderungen/wertung-einkauf.md`, `docs/analyse/runde.md` (nur §1, Korrekturen mit Beleg).
- **Abnahme:** Mischen und Tausch bitgleich zur Probe (Sätze, Steuerarten, Intelligenz-Zuordnung, `RandSeed`) für 2, 5 und 10 Spieler;
  Wertungsreihenfolge gegen Probe und gegen `ablauf1-GAME1/2.TWS` („Player 2“ vorn, `spielstand.md` „Beobachtungen“); Teambonus
  und Teamwertung mit drei Teams; Einkaufsreihenfolge; bestehende Score-/Shop-Tests grün.
- **Modell:** Claude Opus 5.5.

### Welle 2 (nach Merge von Welle 1, eigenes Go)

#### Spur `runde` – Rundenablauf, Tod, Blitz, Rundenende, ganze Partie

- **Inhalt:** `Core/Round` (neu) nach `runde.md` §5.9: Rundenschleife `O4:44A7` ab dem Startspieler – Zug (`zug`) → Waffe (`waffen`)
  → nach dem Schuss K11 (Panzer neu, Crumble, Fallen, Schussprotokoll `DS:4A80`, `O4:0000`) → Todesschleife K12 (Punkte +1500/−1000,
  +6Eh) → Todesexplosionen `O5` K15/K16 (alle sieben, Bild per Probe) → Blitz K13 ab Durchgang 11 → Rundenende K14 (+68h, `DS:47E0`);
  Anbindung an `Core/Battle`. Desktop: ganze Partie Mensch gegen Mensch vom Titel bis zum Endergebnis.
- **Teile:** 1. Probe (`O5`, `O6:14C5`, Todesschleife; ganze Runden mit festen Eingaben); 2. nach dem Schuss, Todesschleife,
  Rundenende; 3. Todesexplosionen, Blitz; 4. Desktop.
- **Dateien:** `src/BombRedone.Core/Round/*` (neu), `tests/BombRedone.Core.Tests/Round/*` (neu), Erweiterungen in `Core/Shot/*`,
  `Core/Turn/*`, `Core/Battle/*`, `UI/Screens/Playfield*` und deren Tests, `src/BombRedone.Desktop/*`, `tools/reverse-engineering/tod*`
  (neu) und `feld*`, `docs/analyse/feld.md`, `docs/analyse/runde.md` (nur §5.9).
- **Abnahme:** ganze Runden mit festem Startwert und festen Eingaben bitgleich zur Probe bis zum Rundenende samt `RandSeed`; je
  Todesart; Blitz; `s3_06`/`s3_07` jetzt auch am toten Panzer pixelgleich (Restlücke `schuss-bilder`) bzw. Abweichung erklärt;
  Wertung nach Spiel 1 gegen `s3_08`.
- **Modell:** Claude Opus 5.5.

### Folgespuren nach Sitzung 4 (R3-D2 = A; Zuschnitt Leitstelle 29.11.2026)

**Stand Sitzung 4 (Nutzer 29.11.2026):** nach Punkt 5 abgebrochen, Bilder `s4_01`–`s4_55` und Beobachtungen im Referenz-Repo
(`bilder/runde-1/README.md`, PR kaaasi/bomb-referenz#13). **Auftrag des Nutzers 29.11.2026:** Runde 3 ohne den Rest weiterführen;
Punkte 6–13 holt der Nutzer später nach, die Spielstände Nr. 2–8 vor der Speichern-Spur (Runde 4). Daraus:

- **`bilder-s4-feld`** und **`bilder-s4-zug`** (Punkte 1–5, unten) in dieser Runde, danach `p3-runde-3b`, dann Gesamtreview und Rundenende.
- **Nach Runde 4 verschoben:** Bildvergleich der Punkte 6–12 (Krater, Erdrutsch, übrige Waffen, Laser, MIRV, Lenkung, Tod, Blitz,
  Wertung nach Toten, volle Kraft; `runde.md` §7 Nr. 6–11) als Folgespur nach der Aufnahme; **`tws-abgleich`** (Stände Nr. 2–8,
  Autosave gegen Dialog #71) als erste Spur vor Speichern/Laden.
- **`TIME` (R2-D3):** unter DOSBox 0.74-3 abgelehnt (`s4_01`) → Rückfall **D** gilt; Startwert nur, wo `SeedSearch` ihn aus dem Bild
  zurückrechnet (Static, Stars), sonst Lage, Form, Statistik mit `[APPROX]`.
- **Schummeltaste:** in Sitzung 4 wirkungslos – erwartet, wenn nicht Einfg + Entf **des Ziffernblocks** gedrückt wurden (`zug.md` §4
  Nr. 3, graue Tasten wirkungslos). Kein Befund; Hinweis in `vorlagen/dosbox-aufnahme.md`. Punkte 6–11 nimmt der Nutzer mit Waffen
  aus dem normalen Einkauf auf.

**R3-D3 – Zuschnitt der Punkte 1–5 – entschieden: B (Nutzer 29.11.2026).** Problem: fünf Themen in zwei Dateibereichen – Hintergründe,
Palette und Rundenbeginn (`Core/Playfield`, `Core/Graphics`, Menü/Spielfeld-Bildschirme) gegenüber Wänden, Kopfzeile und Panzerinfo
(`Core/Shot`, `Core/Turn`, `TankInfoWindow`).

| Option | Vorteil | Nachteil |
|---|---|---|
| A: eine Spur `bilder-s4` für alle fünf Themen | ein PR, ein Review, keine Integration | lang (Rotation ist Code, Rest Bildvergleich); Fortsetzungsgrenze 3 knapp |
| B: zwei parallele Spuren `bilder-s4-feld` (1–3) und `bilder-s4-zug` (4–5), getrennte Dateien | parallel, kleinere Reviews | zwei Erstreviews; `Desktop`/`PlayfieldRound*` nur einer Spur |
| C: wie B, Palettenrotation als dritte Spur `rotation` | Code getrennt vom reinen Bildvergleich | drei Spuren für wenig Code; Rotation und Hintergrundbilder hängen zusammen (`s4_15`–`s4_29`) |
| D: nur Bildvergleich (Tests, Doku), Rotation in Runde 4 | kleinste Runde | `[APPROX]` der Rotation bleibt trotz Beleg (`s4_08`–`s4_12`) |

Empfehlung: **B**.

**R3-D4 – Palettenrotation mit Einstellung `PV` (#39) – entschieden: A (Nutzer 29.11.2026).** Problem: Unter DOSBox 0.74-3 steht die Palette mit `PV` („Video Retrace
Interrupt“, IRQ2, Voreinstellung) laut Beobachtung des Nutzers still, mit `BOMB PT` (Timer) läuft sie (`s4_05` Einstellung, `s4_08`–`s4_12` für `PT`; `s4_06`/`s4_07` sind
kein Beleg). DOSBox 0.74-3 löst IRQ2 beim Retrace offenbar nicht aus (`re-grundlagen.md` §8 Nr. 2 offen); auf einer VGA mit IRQ2 lief sie (Absicht des Programms).

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Remake rotiert bei `PV` und `PT`; Handler, Schritt und Richtung aus der Disassembly (`[ORIGINAL]`), Frequenz bei `PT` 18,2 Hz (INT 1Ch), bei `PV` Rücklauffrequenz der Hardware (Modus 13h) `[APPROX]`, ohne Bildbeleg | Verhalten des Programms auf passender Hardware; Einstellung bleibt wirksam | `PV`-Frequenz nicht aus dem Programm belegt (setzt keinen Takt) |
| B: wie DOSBox: bei `PV` steht die Palette still | pixelgleich zur Referenz-DOSBox (E4) | bildet eine Emulatorlücke nach; Voreinstellung zeigt keine Rotation |
| C: beide Einstellungen wie `PT` (Timer) | ein Weg, voll durch Bilder belegt | `PV`-Takt (Bildwechsel) nicht originalgetreu |
| D: Einstellung wählbar „wie DOSBox“/„wie Hardware“, Vorgabe A | beide Lesarten prüfbar | zusätzliche Option, die das Original nicht hat |

Empfehlung: **A** (R1-D1/E4 bleiben Maßstab für Bilder; Nachweis der Rotation über die `PT`-Bilder, `PV` per Probe).

#### Spur `bilder-s4-feld` – Palette, Rotation, Hintergründe, Rundenbeginn (Sitzung 4 Punkte 1–3, `Fixes #39`)

- **Inhalt:** Bilder `s4_04`–`s4_31` gegen das Remake: Game Options und Palettendialog (`s4_04`, `s4_05`); Palettenrotation nach R3-D4
  im Menü und im Spiel (Handler `0C79:00E3`/`0195`, Einbau `0C79:0244`, Umkehr `0C79:0428`; Schritt und Richtung `[ORIGINAL]`, Takt `[APPROX]` nach R3-D4; `MenuScreen` und `Playfield` statt `[APPROX]`), Nachweis mit den
  `PT`-Bildpaaren `s4_08`–`s4_12`; je Hintergrund N, A–H Bild vor dem ersten Schuss, Palette 30..59 aus den Stützwerten `0431:000C`
  und Zeichnung (`runde.md` §7 Nr. 1–2), Startwert per `SeedSearch` wo möglich, sonst R2-D3 Rückfall D; Rundenbeginn mit 2 und 10
  Spielern (`s4_30`, `s4_31`, Randbreite 60 bzw. 4, §7 Nr. 3). `re-grundlagen.md` §8 Nr. 2 (IRQ2 unter DOSBox) mit dem Befund
  nachtragen.
- **Teile:** 1. Probe/Abgleich Palette und Rotation (`PV`, `PT`); 2. Rotation umsetzen; 3. Hintergründe; 4. Rundenbeginn.
- **Dateien:** `src/BombRedone.Core/{Playfield,Graphics}/*` (außer `RoundSequence.cs`), `src/BombRedone.UI/Screens/{Menu*,Options*,Playfield*}`
  (außer `PlayfieldShot*`, `PlayfieldTurn*`), `src/BombRedone.Desktop/*`, zugehörige Tests, `tools/reverse-engineering/{feld*,hintergrund*}` (außer `feld_schuss*`),
  `docs/analyse/{feld,re-grundlagen}.md`, `docs/analyse/runde.md` (nur §2, §7 Nr. 1–3).
- **Abnahme:** je Bild pixelgleich oder Abweichung mit Beleg erklärt (z. B. Startwert unbekannt → Lage/Form/Statistik, `[APPROX]`);
  Rotation per Probe bitgleich (DAC je Takt) und gegen die `PT`-Bildpaare; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Claude Opus 5.5.

#### Spur `bilder-s4-zug` – Wände, Kopfzeile, Panzerinfo, Rückstoß (Sitzung 4 Punkte 4–5)

- **Inhalt:** Bilder `s4_32`–`s4_55` vollständig (auch Zielen und Spur `s4_52`–`s4_54`): je Wandart STICKY, ELASTIC, ACCEL, WARP, NO die Spur des Lead Ball pixelgleich (Winkel, Kraft,
  Wind aus der Kopfzeile ablesen; Startwert per `SeedSearch` oder Rückfall D); Beobachtungen des Nutzers belegen oder widerlegen
  (STICKY prallt ab, ACCEL zerplatzt erst beim Aufprall, NO bricht außerhalb mit Explosionston ab – `runde.md` §5.3/§5.4); Kopfzeile
  beim Zielen über 90° (`s4_49`, `s4_50`, Richtungswechsel); Panzerinfo vor/nach drei Schüssen (`s4_51`, `s4_55`, Bestand 30 → 27,
  Rückstoß §7 Nr. 5).
- **Teile:** 1. Wände; 2. Kopfzeile und Panzerinfo.
- **Dateien:** `src/BombRedone.Core/{Shot,Turn}/*`, `src/BombRedone.UI/Screens/{PlayfieldShot*,PlayfieldTurn*,TankInfoWindow*,StatusWindow*}`,
  zugehörige Tests, `tools/reverse-engineering/{zug*,feld_schuss*}`, `docs/analyse/zug.md`, `docs/analyse/runde.md` (nur §5.3, §5.4,
  §6, §7 Nr. 4–5).
- **Abnahme:** wie `bilder-s4-feld`; Abweichung im Code nur mit rotem Test vorher.
- **Modell:** Claude Opus 5.5.

#### Spur `p3-runde-3b` – gesammelte P3 der Folgespuren (letzter Lauf der Runde; `zusammenarbeit.md` §5 Punkt 5)

- **Inhalt (je Issue `Fixes #<nr>`):** #194 `PaletteRotation.Remove` (`0C79:03A7`) mit Probefall testen oder mit Begründung entfernen;
  #195 Rundenbeginn mit None: DAC 30..59 aus früheren Bildschirmen – Verhalten belegen und im Code kommentieren bzw. `[APPROX]`; #196
  zeilenweiser Flugvergleich: Abstand der beiden Schritte begrenzen, Mutation muss rot werden; #197 Faltung über 90° (`180 − Winkel`)
  durch einen Test festlegen; `docs/analyse/runde.md` §3.2 (Richtung des `Move` `DS:3706` → `DS:A0DE`) und §3.3 (`0C79:0428` statt
  `[APPROX]`) nach [analyse/feld.md](../analyse/feld.md) §10 berichtigen (Hinweis PR #190).
- **Teile:** 1. Tests (#194, #196, #197); 2. Code/Kommentar #195 und Doku `runde.md`.
- **Dateien:** `src/BombRedone.Core/{Graphics,Playfield,Shot,Turn}/*`, `src/BombRedone.UI/Screens/{Playfield*,TankInfoWindow*}`, zugehörige
  Tests, `tools/reverse-engineering/{feld_rotation,feld_schuss,zug}*`, `docs/analyse/{feld,zug}.md`, `docs/analyse/runde.md` (nur §3.2,
  §3.3); nur soweit ein Issue es verlangt. Probe-Hashes und Sollwerte bleiben (nur Ergänzungen).
- **Abnahme:** je Issue roter Test bzw. Beleg vorher, grün nachher; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Claude Opus 5.5.
- Danach: Gesamtreview am Rundenende (ChatGPT/Codex, `prozess/anhang.md` C), Rundenende und Archiv.

#### Spur `p3-runde-3` – gesammelte P3 der Runde (vorgezogen vor Sitzung 4, Nutzer 16.11.2026; `zusammenarbeit.md` §5 Punkt 5)

- **Inhalt (je Issue `Fixes #<nr>`):** #151 Flow-Test Textfarbe/DAC-Eintrag `19 + Satz` im Einkauf; #152 Probefall Teambonus mit Rest
  (z. B. 7 Spieler, 3 Mitglieder) in `folge.py`; #163 `WeaponProbeTests` vergleichen Path/Steps/Impacts/Damage und Bestandsfelder aus
  `records_raw` (oder Kommentar korrigieren, wo die Probe sie nicht liefert); #164 Fall MIRV-Muster 4 in `weapon_shots()`; #174 DAC der
  Runde bleibt im Wertungsbild stehen (`O3:5AEF`, `s3_08` Farbe 0), roter Test vorher; #175 Glyphen „5“/„a“ im Wertungsbild gegen
  `s3_08` nachstellen, Ursache beheben oder mit Beleg `[APPROX]`; #160 Verdacht NumLock/Ziffernblock: Tastenzuordnung von MonoGame
  im Code belegen, sonst `[APPROX]` mit Hinweis in `zug.md`, Issue mit Beleg schließen; #140 Fundstelle des Nullsetzens im
  `[ORIGINAL]`-Kommentar von `RoundSequence`; #141 Hinweis zum zweiten Test in `RoundSequenceTests` umsetzen oder mit Begründung
  schließen; Verweis in `Core/Graphics/IndexBuffer.cs` auf das Archiv Runde 2 richten (Review #145 P3-3). #39 und #102 bleiben
  (Folgespuren bzw. Hinweis).
- **Teile:** 1. Testlücken (#151, #152, #163, #164); 2. Code (#174, #175, #160); 3. Doku und Kommentare (#140, #141, `IndexBuffer.cs`).
- **Dateien:** `src/BombRedone.Core/{Battle,Playfield,Shot,Graphics}/*`, `src/BombRedone.UI/Screens/{Score*,Shop*}`,
  `src/BombRedone.Desktop/*`, `tests/BombRedone.Core.Tests/{Battle,Playfield,Shot}/*`, `tests/BombRedone.UI.Tests/Screens/{Score*,Shop*,PlayfieldRound*}`,
  `tools/reverse-engineering/{folge,feld_schuss}.py`, `docs/analyse/{zug,feld}.md`, `docs/anforderungen/wertung-einkauf.md`; nur soweit
  ein Issue es verlangt. Probe-Hashes und bisherige Sollwerte bleiben unverändert (nur Ergänzungen).
- **Abnahme:** je Issue roter Test bzw. Beleg vorher, grün nachher; `tools/pruefen.sh --schnell` mit Originaldaten.
- **Modell:** Claude Opus 5.5.

### Restlücken aus Runde 2 (übernommen)

- **Erledigt durch Spuren dieser Runde:** Lenkung, Repulser, übrige Einschläge, Bestand (`waffen`); Desktop-Zug ohne Kopfzeile
  (`zug`); Satzmischung #71 (`spielfolge`); Todesexplosion in `s3_06`/`s3_07` (`runde`); BGI-`Circle` nur Radius 1 (`waffen`).
- **Nach Sitzung 4:** Palettenrotation, `PV`/#39 erledigt (`bilder-s4-feld`, #190); offen für Sitzung 5: Hintergrund None neu (`s4_14`
  zeigt Sky, `feld.md` §11), linke Randregel der Wand NO bei Wind < 0 (#191); `TIME` abgelehnt (R2-D3 Rückfall D); Stände Nr. 2–8 und
  Punkte 6–12 nach Runde 4 (oben).
- **Aus Welle 1 (Review #162 P3-3, #165):** CRI-Liste `DS:E820` je Spielfeld statt global – erledigt durch `runde` (#170, #176);
  Spielerfarbe/Name nach Satz (#153) erledigt durch `runde`; NumLock-Verdacht (#160) → `p3-runde-3`.
- **Bleiben `[APPROX]`:** Spurpunkt/Erdrutsch jenseits 64000 Byte, 15 ms je Flugtick, DAC 0..15 Grundpalette.
- **Runde 4:** Computer (`runde.md` §6.5, offen §6.6), Speichern und Laden, Ton (E5).

### Zuständigkeit für gemeinsame Dateien (Runde 3)

- `AGENTS.md`, `CLAUDE.md`, `docs/prozess/*`, `docs/vorlagen/*`, `docs/entscheidungen.md`, `tools/pruefen*.sh`,
  `tools/originalschutz-selbsttest.sh`, `.gitignore`, `.github/*`, `tests/**/Support/`: allein die Leitstelle.
- `src/BombRedone.Desktop/*`, `src/BombRedone.UI/Screens/Playfield*` (außer `PlayfieldShot*`): Welle 1 nur `zug`, Welle 2 nur `runde`.
- `Core/Shot/*`, `Core/Playfield/*` (außer `RoundSequence.cs`), `Core/Graphics/*`, `Core/Numerics/*`, `PlayfieldShot*`, `RenderCommand.cs`,
  `tools/reverse-engineering/feld*`, `real48.py`, `docs/analyse/feld.md`: Welle 1 nur `waffen`, Welle 2 nur `runde`.
- `Core/Economy/*`, `Core/Setup/*`, `RoundSequence.cs`, Score-/Shop-Bildschirme: Welle 1 nur `spielfolge`.
- Folgespuren Sitzung 4: `src/BombRedone.Desktop/*`, `Core/Playfield/*`, `Core/Graphics/*`, `tools/reverse-engineering/feld*` (außer
  `feld_schuss*`), `docs/analyse/feld.md` nur `bilder-s4-feld`; `Core/Shot/*`, `Core/Turn/*`, `PlayfieldShot*`, `PlayfieldTurn*`,
  `feld_schuss*`, `docs/analyse/zug.md` nur `bilder-s4-zug`. `feld_cpu.py`, `feld_machine.py` (Probe-Maschine), `PlayfieldScreen.cs`
  (Kopfzeile, Wandbeschriftung), `Core/Playfield/PlayfieldTank.cs` (Bestand) und der Testhelfer
  `tests/BombRedone.UI.Tests/Screens/PlayfieldSession*` gehören `bilder-s4-feld`; `bilder-s4-zug` liest sie nur, legt eigene Helfer an
  und ändert sie höchstens minimal mit Begründung im PR (`AGENTS.md` §2.5). Integrationsfolge: `bilder-s4-feld` → `bilder-s4-zug`.
- `src/BombRedone.Tools/Program.cs`: je Spur höchstens eine Registrierungszeile.
- **Aufrufer in fremden Dateien** (Review #145 P2-2): Ändert eine Spur eine Signatur, zieht sie die Aufrufer in fremden Dateien
  minimal mit (`AGENTS.md` §2.5, Begründung im PR) – bekannt: `RenderCommand.cs` (Score-/Shop-/Status-Bildschirme, `PlayfieldScreen`),
  `Desktop/DesktopGame.cs` (`RoundSequence`), `Desktop/RoundPreviewScreen.cs` (`PlayfieldShotScreen.Fire`). Kollidiert das beim
  Integrieren, passt die spätere Spur der Integrationsfolge nach dem Rebase an (Fixlauf ohne Befund).
- `tests/BombRedone.UI.Tests/Screens/PlayfieldSession*` (gemeinsamer Testhelfer): Welle 1 nur `waffen`; `zug` legt eigene Helfer an.
- `docs/analyse/runde.md`: je Spur nur ihr Abschnitt (§5 `waffen`, §6 `zug`, §1 `spielfolge`, §5.9 `runde`), nur Korrekturen mit Beleg.
- `docs/arbeitspakete.md`: jede Spur nur ihr eigener Statusabschnitt (unten angelegt).

### Status waffen

- 15.11.2026: Teile 1–6 fertig (Claude Code, ein geplanter Lauf, PR #147): Probe `feld_schuss.py waffen` (182 Schüsse), alle Waffen samt Laser, MIRV, Lenkung, Abwehr in `Core/Shot` bitgleich zur Probe, `BgiDraw.Circle`, `Real48.ArcTan`, Bestand im Panzer mit `TakeStock`/`ReturnStock`, Darstellung und `bombtool`. Wartet auf Erstreview.
- 16.11.2026 (Leitstelle): Review #162 ja, gemergt (#147); P3 #163–#165.

### Status zug

- 15.11.2026: Teil 1 (Probe) fertig: `tools/reverse-engineering/zug.py` (40 Züge, 5 Zugfolgen), [analyse/zug.md](../analyse/zug.md);
  Korrektur `runde.md` §6.3 (Alt umgekehrt, Schummeltaste nur Ziffernblock).
- 15.11.2026: Teil 2 (`Core/Turn`) fertig: 40 Züge und 5 Zugfolgen bitgleich zur Probe.
- 15.11.2026: Teil 3 (UI) fertig: Bildschirm an jeder Abfragestelle aller 40 Züge gleich der Probe.
- 15.11.2026: Teil 4 (Desktop) fertig: `PlayfieldTurnScreen` statt Vorschau. Spur fertig – Review.
- 15.11.2026: Fixlauf 1: P2-1 (Warten auf Loslassen, Option A), P2-2 (TS, Teamspiel), P3-1, P3-2, P3-4 behoben; P2-3 offen
  (nach Merge von `waffen` #147).
- 16.11.2026: Fixlauf 2: auf `main` mit `waffen`; P2-3 (Option A): Bestand, Lenkung und Ziel nur noch in `PlayfieldTank`,
  Abzug je Schuss nur in Core/Shot; MIRV-Dialog über `WeaponShot.Fire` angebunden.
- 16.11.2026 (Leitstelle): Review #154 nein → Fixläufe 1/2, Delta-Prüfung, gemergt (#148); offen P3 #160.

### Status spielfolge

- 15.11.2026: begonnen (Claude Code, geplanter Lauf), Branch `paket/spielfolge`, Base `26f0ae1`, PR #149.
- Teil 1 fertig: Probe `tools/reverse-engineering/folge.py` (Tausch, Mischen, Wertung, Teamwertung, Bonus, Einkauf, Schlacht mit Testdouble der Runde).
- Teil 2 fertig: `Core/Battle` (`BattleRecords`: Tausch, Mischen, Wertungssortierung, Siegerbonus, Einkaufsfolge), `RoundSequence` mischt die Sätze (#71); Teamwertung gegen die Probe geprüft.
- Teil 3 fertig: `BattleSequence` (Ablauf je Spiel gegen die Schlachtfälle der Probe, Runde als `IBattleRound`), `ScoreBattleFlow` (Wertung, Teamwertung, Einkauf je Satz); Spur fertig – Review.
- 16.11.2026 (Leitstelle): Review #150 ja, gemergt (#149, Integrationstest auf `main` + PR); P3 #151–#153.

### Status runde

- 16.11.2026: begonnen (Claude Code, geplanter Lauf), Branch `paket/runde`, Base `28ffb8d`, PR #170.
- Teil 1 fertig: Probe `tools/reverse-engineering/tod.py` (26 Runden ab S bis `retf` von `O4:44A7`: alle sieben Todesbilder, Blitz, Teams, Rundenende), [analyse/feld.md](../analyse/feld.md) §9.
- Teil 2 fertig: `Core/Round/RoundPlay` (Schussprotokoll, Todesschleife, Rundenende) gegen die 26 Runden bitgleich bis zum ersten offenen Bild; Farbteiler je Satz (#153).
- Teil 3 fertig: alle sieben Todesbilder `O5` und der Blitz `O6:14C5`; alle 26 Runden der Probe bitgleich bis zum Ende ([analyse/feld.md](../analyse/feld.md) §9.3).
- Teil 4 fertig: Anbindung an `Core/Battle` (`RoundGame`: `TakeStock`/`ReturnStock` #147, CRI-Liste über Runden #165, Farbteiler #153; Rundenschritt in `BattleSequence`), `PlayfieldRoundScreen`, Desktop: ganze Partie vom Titel über Runden, Wertung und Einkauf bis zum Endergebnis (§9.4). Offen: Bildvergleich `s3_06`/`s3_07` am toten Panzer und Wertung gegen `s3_08` (Übergabe).
- Fixlauf 1 (Review #171): `s3_07` pixelgleich am Ende des Todesbilds, Rest erklärt (Bodenlinie `O7:0364`), `s3_08` bis auf Mauszeiger, P3-2 und DAC 0 (#172); Schaden an Nachbarn in Runden 26–31 der Probe (#173); CRI-Liste über Schlachten (#176); Doku-Kommentare (#177). Offen: P3-1 (#174, Score-Bildschirm), P3-2 (#175, `p3-runde-3`).
- 16.11.2026 (Leitstelle): Review #171 nein → Fixlauf 1, Delta-Prüfung, gemergt (#170); offen P3 #174, #175.

### Status bilder-s4-feld

- 29.11.2026: begonnen (Claude Code, geplanter Lauf), Branch `paket/bilder-s4-feld`, Base `4c1fde0`, PR #190.
- 29.11.2026: Teil 1 fertig: Probe `feld_rotation.py` (Einheit `0C79`, Menü und Spielfeld, `PT`/`PV`, 16 Fälle), Bilder `s4_08`–`s4_12` als Fenster der Puffer belegt ([analyse/feld.md](../analyse/feld.md) §10); `re-grundlagen.md` §8 Nr. 2 (#39) nachgetragen.
- 29.11.2026: Teil 2 fertig: `Core/Graphics/PaletteRotation` (Einheit `0C79`), Menü und Spielfeld rotieren mit `PT` und `PV` (R3-D4 = A), Richtung je Rundenbeginn umkehrbar, bitgleich zur Probe je Takt; Frequenz `[APPROX]` (#188, #189).
- 29.11.2026: Teil 3 fertig: Hintergründe `s4_14`–`s4_29`: Startwert aus den Stützwerten der Palette (`SeedSearch.GradientSeeds`), Bars, Circles, Spread, Static, Rectangle, Asterisk und Stars (Startwert über 2^32) samt Gelände und Panzer pixelgleich; Sky in Form und Farbe (Rückfall D); Befund: Bild „N“ zeigt Sky ([analyse/feld.md](../analyse/feld.md) §11).
- 29.11.2026: Teil 4 fertig: Rundenbeginn `s4_30`/`s4_31` (2 und 10 Spieler) mit gesuchtem Startwert pixelgleich, Randbreite 60 bzw. 4 ([analyse/feld.md](../analyse/feld.md) §12). Spur fertig – Review.
- 29.11.2026 (Leitstelle): Review #192 ja, gemergt (#190); P3 #194, #195.

### Status bilder-s4-zug

- 29.11.2026: begonnen (Claude Code, geplanter Lauf), Branch `paket/bilder-s4-zug`, Base `4c1fde0`, PR #191.
- 29.11.2026: Teile 1–2 fertig (ein Lauf): Wände `s4_32`–`s4_48` und Kopfzeile/Panzerinfo `s4_49`–`s4_55` – ganzer Bildschirm und DAC
  pixelgleich (Flugbilder `s4_38`/`s4_42` zeilenweise, DOSBox-Bildaufbau); Beobachtungen STICKY, ACCELERATE, NO, Winkel über 90°,
  Rückstoß belegt (`analyse/zug.md` §8). Kein Befund, kein Fix. Spur fertig – Review.
- 29.11.2026 (Leitstelle): Review #193 ja, gemergt (#191, Integrationstest auf `main` + PR); P3 #196, #197.

### Status p3-runde-3b

- 29.11.2026: begonnen (Claude Code, geplanter Lauf), Branch `paket/p3-runde-3b`, Base `5e40843`.
- 29.11.2026: Teile 1–2 fertig (ein Lauf, PR #201): Entfernen `0C79:03A7` gegen die Probe (#194, Pufferzeiger bleibt), Flugvergleich ≤ SS Teilschritte (#196), Faltung über 90° (#197); None: DAC 30..59 = Menürampe in `s4_30`/`s4_31` belegt, `[APPROX]` kommentiert (#195); `runde.md` §3.2/§3.3 berichtigt. Spur fertig – Review.
- 29.11.2026 (Leitstelle): Review #202 ja, gemergt (#201); P3 #203.

### Status p3-runde-3

- 16.11.2026: begonnen (Claude Code, geplanter Lauf), Branch `paket/p3-runde-3`, Base `68615cb`.
- 16.11.2026: Teile 1–3 fertig (ein Lauf, PR #180): Bonus mit Rest (#152), Einkaufsfarbe 19 + Satz (#151), `WeaponProbeTests` mit Pfad, Einschlägen, Schäden und Bestand samt vier neuen Probefällen (#163, #164); Wertungsbild mit DAC der Runde (#174) und Strichrichtung der Schrift (#175) – `s3_08` bis auf Mauszeiger pixelgleich; NumLock belegt bzw. `[APPROX]` (#160); Kommentare #140, #141, `IndexBuffer.cs`. Spur fertig – Review.
- 16.11.2026 (Leitstelle): Review #181 ja, gemergt (#180).
