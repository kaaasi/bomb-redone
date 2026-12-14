# Review: Rundenende 5 – Archiv und Entwurf Runde 6 (PR #334)

**Reviewer:** Claude Code (geplanter Lauf „Bomb R5 Rundenende – Review“, Claude Sonnet 5.5; Sitzungsname nicht setzbar, hier genannt),
unabhängige Sitzung ohne Implementierungskontext · **Datum:** 14.12.2026 · **Base:** `74544fa` (= `main`) · **Head:** `cc80d7fb78ae32886c67b742ac08764cc9096c9f`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer). Nur Doku (2 Dateien); kein Build nötig, `tools/pruefen.sh` nicht ausgeführt.

## 1. Merge-Empfehlung

**Nein** für genau diesen Head – wegen P2-1: „In Runde 6 übernommen“ und der Entwurf lassen drei offene Punkte aus dem Rundenende
weg (rote Gruppe „Fundstelle fehlt“ 1.014 Byte, „Ohne Aufrufer“ 237 Byte, Restlücke MonoGame → `ScreenInput`). Archiv-Treue,
Links, PR-Nummern und alle Zahlen des Entwurfs stimmen; die Korrektur ist klein (Text in zwei Dateien), Delta-Prüfung genügt.

## 2. Befunde

**P2-1 – Übernahmeliste und Entwurf Runde 6 unvollständig.**
[docs/archiv/runde-5.md:15-18](https://github.com/kaaasi/bomb-redone/blob/cc80d7fb78ae32886c67b742ac08764cc9096c9f/docs/archiv/runde-5.md#L15-L18) nennt „Statistik/Add, Tastenübersicht, Meldungen, Plattformgruppe,
A059/A063/A122, #312, #318 Nr. 2, #331“. Es fehlen:
- Gruppe **„Umgesetzt, Fundstelle fehlt“** (14 Funktionen, 1.014 Byte; `README.md` der Abdeckung, Zeile „Umgesetzt, Fundstelle fehlt“:
  „in Runde 5 nicht geschehen … → Gesamtabschluss“). Im Entwurf nirgends (`grep -n "Fundstelle" docs/arbeitspakete.md` → leer).
- Gruppe **„Ohne Aufrufer“** (7 Funktionen, 237 Byte, „nicht geplant“): weder übernommen noch als bewusst offen erklärt.
- **Restlücke MonoGame → `ScreenInput`** in `DesktopGame` (PR #328 „Restlücken“; Review #330 §3 Nr. (4), Zeile „Der Restpunkt … steht
  offen im PR“): `grep -n ScreenInput docs/archiv/runde-5.md docs/arbeitspakete.md` → nur der Text im Review/PR, nicht in der Liste.
Beleg Rechnung: Entwurf deckt 4.862 + 2.724 + 198 (D1) + 1.279 (D2) = 9.063 von 10.314 Byte rot; die Differenz 1.251 Byte sind genau
diese zwei Gruppen. Die Abschlussprüfung (D1: „danach“) würde mit ungeplantem Rot starten. Fix: beide Gruppen und `ScreenInput` in
„In Runde 6 übernommen“ aufnehmen und im Entwurf einem Posten zuordnen (z. B. Kleinspur „Fundstellen/Marker“ mit A059/A063/A122).

**P3-1 – R6-D1/D3: vorhandenes Bild nicht genannt.** [arbeitspakete.md:27,51](https://github.com/kaaasi/bomb-redone/blob/cc80d7fb78ae32886c67b742ac08764cc9096c9f/docs/arbeitspakete.md#L27) (Option A „braucht Bilder
der Statistik“; D3 A „Statistik-… Bilder“). In `kaaasi/bomb-referenz` liegt `bilder/runde-1/s7_20_b-statistik-p1.png` (README Z. 760:
„Statistik Player 1 nach Spiel 22“; `bildvergleich-s7.md` Z. 102 zählt `s7_20` unter Block B). Für die **Spielerstatistik** ist also
mindestens ein Original vorhanden; offen sind Teamstatistik, Add-Dialog, Tastenübersicht (`grep -i "to add\|Tastenübersicht"` in
`bilder/runde-1/README.md` → keine Treffer). Entwurf sollte das benennen, sonst wird Option B in D3 unterbewertet.

**P3-2 – R6-D2: Beleg der Option C und Beschreibung unscharf.** [arbeitspakete.md:34-41](https://github.com/kaaasi/bomb-redone/blob/cc80d7fb78ae32886c67b742ac08764cc9096c9f/docs/arbeitspakete.md#L34-L41):
„Einhängen (`0C02:0000`/`044B`)“ und Vorteil C „Beleg schon in `re-grundlagen.md`“. `re-grundlagen.md` §1 Z. 31–32 belegt nur
`0C48` (INT 09h, G5); `0C02` heißt dort „Notsicherung BOSS“. `farben.csv` führt `0C02:0000`/`044B` als `unbekannt`; in `docs/analyse/`
kein Treffer (`grep -rn "0C02:0000\|0C02:044B" docs/analyse/*.md` → leer). Die Zuordnung „Einhängen“ steht nur im Abdeckungs-README. Außerdem
hat `0C48` neben 8 roten (509 Byte) auch `0C48:0008` blau und `0C48:0227/0269` grün (nachgebildete Tastentabelle) – „0C48 grau“ geht nur je
Funktion. Optionen/Empfehlung (B) bleiben tragfähig; Text präzisieren.

**P3-3 – Entwurfstext verändert die Abdeckung (Status, nicht Farbe).** Neulauf `abdeckung_grafik.py` (Originaldaten `bomb-referenz`,
`--stand HEAD`) auf `main` vs. Head, `diff` der `farben.csv`: Farben und Bytes identisch, aber
`0431:1A63` und `0C02:0000` wechseln `unbekannt` → `dokumentiert` (Treffer `docs/arbeitspakete.md:21,34`), `O2:05D8` bekommt
`arbeitspakete.md:35`; die Treffer `arbeitspakete.md:88/89` (`11F8:029C/02C7/02F4`) entfallen, weil `funktionskarte.py` `docs/archiv/`
nicht wertet. Das eingecheckte `farben.csv` zeigt noch `:88/:89`. Folge: Beim Gesamtabschluss-Neulauf gelten rote Lücken wegen einer
bloßen Aufgabenliste als „dokumentiert“. Fix: im Entwurf Adressen weglassen oder den Neulauf im Abschluss so lesen (ein Satz im README).

**P3-4 – Zeiger auf Verschobenes.** `docs/vorlagen/dosbox-aufnahme.md:205` („`docs/arbeitspakete.md`, Runde 5“) und
`tools/reverse-engineering/abdeckung_grafik.py:24` („acceptance (4) in docs/arbeitspakete.md, spur abdeckung“) verweisen auf Text, der jetzt in
`docs/archiv/runde-5.md` steht (`grep -rn "arbeitspakete.md" docs/vorlagen tools`). Zudem steht die Liste „allein die Leitstelle“
(`AGENTS.md` §2.5 „weitere laut `docs/arbeitspakete.md`“) nur noch im Archiv ([runde-5.md:212-218](https://github.com/kaaasi/bomb-redone/blob/cc80d7fb78ae32886c67b742ac08764cc9096c9f/docs/archiv/runde-5.md#L212-L218));
der Entwurf sagt „Regeln wie Runde 5“. Beim Schneiden der Spuren wieder aufnehmen; Zeiger bei Gelegenheit nachziehen.

**P3-5 – Issue-Schluss.** PR-Text „Refs #326, #331“: #326 ist vollständig erledigt (`diff` Archiv gegen `main`: #260-Zeile 203, Prüftext T1
Zeilen 168/184, Doppelklammer Zeile 146/147) → `Fixes #326` hätte es geschlossen; es ist weiter offen (`gh api issues/326`). #331 Teil 2/3
(Rundung `ton.md` §10.1, Boss-Taste) stehen in der Übernahme, aber ohne Posten im Entwurf (gehört zu P2-1-Fix).

## 3. Geprüft ohne Befund (Auftrag 1–3)

1. **Archiv = `main`-Abschnitt.** `sed -n 11,256p` (main) gegen `sed -n 22,268p` (Archiv): `diff` zeigt genau 7 Hunks: Links (Z. 3–5), Doppelklammer
   (146/147), Prüftext T1 (168, 184), #260 (203), Statuszeile (+1) – sonst identisch. 105 → 108 nur in Z. 4 des Abschnitts; übrige „105“ (Z. 101, 117,
   187, 189) sind Planhistorie, in #331 nicht gefordert. Alle relativen Links beider Dateien lösen auf (Skript über alle `](…)`, 0 kaputt).
   Ergebnistabelle: 22 PRs in `kaaasi/bomb-redone` + bomb-referenz#23/#24 per `gh api` geprüft, alle gemergt (#183 geschlossen ohne Merge), Titel/Branch passen
   zu den Zeilen; Zuordnung Review ↔ PR stimmt (#303↔#299, #319↔#310, #324↔#321, #313↔#309, #333↔#332, #329↔#327, #330↔#328).
2. **Übernahme geprüft** gegen offene Issues (#312, #318, #326, #331 – alle vier genannt oder behoben), README „Zuordnung der roten Bereiche“
   (Gruppen 1, 2, 3, 5 ✓; 4 und 6 fehlen → P2-1), Reviews 12-11…12-14 (offen: Sitzung-7-Altpunkte P3-3/N-2 erledigt durch Ablage; `ScreenInput` → P2-1).
3. **Entwurf Zahlen** gegen `farben.csv` (Skript, 44 rote Funktionen): 4.862 (4 Fkt.), 2.724, 198 (2), 1.279 (8 + 8 Fkt.), 1.014 (14), 237 (7); Summe
   10.314 ✓. Je Entscheidung 4/4/3 Optionen mit Vor-/Nachteilen und Empfehlung (`AGENTS.md` §2.9 ✓); D3-Schluss („Prozeduren schon grün/blau“) gedeckt
   durch README. Abschlussprüfung: `anhang.md` Z. 53 (vor v1.0) ✓.

## 4. Ausgeführte Prüfungen und Annahmen

- `git diff --stat origin/main...origin/prozess/rundenende-5`; `diff` der Abschnitte; Linkprüfung (Python); `gh api` zu 24 PRs, Issues #312/#318/#325/#326/#331/#302/#320.
- `abdeckung_grafik.py` mit `~/bomb-referenz/original/gamedata` auf `main` (`74544fa`) und Head: Ausgabe von `main` entspricht dem eingecheckten `farben.csv` bis auf
  eine Zeile; keine Farbänderung. `tools/pruefen.sh` nicht ausgeführt (nur Doku), CI auf dem Head: keine Check-Runs gemeldet (Annahme: Pfadfilter).
- Keine `[APPROX]` betroffen. Annahme: Rundenende-PR ändert keinen Code; Existenz weiterer Aufnahmebilder (Team, Add, Tasten) nur per README-Suche belegt.

## 5. Nachprüfung (Delta `cc80d7f..b559ff3`)

**Prüfer:** Claude Code (geplanter Lauf „Bomb R5 Rundenende – Nachprüfung“, Claude Sonnet 5.5), frische Sitzung ohne Implementierungskontext ·
**Datum:** 14.12.2026 · **Head PR #334:** `b559ff3f890b98eaf3c1d42ebab1b9ce4cbd59bb` (`gh api pulls/334` = Head). Geprüft nur das Delta
(4 Dateien, `git diff cc80d7f b559ff3`), `tools/pruefen.sh` nicht ausgeführt (nur Doku und Kommentar im Skript).

### Empfehlung: **Ja** (Merge von #334 am Head `b559ff3`, nach Merge-Prüfung der Leitstelle)

| Befund | Ergebnis | Beleg |
|---|---|---|
| P2-1 | behoben | `docs/archiv/runde-5.md:15-20` nennt jetzt „Umgesetzt, Fundstelle fehlt“ (14 Fkt., 1.014 Byte), „Ohne Aufrufer“ (7 Fkt., 237 Byte), `ScreenInput` (#328, Review #330 §3). Entwurf: Abschnitt „Ohne Entscheidung geplant“ mit Kleinspur „Fundstellen und Marker“ (beide Gruppen, A059/A063/A122), P3-Lauf (#331 Rest, `ScreenInput`), Abschlussprüfung. Gruppennamen und Bytes stimmen mit `analyse/abdeckung-grafik/README.md` Z. 55/57 überein. Rechnung 4.862 + 2.724 + 198 + 1.279 + 1.014 + 237 = 10.314 ✓ (= Summe der 44 roten Funktionen, Neulauf). |
| P3-1 | behoben | `arbeitspakete.md` R6-D1/D3 nennen `s7_20`; Datei `bilder/runde-1/s7_20_b-statistik-p1.png` im Referenz-Repo vorhanden (README Z. 760). Option A/D3-A nennen nur noch fehlende Bilder (Team, Add, Tasten). |
| P3-2 | behoben | R6-D2 ohne Adressen: Option C = nur INT-09h-Handler (Beleg `re-grundlagen.md` Z. 32, G5), „je Funktion“, Tastentabelle nachgebildet; Zweck der übrigen Funktionen als „in `docs/analyse/` noch nicht belegt“. Gruppenname „Plattform, Kandidat grau“ = README Z. 56. |
| P3-3 | behoben | `abdeckung_grafik.py` mit Originaldaten (`bomb-referenz`) auf Head und auf `main` (`74544fa`): **keine Adresse roter Funktionen in `docs/arbeitspakete.md`** (`grep` Adressmuster im Head-`arbeitspakete.md` → 0 Treffer; in `farben.csv` des Neulaufs kein roter Eintrag mit `arbeitspakete.md`; 44 rote Funktionen, 10.314 Byte, wie vorher). Farben `main` ↔ Head identisch; Unterschied nur die Treffer `arbeitspakete.md:88/89/248` bei `11F8:029C/02C7/02F4` und `O3:2508`, die im Head entfallen (`diff farben.csv`, 3 Zeilen). Entwurf hat zudem den Hinweis, dass Adressen in Plänen die Karte färben. Die im Head verbliebenen Treffer `arbeitspakete.md:88/89` der Review §P3-3 sind nicht mehr vorhanden: Zeilen 88/89 sind jetzt Text ohne Adressen (`grep` → 0). |
| P3-4 | behoben | `dosbox-aufnahme.md:205` → „#296; Plan in `docs/archiv/runde-5.md`“; Kommentar `abdeckung_grafik.py:24` → „now in docs/archiv/runde-5.md“ (nur Kommentar, `python3 -I` läuft fehlerfrei); Zuständigkeit: Entwurf verweist auf `docs/archiv/runde-5.md`, Abschnitt „Zuständigkeit für gemeinsame Dateien (Runde 5)“ existiert (Z. 214). |
| P3-5 | behoben (Hinweis) | Commit `b559ff3` trägt `Fixes #326` (Merge per Merge-Commit auf `main` schließt #326); PR-Text zeigt weiter „Refs #326, #331“ – unkritisch, #331 bleibt bewusst offen (Rest im P3-Lauf, siehe P2-1). Vor dem Merge prüfen, dass #326 danach geschlossen ist. |

**Mergeable:** `gh api pulls/334` → `mergeable: true`, `mergeable_state: clean`, nicht Draft, Base `main`. `origin/main` = `74544fa` = Merge-Base (kein weiterer Merge seit Base; Fast-Forward-Lage, keine Konflikte). Links in `arbeitspakete.md` und `archiv/runde-5.md`: 0 kaputt (Skript).

**Neue Befunde im geänderten Teil:** keine.

**Annahmen:** Teamstatistik/Add/Tasten ohne Bild nur per README-Suche belegt (wie §4). CI auf dem Head nicht ausgewertet (Pfadfilter, keine Check-Runs).
