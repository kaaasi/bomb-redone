# Review: abdeckung Teil 4 – Schlusslauf (PR #332)

**Reviewer:** Claude Code (geplanter Lauf „Bomb R5 abdeckung Teil 4 – Erstreview“, Claude Opus 5.5), unabhängige Sitzung ohne
Implementierungskontext · **Datum:** 14.12.2026 · **Base:** `f1b025a` (= `main`) · **Head:** `bbe678b72939d6683d1394039ee7c89cbae4cbbf`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer).

## 1. Merge-Empfehlung

**Nein** für genau diesen Head – wegen P2-1. Werkzeuge deterministisch, Summenprobe wahr, Textprobe (auch unabhängig) ohne
Originaltext, #327 ohne Auswirkung bestätigt, #314 erledigt, Dateigrenzen eingehalten, alle drei Läufe grün. Aber die Zuordnung
der roten Bereiche – der Zweck dieses Teils als Grundlage des Gesamtabschlusses – stuft die fehlende Spielerstatistik O3:2508
(1.923 Byte) als „im Remake umgesetzt, Marker A065 veraltet“ ein; der empfohlene Schritt „A065 anpassen“ würde eine echte Lücke
verdecken. Fix klein (nur Doku/Klassen-CSV, keine Farbänderung): Delta-Prüfung der Leitstelle genügt.

Erwartet offen, bestätigt: Plattformgruppe rot (1.279 Byte, nicht umgefärbt), O3:2C8B, 0431:1A63, 0431:0241/0C38, Gruppe
„Fundstelle fehlt“, Marker A059/A063 – alles Entscheidung im Gesamtabschluss.

## 2. Befunde

**P2-1 – Spielerstatistik O3:2508 (und Dialog Add O3:5717) fehlen im Remake, Bericht nennt sie umgesetzt.**
[README.md:51](https://github.com/kaaasi/bomb-redone/blob/bbe678b72939d6683d1394039ee7c89cbae4cbbf/docs/analyse/abdeckung-grafik/README.md#L51)
(„im Remake umgesetzt (`ScoreScreen`), rot nur wegen `[APPROX]` A065 … Marker A065 anpassen“), gleichlautend Spalte Verdacht von
A065 in `docs/analyse/restliste-v1-klassen.csv:66` („teils veraltet: Add und Statistik O3:2508 in ScoreScreen umgesetzt“). Im
Quelltext erkennt `ScoreScreen` nur die **Auswahl** (Taste/Klick → `ScoreChoice.Statistics`/`Add`); der Aufrufer bleibt stehen:
[ScoreBattleFlow.cs:137](https://github.com/kaaasi/bomb-redone/blob/bbe678b72939d6683d1394039ee7c89cbae4cbbf/src/BombRedone.UI/Screens/ScoreBattleFlow.cs#L137)
`return choice is ScoreChoice.Continue or ScoreChoice.Save ? Next() : screen;`. Beleg (erfolglose Codesuche am Head):
```
grep -rn "ScoreChoice.Statistics" src | grep -v return        → (leer)
grep -rni "statistic" src --include=*.cs | grep -v "UI/Screens/Score"   → nur TeamStandings.cs:48 (Kommentar)
grep -rn "2508" src --include=*.cs     → ScoreScreen.cs:19 (Enum-Kommentar), ScoreBattleFlow.cs:13 ([APPROX] A065), DeathExplosion.cs:370 (O5)
grep -rn "AddGames" src                → nur die Definition BattleSequence.cs:148, kein Aufrufer
```
A065 („Add und Statistik nicht Teil dieses Pakets: der Bildschirm bleibt“) ist damit **zutreffend**, nicht veraltet. Folgen:
O3:2508 gehört in die Gruppe „Offen, nicht geplant“ (wie O3:2C8B, Entscheidung Nutzer), nicht „Marker veraltet“; die Hilfen
O3:5443/O3:5587 stehen in „Umgesetzt, Fundstelle fehlt“ mit „Aufrufer sind umgesetzt“, ihr Aufrufer O3:5717 ist aber nur im
Kern (`AddGames`, ungenutzt) vorhanden und in der Karte grün (umgesetzt, A065=V zählt nicht). Fix: Zeile 51 und 55 sowie die
Spalte Verdacht von A065 berichtigen, offene Lücke „Statistik Spieler/Team, Dialog Add“ als Entscheidung des Nutzers führen.
Der Fehler stammt aus Teil 3 (`main`), wird hier aber als Stand am Rundenende bestätigt.

**P3-1 – „in `farben.csv` ändern sich nur Zeilennummern“ stimmt nicht ganz.**
[README.md:31](https://github.com/kaaasi/bomb-redone/blob/bbe678b72939d6683d1394039ee7c89cbae4cbbf/docs/analyse/abdeckung-grafik/README.md#L31)
und PR-Text. Probe (Fundstellen ohne Zeilennummer, `DesktopGame`→`GameFlow` gleichgesetzt, alt `origin/main` gegen Head): 7
Funktionen mit neuen Fundstellen – `O3:0000`, `O4:0000`, `O9:0040`, `O9:092E` (`docs/analyse/bildvergleich-s7.md`), `O8:0984`
(dazu `docs/analyse/ton.md`), `O3:7566`, `O4:3426` (zusätzliche Fundstelle `GameFlow.cs`). Spalten außer `fundstellen` identisch,
Farben unverändert – die Kernaussage hält. Fix: Satz auf „Zeilennummern und neue Fundstellen aus `abgleich-s7`/#328, keine
Farbänderung“ ändern.

**P3-2 (Hinweis) – Mutationszahl im PR.** Mit neuem `TEXT_SEP` und ohne die drei neuen `TEXT_OK`-Einträge meldet `--textprobe` bei
mir 8 Treffer ohne Begründung (Rückgabe 1), der PR nennt 5. Richtung stimmt (rot vorher, grün nachher); vermutlich zählt der PR
Wörter statt Fundstellen. Keine Änderung nötig.

## 3. Ausgeführte Prüfungen

- Zugriff `git ls-remote https://github.com/kaaasi/bomb-referenz HEAD` → `1b58469`; `fetch-reference.sh`, `bilder`, `ton`;
  `setup-workspace.sh`, SDK 10.0.402.
- **Deterministisch:** `abdeckung_grafik.py gamedata --out run{1,2} --stand origin/main` → `diff -r run1 run2` leer, stdout `cmp`
  gleich; `diff -r run1 docs/analyse/abdeckung-grafik` → nur `README.md` (handgeschrieben) fehlt = eingecheckter Stand bytegleich.
  `markerliste.py --write` → Rückgabe 0, `git status --porcelain` leer. Ausgabe „Probe: Bytes True Anzahl True“.
- **#327:** alle Werkzeuge in Kopie, `bombre.py` aus `f771efe^` (`1b65bbc`, vor #327; Diff bestätigt alte `far_calls` ohne
  Überlappung) → `abdeckung_grafik.py --repo .` → `diff -r` mit run1 leer, stdout bytegleich. `funktionskarte.py` ruft
  `far_calls` nicht auf (`grep`). Behauptung bestätigt.
- **Textprobe Werkzeug:** `--textprobe docs/analyse/abdeckung-grafik docs/analyse/restliste-v1.md docs/analyse/restliste-v1-klassen.csv`
  → „5 Dateien, 7621 Läufe …, 0 Treffer ohne Begründung“, Rückgabe 0. Gegenprobe: `Interrupt`/`Rotation`/`hardware` aus `TEXT_OK`
  entfernt (Kopie) → Rückgabe 1.
- **Textprobe unabhängig** (eigenes Skript, `BOMB.EXE`+`BOMB.OVR` cp437, alle 5 Ergebnisdateien, Läufe ≥ 8 Zeichen, auch getrimmt):
  (A) Trennung wie Plan (nicht druckbar, `, Tab ; | " ' \` < >`): 19.103 Läufe, Treffer nur `Computer`, `continue`, `BOMB.OVR`,
  `Interrupt`, `Randomize`, `Rotation`, `hardware` – alle in `TEXT_OK`. (B) strenger (Trennung an allem außer `A-Za-z0-9 .:!?-`):
  zusätzlich nur Einzelwörter `Overlay`, `Graphics` (Ordner `Core/Graphics/`). (C) Einzelwörter, auch ohne Groß-/Kleinschreibung:
  nur Fachwörter/eigene Begriffe (u. a. `Copyright` aus „Copyright-Vermerk“, `Autosave` als Wort, `directory`, `keyboard`). Kein
  Lauf aus mehreren Wörtern des Originals → kein Originaltext.
- **#314:** `TEXT_SEP` um `( ) [ ] { } =` erweitert (Diff), Begründungen in `TEXT_OK`; Stichprobe im Bericht je Farbe einzeln.
  Selbst nachgeprüft (Adresse → `farben.csv` → Bytes am Dateioffset): grün `0431:0A04`, `O10:018B`, `0CC8:0088`, `O2:52DD` Prolog
  `55 89 E5`, `12CE:0EB2`/`0E26:290C` Laufzeitbibliothek ohne Prolog; gelb `O2:04D0` A054=K, `12CE:1BDE` A068=K (`55 8B EC`),
  `0E26:217D` A081=K; blau `0129:0F0A` A121=E, `0C02:00BC` A025=E, `O4:44A7` A122=E, `0C48:0008` A025=E, `O3:0E1F` A086=E; grau
  `12CE:0D8D`, `0E26:3008`, `0DBD:04EE`, `0E11:00C8` ohne Fundstelle in `GREY`-Bereichen; rot `0431:0241`, `0431:1A63`,
  `0C48:02FA` ohne Fundstelle, `O3:2508` A065=V, `O10:021C`/`0129:00B7` nur dokumentiert. Klassen gegen `restliste-v1-klassen.csv`.
- **Zuordnung, Stichproben Disassembly:** Fernaufruf `9A 63 1A 31 04` (0431:1A63) einmal bei `BOMB.EXE 0xDA45` = `0C02:0385`,
  innerhalb `0C02:00BC` (911 Byte) ✓; 0431:0C38 nah gerufen von `0431:0DC9` in `0431:0C98` ✓; 0431:0241 achtmal fern aus dem
  Hauptprogramm (`0x1855`…`0x1AFB`) ✓ („Meldung beim Programmende“ plausibel). O3:2C8B fehlt (`ScoreTeamScreen.cs:52`) ✓.
  O3:2508 ✗ (P2-1).
- **Dateigrenzen:** `git diff --name-only` → 5 Spurdateien + `docs/arbeitspakete.md` (nur „Status abdeckung“, 2 Zeilen) ✓. Kein
  C#-Code. `originalschutz_pruefen.py` → „Keine Originaldateien eingecheckt.“
- **`tools/pruefen.sh` (alle drei Läufe, Head `bbe678b`):** erster Versuch ohne Bilder/Ton 152 bzw. 11 Fehler (Umgebung, fehlende
  Referenzdaten), nach `fetch-reference.sh bilder ton`:

  | Lauf | bestanden | fehlgeschlagen | übersprungen |
  |---|---:|---:|---:|
  | Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3103 | 0 | 0 |
  | Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2656 | 0 | 194 |
  | Pflichtlauf ohne Daten (scheitert wie gewollt) | 2656 | 447 | 0 |

  Ergebnis: bestanden.
- **Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Bezeichnung „Meldung beim Programmende/Abbruch“ für 0431:0241/0C38 nur
  aus Aufrufort geschlossen, nicht inhaltlich geprüft (keine Farbwirkung).

## Nachprüfung

**Reviewer:** Claude Code (geplanter Lauf „Bomb R5 abdeckung Teil 4 – Nachprüfung“, Claude Sonnet 5.5), frische Sitzung ohne
Implementierungskontext · **Datum:** 14.12.2026 · **Delta:** `bbe678b..7d08449a4dc7b7e1f9a047e7f4aa09ad0b31da1b`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer) · Geprüft: nur Delta und Befunde P2-1, P3-1.

### Merge-Empfehlung

**Ja** für Head `7d08449`: beide Befunde behoben, Farben und Summen unverändert, Textprobe 0 Treffer ohne Begründung, keine neuen
Befunde. Das Delta betrifft nur 4 Doku-Dateien (`git diff --stat`: README, `restliste-v1.md`, `restliste-v1-klassen.csv`,
`arbeitspakete.md`); kein C#, keine Werkzeuge, kein `farben.csv`.

### Befunde

- **P2-1 – behoben.** [README.md:52](https://github.com/kaaasi/bomb-redone/blob/7d08449a4dc7b7e1f9a047e7f4aa09ad0b31da1b/docs/analyse/abdeckung-grafik/README.md#L52):
  O3:2508, O3:2C8B, O3:5443, O3:5587 stehen jetzt in „Offen, nicht geplant“ (Lücke „Statistik Spieler/Team, Dialog Add“,
  Entscheidung Nutzer), A065 ist „zutreffend“; O3:5443/O3:5587 sind aus „Umgesetzt, Fundstelle fehlt“ entfernt. Beleg am Head:
  - `ScoreBattleFlow.cs:137` unverändert `return choice is ScoreChoice.Continue or ScoreChoice.Save ? Next() : screen;`
    (Add/Statistik lassen den Bildschirm stehen), `ScoreBattleFlow.cs:13` Marker A065 „not part of this package“.
  - `grep -rn "ScoreChoice.Statistics" src | grep -v return` → leer; `grep -rn "AddGames" src` → nur Definition
    `BattleSequence.cs:148`, kein Aufrufer. Aussage „`AddGames` ohne Aufrufer“ stimmt.
  - O3:5717 bleibt grün (`farben.csv`: `umgesetzt`, `grün`, A065=V, Fundstelle `BattleSequence.cs:145`); der Text sagt das offen
    („Grün nur Obergrenze, Farbe bleibt“) – korrekt, keine Farbänderung nötig.
  - Spalte Verdacht A065 in `restliste-v1-klassen.csv:66` und `restliste-v1.md:149` (gleichlautend, `diff` der beiden Zeilen:
    identischer Text): „zutreffend (Review #333 P2-1) … offen → Entscheidung Nutzer“. Der Zusatzabsatz nimmt A065 aus „veraltete
    Marker“ (A059, A063, A122-Teil) heraus. Zeile 103 „O3:2508 rot, weil die Spielerstatistik fehlt“ passt.
  - Summen: Gruppe 4.862 = 1.923 + 2.215 + 324 + 400 (`farben.csv`); „Fundstelle fehlt“ 1.738 − 724 = 1.014; alle Gruppen
    4.862 + 2.724 + 198 + 1.014 + 1.279 + 237 = 10.314 = rot gesamt.
- **P3-1 – behoben.** [README.md:31](https://github.com/kaaasi/bomb-redone/blob/7d08449a4dc7b7e1f9a047e7f4aa09ad0b31da1b/docs/analyse/abdeckung-grafik/README.md#L31)
  lautet jetzt „ändern sich nur Fundstellen: Zeilennummern und neue Fundstellen aus `abgleich-s7`/#328 (7 Funktionen …), keine
  Farbänderung“ – deckt sich mit der Probe aus dem Erstreview (7 Funktionen).
- **Neue Befunde im Delta:** keine.

### Ausgeführte Prüfungen

- **Farben/Summen unverändert:** `git diff --stat bbe678b 7d08449 -- docs/analyse/abdeckung-grafik/farben.csv` → leer. Summe je
  Farbe aus `farben.csv` (Bytes): EXE grün 43.014, grau 25.539, rot 5.064, blau 10.362, gelb 709; OVR grün 95.295, rot 5.250, blau
  19.158, gelb 264; rot gesamt 10.314 = Tabelle README Zeile 27/48. `git diff --stat -- src tests tools .github` → leer.
- **Textprobe Werkzeug:** `abdeckung_grafik.py ~/referenz/original/gamedata --textprobe docs/analyse/abdeckung-grafik
  docs/analyse/restliste-v1.md docs/analyse/restliste-v1-klassen.csv` → „5 Dateien, 7652 Läufe ab 8 Zeichen, 352 Pascal-Texte ab
  8 Zeichen, 0 Treffer ohne Begründung“ (vorher 7621 Läufe, Mehrwert nur durch die neuen Textzeilen).
- **Textprobe unabhängig:** alle 12 hinzugefügten Doku-Zeilen des Deltas, Trennung an allem außer `A-Za-z0-9 .:!?-`, Läufe
  ≥ 8 Zeichen mit Leerzeichen gegen `BOMB.EXE`+`BOMB.OVR` (cp437) → 0 Mehrwort-Treffer. Kein Originaltext.
- **`tools/pruefen.sh`:** nicht erneut ausgeführt – das Delta enthält nur Doku, kein Code, keine Tests, keine Werkzeuge
  (Erstreview-Läufe am Vorgänger-Head: 3103 / 2656 / Pflichtlauf scheitert wie gewollt). Kein Testnachweis für `7d08449` selbst.
- **Annahmen:** Die Zuordnung der Hilfen O3:5443/O3:5587 zum Dialog Add folgt dem PR-Text; im Delta nicht neu am Disassembly
  geprüft (keine Farbwirkung). Akzeptierte `[APPROX]`: keine neuen.
