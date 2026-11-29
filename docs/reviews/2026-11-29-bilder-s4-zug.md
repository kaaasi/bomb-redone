# Review PR #191 – Spur `bilder-s4-zug`: Wände, Kopfzeile, Panzerinfo (Sitzung 4, Punkte 4–5)

Geprüft: Base `4c1fde0`, Head `88bf950d3bda5cca96f23f53561e0ecc7f950466` (`git rev-parse HEAD` = Head, `git status --porcelain` leer).
Reviewer: Claude Opus 5.5, geplanter Lauf, frische Sitzung ohne Beteiligung am PR. Originaldaten, Referenzschrift und Bilder
`s4_32`–`s4_55` über `tools/claude/fetch-reference.sh` (Referenz-Repo lesbar, `git ls-remote` ok).
Gegenbeispiele erneut ausgeführt: – (keine genannt).

## 1. Merge-Empfehlung

**Ja** für Head `88bf950`. Alle drei Läufe von `tools/pruefen.sh` grün, CI (`build`) auf dem Head grün. Die Tests vergleichen den
ganzen Bildschirm (64 000 Indizes) und die DAC aller im Bild vorkommenden Farben; jede gezielte Mutation am Wandfaktor STICKY und
am Rückstoß macht sie rot (Abschnitt 3). Das zeilenweise Verfahren der Flugbilder verdeckt bei `s4_38`/`s4_42` nur die zwei
Rahmenmarken (Probe unten), keine Feldabweichung. Dateigrenzen eingehalten: nur Tests `PlayfieldShot*`/`PlayfieldTurn*`,
`zug.md`, `runde.md` §7 Nr. 4–5 und der eigene Statusabschnitt; kein `src/`, keine Datei von `bilder-s4-feld`.

Erwartet offen, bestätigt: (a) linke Randregel Wand 0 bei Wind < 0 ohne Bild (Sitzung 4 nur Wind 26; `zug.md` §8.1, `runde.md`
§7 Nr. 4 als offen geführt). (b) NO Schuss 2 Kraft 662/663 ohne Wirkung aufs Bild (Test `Neighbouring_…` erzwingt gleiches Feld);
Satz 2 Rohrwinkel 30..38 gleich, 29/39 verschieden (`The_barrel_of_record_2_bounds_its_angle`).

## 2. Befunde

Kein P0–P2.

**P3-1 – Zeilenweiser Flugvergleich begrenzt den Abstand der beiden Schritte nicht.**
[`PlayfieldShotWallSessionTests.cs` Z. 131–132](https://github.com/kaaasi/bomb-redone/blob/88bf950d3bda5cca96f23f53561e0ecc7f950466/tests/BombRedone.UI.Tests/Screens/PlayfieldShotWallSessionTests.cs#L131-L132):
`bestTop` ist das Maximum über **alle** früheren Schritte; oberer und unterer Teil dürfen beliebig weit auseinanderliegen
(bei WARP z. B. aus verschiedenen Umläufen). Heute unkritisch – Probe (temporärer Test, je Flugschritt Differenzpixel ≤ 2 gelistet):
`s4_38` passt mit Zeilen 0..190 aus Schritt 315 (Marke x 75) und 191..199 aus Schritt 323 (Marke x 84), Abstand 8 Teilschritte
(< 1 Takt, SS = 10); `s4_42` Schritte 1804/1811, Abstand 7; übrige Differenz jeweils nur `(75|84, 29|191)` bzw. `(85|90, …)`, Farbe 13/0.
Vorschlag (`p3-runde-3b`): Abstand auf ≤ SS Teilschritte begrenzen oder das gefundene Schrittpaar und die Trennzeile festschreiben,
damit eine spätere Abweichung im Feld nicht durch einen fernen Schritt gedeckt wird.

**P3-2 – Faltung über 90° (`180 − Winkel`) ist durch den Bildtest nicht festgelegt.**
[`TurnSession.cs` Z. 142](https://github.com/kaaasi/bomb-redone/blob/88bf950d3bda5cca96f23f53561e0ecc7f950466/src/BombRedone.Core/Turn/TurnSession.cs#L142)
mutiert zu `tank.Angle = 90;` → `Turns_and_tank_info_match_s4_49_to_s4_55` bleibt **grün**: `S4Session.Turn`
([Z. 160](https://github.com/kaaasi/bomb-redone/blob/88bf950d3bda5cca96f23f53561e0ecc7f950466/tests/BombRedone.UI.Tests/Screens/PlayfieldShotS4Session.cs#L160))
drückt bis zum Zielwinkel, ein zusätzlicher Tastendruck fällt nicht auf. Die Beobachtung des Nutzers (Richtung wechselt, Anzeige
zählt herunter) ist damit belegt, die genaue Regel (91 → 89, `O7:07D9`) nur durch die Disassembly. Kein Fehler im Code; Vorschlag:
Anzahl der Tastendrücke 75 → 62 ← (hier 43) im Test festhalten oder Einheitstest 90 → 89 in `Core.Tests`.

## 3. Ausgeführte Prüfungen

- `source ~/claude-tools/env.sh && dotnet --version` → `10.0.402`; `tools/pruefen.sh` (alle drei Läufe, Erstreview):

  | Lauf | bestanden | fehlgeschlagen | übersprungen |
  |---|---:|---:|---:|
  | Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2298 | 0 | 0 |
  | Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2072 | 0 | 84 |
  | Pflichtlauf ohne Daten (scheitert wie gewollt) | 2072 | 226 | 0 |

  Commit `88bf950`, Ergebnis: bestanden. CI-Check-Runs des Heads: `build` success.
- **Wandfaktoren gegen `BOMB.OVR`:** Suche nach `C7 06 D2 47` → `0x1CBE2` (`80 CE`/`18 E6`/`04 35` = 0,707106, Wand 1),
  `0x1CC17` (`81 00 …` = 1, Wand 2), `0x1CC4B` (`81 D7`/`51 D5`/`04 35` = 1,41421, Wand 3) – gleich `runde.md` §3.1 und
  `Playfield.StickyFactor/ElasticFactor/AccelerateFactor`. Aussage „STICKY prallt ab“ damit aus dem Code gedeckt.
- **Mutation Wandfaktor** STICKY → 1 (`810000000000`): 3 Tests rot (`s4_32`, `s4_33`, `Neighbouring_…` STICKY).
- **Mutation Rückstoß** `SelfDamageChance` → 1,0: `Turns_and_tank_info_…` rot (83 Pixel), `The_barrel_…` (30, 38) rot –
  Rückstoß/Bestand von `s4_51`/`s4_55` sind wirksam geprüft.
- **Mutation Faltung über 90°:** siehe P3-2 (grün geblieben).
- **NO-Rechnung** (`zug.md` §8.1), Probe mit letztem Flugschritt je Schuss: Schuss 1/2 Ende x 311,3/311,2 bei y 300 (Randregel rechts),
  Schuss 3/4 x −3418,3/−3606,3 bei y 188,6/189,8 vor dem letzten Schritt – passt zu „−3419 bzw. −3607, y ≥ 190“; Energie von Satz 1
  nach Schuss 2 = 99 (Men 99 in `s4_47`).
- Abdeckung: alle Bilder `s4_32`–`s4_55` kommen in genau einem Test vor (Zugbeginn, Rohr gedreht, Flug, Explosion, Panzerinfo).
- Proben und Mutationen nur in temporären Worktrees, danach entfernt; Arbeitskopie am Head unverändert.

**Akzeptierte `[APPROX]`:** keine neuen (PR ändert kein `src/`).
**Annahmen (nicht geprüft):** Explosionston bei NO (nur Rechnung `O6:00E0`, kein Ton im Test); Lesart der Kopfzeile als Ziel des
**nächsten** Schusses folgt aus der Pixelgleichheit, die Zuordnung in `bilder/runde-1/README.md` (Wind ohne Vorzeichen) korrigiert
der PR nur in `zug.md`, nicht im Referenz-Repo (dort nur Leitstelle/Nutzer).
