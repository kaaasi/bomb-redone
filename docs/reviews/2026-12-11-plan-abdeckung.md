# Review: Plan Nebenspur `abdeckung` (PR #297)

- Prüfer: Claude Sonnet 5.5, frische Sitzung „Bomb R5 abdeckung Plan – Review“, kein Anteil an Plan oder #183.
- Geprüft: PR #297 Head `1f82f8a371d566376ea049889d5373f337a54730` (Base `main` `121f089`, nur `docs/arbeitspakete.md`, +25 −3);
  Vergleich mit Draft-PR #183 Head `aa1341b06c01e605262d58ba5a62891d4058e83b` (Base `af4ad17`).
- Art: reine Doku-Prüfung; kein C#-Code, daher kein `tools/pruefen.sh`. Werkzeugläufe unten mit Originaldaten aus dem Referenz-Repo.

## 1. Merge-Empfehlung

**Nein** für diesen Head (Label `review-nein`). Der Plan ist im Kern tragfähig (Dateiliste von #183 vollständig, Werkzeuge laufen auf
aktuellem `main`), enthält aber ein Ergebnis, das gegen `AGENTS.md` §2.1 verstößt (P1), eine falsche Abnahme und eine falsche
Aussage zu gemeinsamen Dateien (P2). Alles mit wenigen Zeilen im Plan behebbar; danach genügt eine Delta-Prüfung der Leitstelle
(`zusammenarbeit.md` §5 Punkt 4).

## 2. Befunde

### P1 – Ergebnisdatei `abdeckung.html` enthält wörtliche Texte aus dem Original; Abnahme prüft das nicht

- Plan: „keine Bytes des Originals in eingecheckten Dateien (Originalschutz grün)“
  ([arbeitspakete.md Z. 148–150](https://github.com/kaaasi/bomb-redone/blob/1f82f8a371d566376ea049889d5373f337a54730/docs/arbeitspakete.md?plain=1#L148-L150)).
- Beleg 1: `abdeckung_grafik.py` schreibt je Funktion `fk.hint(...)` (Spalte „Hinweis“) in `abdeckung.html`. In #183 stehen so 378
  Hinweise, davon wörtliche Pascal-Texte aus `BOMB.EXE`/`BOMB.OVR`, z. B. „TANK WARS Copyright 1990, 19“, „All Rights Reserved.“,
  „Critical Overlay Error -1“. Probe: `re.findall('„([^“]+)“', h)` über alle `h` der eingebetteten Datenliste → 121 verschiedene Texte;
  alle 121 kommen als Bytes (cp437) in `BOMB.EXE`+`BOMB.OVR` vor (121 von 121).
- Beleg 2: Auf `main` steht kein einziger dieser Texte (`grep -rI "Critical Overlay Error\|Memory Usage Summery\|All Rights Reserved"` leer).
  `docs/analyse/README.md` Z. 3–5: „keine Listings und keine Auszüge aus den Originaldateien in dieses Repository“;
  `AGENTS.md` §2.1: Originaldateien „und Ausschnitte daraus niemals committen“. Die Vorlage (`docs/vorlagen/abdeckung-grafik.md` Schritt 6)
  erlaubt „kurze Texte“ – das widerspricht der harten Regel; ein Entscheid des Nutzers dazu fehlt.
- Beleg 3: „Originalschutz grün“ beweist nichts: `.github/scripts/originalschutz_pruefen.py` prüft nur SHA-256 ganzer Dateien und
  Dateitypen; `.html`/`.csv` sind nicht gesperrt (Skript gelesen, Z. 37–41, 62–70).
- Behebung im Plan: Hinweise ohne Originaltext (nur Adresse, Größe, Aufrufer, Fundstelle im Remake) – oder Nutzerentscheid nach
  `AGENTS.md` §2.9 vorlegen; Abnahme um eine ausführbare Probe ergänzen (jede Zeichenfolge ≥ 8 Zeichen aus `farben.csv`/`abdeckung.html`
  in `BOMB.EXE`/`BOMB.OVR` suchen: 0 Treffer). `farben.csv` selbst ist unauffällig (514 Zeilen, 9 Spalten, `grund` eigene Wörter, keine `„…“`).

### P2 – „keine gemeinsamen Dateien“ ist falsch: `docs/analyse/README.md` hat drei Spuren

- Plan Z. 151 „Läuft parallel zu `ton`; keine gemeinsamen Dateien“. Aber `ton` ([Z. 96](https://github.com/kaaasi/bomb-redone/blob/1f82f8a371d566376ea049889d5373f337a54730/docs/arbeitspakete.md?plain=1#L96)),
  `abgleich-s7` (Z. 128) und `abdeckung` (Z. 145) ändern alle `docs/analyse/README.md`. #183 hängt dort Zeile 7 an
  (`diff main..#183`: `+Abdeckung: [abdeckung-grafik/] …`) – derselbe Dateiende-Bereich, den `ton` für „Eintrag“ braucht → Rebase-Konflikt
  beim zweiten Merge. Sonst keine Überschneidung: `ton*.py` ≠ `funktionskarte/markerliste/abdeckung_grafik.py`; `tools/reverse-engineering/README.md`
  nennt nur `abdeckung`.
- Behebung: Satz streichen oder präzisieren („gemeinsam: `docs/analyse/README.md`, je eine eigene Zeile; wer später mergt, rebased“).

### P2 – Ausnahme für `docs/vorlagen/abdeckung-grafik.md` widerspricht dem Zuständigkeitsabschnitt

- Z. 156: „`docs/vorlagen/*` … allein die Leitstelle“; Z. 157 ergänzt nur „Nebenspur nur `abdeckung`“ für ihre „Dateien“. Die Ausnahme steht
  nur in der Dateiliste (Z. 145–147), nicht in der Zuständigkeitsliste → zwei Aussagen. Vertretbar ist sie, weil die Datei neu ist und
  keine bestehende Vorlage berührt; dann aber Z. 156 anpassen („außer `abdeckung-grafik.md`“) und festlegen, was die Spur ändern darf.
- Die Vorlage in #183 passt nicht zum Plan: „Modell: Claude Sonnet 5.5 reicht“ (Plan: Opus 5.5); „Nur lesen: kein `--write`“ (Plan
  schreibt die Restliste neu; `markerliste.py --write`); „Stand: `af4ad17`“ in README/HTML. Spur muss diese Stellen mitziehen – im Plan nennen.
- Vollständigkeit der Dateiliste: bestätigt. `gh api repos/kaaasi/bomb-redone/pulls/183/files` = 11 Dateien (README-Verweis, 3 Dateien
  in `abdeckung-grafik/`, `restliste-v1.md`, `restliste-v1-klassen.csv`, Vorlage, `tools/…/README.md`, 3 Skripte); alle stehen im Plan
  (`restliste-v1*` deckt beide). Leitstellen-Dateien (`AGENTS.md`, `CLAUDE.md`, `docs/prozess/*`, `entscheidungen.md`, `.github/*`,
  `tools/pruefen*.sh`, `.gitignore`) fasst #183 nicht an.

### P2 – Übernahmeweg (`zusammenarbeit.md` §2) nicht klar

- #183 hat **keinen** Kommentar (`gh api repos/kaaasi/bomb-redone/issues/183/comments` → leer), Bearbeiter laut Beschreibung „Claude
  (Leitstelle, Opus 5.5)“. `zusammenarbeit.md` §2: „Bearbeiter ohne Übergabekommentar → nicht anfangen“; `spur-start.md` Schritt 3 und
  „Teile und Fortsetzung“ Nr. 7: nie eine fremde Spur fortsetzen. Plan Z. 139: „nach Übergabe der Leitstelle übernehmen“ – sagt weder, dass
  die Leitstelle die Übergabe **vor dem Go** als Kommentar in #183 schreibt (Head `aa1341b`, `Bearbeiter: frei`, Vorlage `handoffs/VORLAGE.md`),
  noch dass der Lauf Head = `aa1341b` prüft.
- Branch/Rebase unklar: `spur-start.md` „Teile und Fortsetzung“ Nr. 2 legt `paket/<spur>` von aktuellem `main` an; der Plan nutzt `prozess/abdeckung-grafik`
  und „auf `main` rebasen“. Der Branch liegt 194 Commits hinter `main` (`git log af4ad17..origin/main`), ein Rebase braucht Force-Push, den die
  Freigabeprüfung ablehnen kann (`CLAUDE.md`: dann Folge-Commit). Zu klären im Plan: entweder Rebase mit `--force-with-lease` (erlaubt nur auf eigenem
  Branch, `zusammenarbeit.md` §4) oder `main` in den Branch mergen oder neuer Branch `paket/abdeckung` mit den 11 Dateien und #183 schließen
  mit Verweis. Dazu Namensschema (`AGENTS.md` §6: PR/Lauf `Bomb R5 abdeckung – <Art>`) und dass #183 Draft bleibt bis zum Spurende.

### P2 – Abnahme „Summen der Farben = Größe der Dateien“ ist nicht erfüllbar

- Beleg: `unzip -l original/bomb32.zip` → `BOMB.EXE` 106.192 + `BOMB.OVR` 127.951 = 234.143 Byte; die Karte (und #183-README „Probe“) summiert
  514 Funktionen = **204.655** Byte (Lauf unten: „Probe: Bytes True Anzahl True“). Die Summe der Farben ist die Summe der erkannten Funktionen, nicht die Dateigröße;
  29.488 Byte (Köpfe, Tabellen, Daten) sind nicht Teil der Karte.
- Behebung: „Summe der Farben = Summe der Funktionsgrößen der Karte (Ausgabe „Probe“ wahr); nicht erfasste Bytes der Dateien (Differenz) im Bericht
  benennen“.

### P2 – Ziel und Reihenfolge passen nicht zusammen: Ergebnis ist am Rundenende veraltet

- Ziel Z. 136: „Grundlage für den Gesamtabschluss nach Runde 5“. Die Spur läuft aber parallel zu `ton` (ändert Marker in `src/`, neue `[ORIGINAL]`/`[APPROX]`)
  und vor `abgleich-s7`; die Ablauf-Tabelle (Z. 67–68) macht „Rundenende“ nur von Welle 2 abhängig, nicht von `abdeckung`. Teil 3 soll offene Bereiche „Runde 5
  `ton`/`abgleich-s7`“ zuordnen, bevor beide fertig sind.
- Beleg (Lauf auf `main` `121f089` mit den Skripten von #183): `markerliste.py` endet mit Rückgabe **1** (42 unklassifizierte Marker ab A084, dazu
  „Klasse ohne Marker (entfallen)“ A010, A045–A047, A057, A064); `abdeckung_grafik.py` Rückgabe 0, Ergebnis jetzt grün 78,5 % / rot 5,0 % (44 Funktionen)
  gegenüber 69,8 % / 14,3 % in #183. Nach `ton` und `abgleich-s7` ändert sich das erneut; `markerliste.py` bricht dann wieder ab, weil `restliste-v1-klassen.csv` der Spur gehört.
- Behebung: Schlusslauf (Teil 2 + 3) nach Merge von `ton`/`abgleich-s7` bzw. als Voraussetzung des Gesamtabschlusses in die Ablauf-Tabelle; oder das Ziel auf
  „Stand `main` am Tag X“ begrenzen und im Plan sagen, dass der Gesamtabschluss einen Neulauf braucht.

### P3 – Determinismus: Datum im HTML

- `abdeckung_grafik.py` Z. 221: `today = datetime.date.today()` fließt in `abdeckung.html` ein. Zwei Läufe hintereinander am selben Tag: `cmp` auf `abdeckung.html` und
  `farben.csv` gleich (Beleg unten); über Mitternacht oder am Folgetag nicht. Abnahme präzisieren („Datum ausgenommen“) oder Datum als Argument.

### Bestätigt (kein Befund)

- Werkzeuge lauffähig: `abdeckung_grafik.py` auf `main` + #183-Skripten Rückgabe 0, „Probe: Bytes True Anzahl True“; in #183 identisch zum eingecheckten `farben.csv`
  (`cmp` gleich).
- Übernahme ohne Konflikt mit Code: #183 ändert nur `docs/` und `tools/reverse-engineering/`; kein C#.
- Teile, Modell, Fortsetzungen (≤ 3) und Status („geplant“, Go steht aus) sind schlüssig.

## 3. Ausgeführte Prüfungen

| Prüfung | Befehl | Ergebnis |
|---|---|---|
| Plan-Diff | `git diff origin/main origin/prozess/runde-5-abdeckung -- docs/arbeitspakete.md` | nur Plan, +25 −3, Head = `1f82f8a` |
| Dateien #183 | `gh api repos/kaaasi/bomb-redone/pulls/183/files` | 11 Dateien, alle im Plan |
| Übergabe #183 | `gh api repos/kaaasi/bomb-redone/issues/183/comments` | leer |
| Determinismus | `abdeckung_grafik.py <gamedata> --out o1|o2` auf Head `aa1341b`, `cmp` | `html-gleich`, `csv-gleich`, = eingecheckt |
| Lauf auf `main` | Skripte von #183 in Kopie von `121f089`, `markerliste.py` | Rückgabe 1, 42 unklassifiziert |
| Originaltext | 121 `„…“`-Texte aus `abdeckung.html` in `BOMB.EXE`+`BOMB.OVR` suchen | 121 von 121 gefunden |
| Dateigröße | `unzip -l original/bomb32.zip` | 106.192 + 127.951 = 234.143 ≠ 204.655 |
| CI | Check-Runs auf `1f82f8a` | keine (nur Doku, `paths-ignore`); Plan-PR mergebar, `clean` |

`tools/pruefen.sh` nicht ausgeführt (kein Code); Originaldaten für die Proben lagen vor (Referenz-Repo). Es gibt keine `[APPROX]` in diesem PR.
