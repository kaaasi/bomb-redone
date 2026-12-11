# Arbeitspakete

Die Portierung ist in Pakete (Spuren) aufgeteilt, die parallel in eigenen Chats bearbeitet werden können. Jede Spur hat einen
Branch `paket/<name>` mit einem PR, eigene Dateien und klare Abnahmekriterien. Regeln und Einrichtung: [AGENTS.md](../AGENTS.md).
Den Status pflegt jede Spur nur in ihrem eigenen Abschnitt. Abgeschlossene Runden stehen in [archiv/](archiv/).

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Plan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)). **Spuren starten erst nach dem Go des Nutzers.**


## Aktuelle Runde: Runde 5 – Ton und Restlücken (Entwurf 11.12.2026, R5-D1 bis R5-D3 entschieden 11.12.2026)

Runde 4 abgeschlossen: [archiv/runde-4.md](archiv/runde-4.md) (Übernommenes oben in der Tabelle dort). Grundlagen:
[analyse/re-grundlagen.md](analyse/re-grundlagen.md) §5 (Ton nur über `Crt.Sound`/`NoSound`, PIT-Kanal 2; 105 Aufrufe, fast alle in
O4–O7), [analyse/bildvergleich-s5.md](analyse/bildvergleich-s5.md) (Restlücken), E5 in [entscheidungen.md](entscheidungen.md).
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
| Rundenende | P3-Lauf `p3-runde-5` (mit #291), Gesamtabschluss | Welle 2 |

### Welle 1

#### Spur `ton` – Tonfolgen und Ausgabe (R5-D2 = B)

- **Ziel:** Jeder Ton des Originals entsteht im Remake als gleiche Folge aus Frequenz und Dauer; der Desktop gibt ihn als
  Rechteckwelle aus. Ton-Option wie im Original (aus: keine Töne, keine zusätzlichen `Random`, `RoundSettings.Sound`).
- **Inhalt:** Probe `tools/reverse-engineering/ton.py` (Emulator wie `computer.py`/`speichern.py`): `Crt.Sound` `11F8:02C7` (Hz),
  `Crt.NoSound` `11F8:02F4` und `Crt.Delay` `11F8:029C` (ms) mitschreiben statt überspringen, je Aufrufstelle; Verzeichnis aller 105
  `Sound`-Aufrufe nach Ereignis (Menü, Winkel/Kraft, Flug, Einschlag je Waffe, Laser, Tod, Blitz, Einkauf, …) in `docs/analyse/ton.md`.
  Core gibt die Tonfolge als Ausgabe der Abläufe aus (Ereignis mit `Tone`-Folge; Zeit bleibt Eingabe, `AGENTS.md` §4), unabhängig
  von `Delay`-Wartezeiten, die schon gezählt werden. `BombRedone.Audio`: Synthese als PCM-Puffer (Rechteckwelle, Frequenz und Dauer
  ganzzahlig, deterministisch; Klangfarbe `[APPROX]`). Desktop: Ausgabe über MonoGame (`DynamicSoundEffectInstance` o. ä.), Menü
  „Sound Options“ wie im Original (Bildschirm gegen vorhandene Bilder, sonst `[APPROX]`). Auswerter für Tonaufnahmen
  `tools/reverse-engineering/ton_wav.py` (Frequenz und Dauer je Ton aus einer WAV, synthetisch getestet) für Welle 2.
- **Teile:** 1. Probe und Verzeichnis (`ton.md`); 2. Tonfolgen in Core, bitgleich zur Probe; 3. Synthese in `Audio`; 4. Desktop-Ausgabe
  und „Sound Options“; 5. WAV-Auswerter (nur synthetisch, die Gegenprobe macht Welle 2).
- **Dateien:** `tools/reverse-engineering/ton*.py` (neu), `docs/analyse/ton.md` (neu), `src/BombRedone.Audio/**`,
  `tests/BombRedone.Audio.Tests/**`, `src/BombRedone.Core/Sound/*` (neu), `tests/BombRedone.Core.Tests/Sound/*` (neu), UI
  `UI/Screens/SoundOptions*` (neu), `src/BombRedone.Desktop/*` (Ausgabe, Menüeintrag). **Minimal, Begründung im PR:** Aufrufstellen in
  `Core/Shot/*`, `Core/Round/*`, `Core/Computer/*`, `Core/Economy/*` (Ereignis melden, sonst nichts ändern), `UI/Screens/MenuScreen.cs`.
- **Abnahme:** (1) je Ereignisart die Tonfolge bitgleich zur Probe samt `RandSeed` (mit Ton an; mit Ton aus keine Töne und Ablauf wie
  bisher); (2) alle 105 Aufrufstellen im Verzeichnis zugeordnet oder begründet offen; (3) Synthese: Puffer für feste Folgen bytegleich zu
  erwarteten Werten (synthetisch); (4) Desktop: Ton hörbar, abschaltbar; (5) WAV-Auswerter erkennt synthetische Folgen exakt;
  (6) `tools/pruefen.sh --schnell` grün mit Originaldaten.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

### DOSBox-Sitzung 7 (R5-D2 = B, R5-D3 = A)

Plan und Blöcke in `docs/vorlagen/dosbox-aufnahme.md` („Sitzung 7“). Ablage im Referenz-Repo durch den Aufnahme-Agenten (P-0912);
Issue „DOSBox-Aufnahme runde-1, Sitzung 7: abgelegt“. #260 schließt die Leitstelle danach.

### Welle 2 (nach Merge von `ton` und Ablage der Sitzung 7)

#### Spur `abgleich-s7` – Bildvergleich und Gegenprobe Ton

- **Ziel:** Restlücken aus Sitzung 5 schließen und die Tonfolgen gegen die Aufnahme belegen.
- **Inhalt:** (a) Ton: Auswerter `ton_wav.py` auf die WAV-Aufnahmen der Sitzung 7 anwenden, Frequenz und Dauer je Ton gegen die Folge
  aus Core vergleichen (Toleranz aus PIT-Teiler und Abtastrate begründen); (b) Bildvergleich der Sitzung-7-Bilder und -Videos wie
  `bilder-s5`: Partie mit bekanntem Schild (`s5_60`-Fall), Blitz mit vollständiger Vorgeschichte, Lenkung (Kopfzeilen, Lenkspuren, Men),
  Maus-Zielwahl (Panzer und Name in der Leiste, #207), Zuordnung der Todesexplosionen.
- **Dateien:** Tests `tests/**/*S7*` (neu), Bericht `docs/analyse/bildvergleich-s7.md` (neu), Abschnitt „Gegenprobe“ in `docs/analyse/ton.md`;
  Fixes in den Dateien der Befunde mit rotem Test (Begründung im PR).
- **Abnahme:** je Bild bzw. Video ein Test (pixelgleich oder begründete Abweichung mit `[APPROX]`/Issue); je aufgenommenem Ton die Folge
  innerhalb der Toleranz; jeder Befund mit rotem Test; `tools/pruefen.sh --schnell` grün mit Originaldaten.
- **Modell:** Claude Opus 5.5. Geplanter Lauf mit Teilen, höchstens 3 Fortsetzungen.

### Zuständigkeit für gemeinsame Dateien (Runde 5)

- `AGENTS.md`, `CLAUDE.md`, `docs/prozess/*`, `docs/vorlagen/*`, `docs/entscheidungen.md`, `tools/pruefen*.sh`,
  `tools/originalschutz-selbsttest.sh`, `.gitignore`, `.github/*`, `tests/**/Support/`: allein die Leitstelle.
- Welle 1: Bereiche unter „Dateien“ nur `ton`; Welle 2 nur `abgleich-s7`.
- `docs/arbeitspakete.md`: jede Spur nur ihr eigener Statusabschnitt.

### Übernommenes und Aufräumen

- #291 (P3, Leerzeile im Test) kommt in den P3-Lauf der Runde 5.
- Issues „DOSBox-Aufnahme … abgelegt“ #89, #120, #121, #184, #250, #252: am 11.12.2026 mit Beleg je Issue geschlossen (Leitstelle);
  #260 bleibt offen bis zur Ablage der Sitzung 7.
- Draft-PR #183 (`prozess/abdeckung-grafik`, 26.11.2026): kein Teil von Runde 5; bleibt offen, die Leitstelle legt dem Nutzer Schließen
  oder Wiederaufnahme vor.

### Status

- 11.12.2026: Runde 4 archiviert; Entwurf Runde 5 (Leitstelle).
- 11.12.2026: R5-D1 = A, R5-D2 = B, R5-D3 = A (Nutzer). Welle 1 `ton`, DOSBox-Sitzung 7 und Welle 2 `abgleich-s7` geplant (Leitstelle).

### Status ton

- 11.12.2026: geplant.

### Status abgleich-s7

- 11.12.2026: geplant (Welle 2).
