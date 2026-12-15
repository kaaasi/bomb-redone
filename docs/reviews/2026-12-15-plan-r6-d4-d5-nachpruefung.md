# Nachprüfung PR #362 – Plan R6-D4/R6-D5 (Sitzung 9, `abgleich-s9`)

Geprüft: Delta `79fd0ee3765d5a96904f3c105550ce5f484799fc..7bdaa2cbc11b46eee3ee600795a3b396984e2387` (ein Commit, drei Dokumente:
`docs/arbeitspakete.md`, `docs/entscheidungen.md`, `docs/vorlagen/dosbox-aufnahme.md`) gegen das Review
`2026-12-15-plan-r6-d4-d5.md` (PR #364). Base laut PR `a96fe0b` (= `origin/main`; `git merge-base HEAD origin/main` = `a96fe0b`, der im
Aufruf genannte `52ba161` ist älter). Sitzung ohne Mitarbeit am PR; Stand verifiziert: `git rev-parse HEAD` = Head-SHA,
`git status --porcelain` leer, `git diff --check 79fd0ee..HEAD` ohne Befund.

## 1. Merge-Empfehlung

**Ja** für Head `7bdaa2c` (nur Dokumentprüfung/Codelesen, kein Code betroffen). Alle sieben Befunde sind behoben; zwei neue P3 sind
Hinweise, die der Merge nicht aufhält.

## 2. Stand der Befunde

| Befund | Stand | Beleg |
|---|---|---|
| P1 `feld-s7e`/R6-D5 überholt | **behoben** | `git grep -n -i s7e` trifft nur [arbeitspakete.md#L165](https://github.com/kaaasi/bomb-redone/blob/7bdaa2cbc11b46eee3ee600795a3b396984e2387/docs/arbeitspakete.md#L165) (Streichvermerk), Statuszeile L201 und R6-D5 in [entscheidungen.md#L78](https://github.com/kaaasi/bomb-redone/blob/7bdaa2cbc11b46eee3ee600795a3b396984e2387/docs/entscheidungen.md#L78). Spurabschnitt, Zeitleistenzeile, „Status feld-s7e“, Abhängigkeit „Merge `feld-s7e`“ und Zuständigkeitsabsatz sind entfernt. R6-D5 begründet: #318 Nr. 1 durch #321 erledigt. Probe: `gh api repos/kaaasi/bomb-redone/pulls/363` → `closed`, nicht gemergt (stimmt mit „PR #363 geschlossen“); #318 `closed`. |
| P2 Players/Games | **behoben** | [dosbox-aufnahme.md#L336](https://github.com/kaaasi/bomb-redone/blob/7bdaa2cbc11b46eee3ee600795a3b396984e2387/docs/vorlagen/dosbox-aufnahme.md#L336): Hauptmenü, Players = 5, Games = 3. Gegen `anforderungen/menue.md` §4 (Z. 59–63): Start 2/10; Players rechts +1 (3 Tastendrücke bis 5, Grenze 10); Games links −1 (7 Drücke bis 3, Untergrenze 1) – ausführbar. Game Options nur noch Stars. |
| P2 Verlustfall | **behoben** | Sichern je Wertung nach Spiel 1 und 2 (`s9-<n>-nach-spiel-<n>.TWS`); Abbruch Nr. 4: Spiel 1 neu (höchstens zwei Versuche), ab Spiel 2 letzten Stand laden, README „Spiel <n> aus Stand“. Kein Verweis mehr auf `s9-1` (`git grep -n -E "s9-1" -- docs` → leer). Sichern in der Wertung belegt: `wertung-einkauf.md` Z. 85 (`S`), Knopf Save. |
| P2 Maus | **behoben** | Nr. 1: je Klick Bild davor mit sichtbarem Zeiger, Hotspot (x, y) = linkes oberes Pixel, Taste, Reihenfolge, Zählung beim Loslassen; deckt `bildvergleich-s7.md` §4 und `menue.md` §4 (Warten bis beide Tasten los). `abgleich-s9` verlangt dieselben Angaben („Maus mit Hotspot, Taste und Bild je Klick“). |
| P2 Dateigrenzen/Marker | **behoben** | [arbeitspakete.md L168–L180](https://github.com/kaaasi/bomb-redone/blob/7bdaa2cbc11b46eee3ee600795a3b396984e2387/docs/arbeitspakete.md#L168): `abgleich-s9` darf `tests/**/*S9*`, `bildvergleich-s9.md`, `docs/analyse/README.md` und Fixes nur in `src/BombRedone.{Core,UI,Desktop}/**`; ausgeschlossen `tools/reverse-engineering/*`, `abdeckung-grafik/*`, `restliste-v1*` – das ist die Dateiliste von `marker-abschluss` (Z. 138–140), keine Überschneidung (Pfade vorhanden: `ls tools/reverse-engineering docs/analyse`). Teil 4 läuft vorher, ändert nur Kommentare; `abgleich-s9` startet danach (Z. 74, 192), die Leitstelle klassifiziert neue Marker in der Abdeckungsprobe nach `abgleich-s9` (Z. 75); die Abnahme verlangt die Auflistung neuer Marker im PR. Schlüssig: kein Zeitraum, in dem Teil 4 und `abgleich-s9` dieselbe Datei ändern; „Teil 4 zuletzt“ ist bewusst gestrichen. |
| P3 (a) Kauf | **behoben** | „genau einen Incinerator“ (Katalog `bildschirme.md` Z. 278: 100 für 3000, passend zur Schwelle 3000 in `wertung-einkauf.md` §3). Siehe Hinweis N1. |
| P3 (b) Schluss | **behoben** | Nr. 3: kein Einkauf, Schlusswertung als Bild, **Exit**, Schlussblende, schwarzes Bild, Titelbild – wie `bildschirme.md` Z. 266 und Knopf „Exit nach dem letzten Spiel“ (`wertung-einkauf.md` Z. 83). |
| P3 (c) Sätze/Startspieler/Arten | **behoben** | `abgleich-s9`: Bildmethode `bildvergleich-s5.md` §1 (Sätze, Startspieler, `RandSeed`), Computerarten aus der Spielerauswahl; Sitzung 9: „Art je Spieler notieren“, Bild der Spielerauswahl. |
| P3 (d) 3-h-Grenze | **behoben** | Richtwert 45–60 min je Spiel; bei Erreichen der Grenze laufendes Spiel zu Ende aufnehmen, alles ablegen, Rest „offen“. |
| P3 R6-D4 wortgleich | **behoben** | R6-D4 nennt Abdeckung ohne ungeplantes Rot, Gesamtreview + Claude-Review, Fixlauf, Nachprüfung wie der Plan (Z. 189–191). |

## 3. „Besonders prüfen“

1. **Sitzung 9 ohne Rückfrage ausführbar:** ja – Hauptmenü-Bedienung (Players/Games), Sichern nach Spiel 1/2 mit Ablagename, Maus mit
   Hotspot, Kauf, Ende (Exit, Bilder bis Titel), Abbruch und Grenze sind eindeutig.
2. **`feld-s7e` vollständig entfernt:** ja (Ablauf, Zuständigkeit, Status; Probe oben); R6-D5 als hinfällig mit Grund und Datum.
3. **`abgleich-s9`:** Dateigrenzen ohne Überschneidung, Marker-Klassifikation über die Abdeckungsprobe schlüssig (siehe Tabelle).

## 4. Neue Hinweise (P3, nicht blockierend)

- **N1 – „einen Incinerator“ mehrdeutig:** Der Katalog verkauft ein Bündel (100 für 3000). Vorschlag: „ein Bündel Incinerator (100 für 3000)
  = ein Klick auf +, dann Purchase“, Bestand vorher/nachher 100 mehr; sonst könnte der Agent „einen“ als Stück lesen.
- **N2 – Fixgrenze von `abgleich-s9`:** Fixes sind auf Core/UI/Desktop begrenzt. Läge eine Ursache in `src/BombRedone.Formats`
  oder `Audio`, greift Regel 10 nicht von selbst (kein Pfad). Vorschlag: „sonst `spur-wartet`“ ergänzen.

## 5. Ausgeführte Prüfungen und Annahmen

- `git fetch origin prozess/r6-d4-d5 review/plan-r6-d4-d5`, `git checkout 7bdaa2c`, Delta gelesen, `git diff --check`, `git grep`
  (s7e, s9-1), `gh api` für PR #362/#363/#364, Issue #318; Anforderungen `menue.md` §4, `wertung-einkauf.md` §3, `bildschirme.md` §4/§5.
- `tools/pruefen.sh` **nicht ausgeführt**: Delta enthält nur Dokumente, kein Code und keine Tests; Empfehlung daher ausdrücklich
  **nur Dokumentprüfung/Codelesen**, Originaldaten nicht geprüft.
- Akzeptierte `[APPROX]`: keine betroffen. Annahme: Bildmethode und Sichern in der Wertung tragen wie in Sitzung 5/7/8 (nicht neu ausgeführt).
