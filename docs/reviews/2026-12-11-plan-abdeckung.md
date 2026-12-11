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

---

## Nachprüfung (Head `3aaf016a5fee86425def49e9096031a945952153`)

- Prüfer: Claude Sonnet 5.5, frische Sitzung „Bomb R5 abdeckung Plan – Nachprüfung“, kein Anteil an Plan oder Erstreview-Umsetzung.
- Geprüft: PR #297 Head `3aaf016` (vorher `1f82f8a`; dazwischen `721296a` Befundbehebung und Merge von `main` mit aufgelöstem Konflikt `3aaf016`).
  Beleg: `git diff 1f82f8a 3aaf016 -- docs/arbeitspakete.md AGENTS.md`; Gegenprobe `git diff origin/main origin/prozess/runde-5-abdeckung --stat`
  → nur `AGENTS.md` (+1) und `docs/arbeitspakete.md` (+40 −5), also kein fremder Anteil aus `main`. Nur Doku, kein `tools/pruefen.sh`.

### 1. Die vier genannten Befunde

| Befund | Ergebnis | Beleg |
|---|---|---|
| P1 Originaltexte in `abdeckung.html` | **behoben** (Plan), eine Nachschärfung P3 | Z. 145–149: „Keine Texte aus dem Original in Ergebnisdateien“, Spalte „Hinweis“ nur Adresse/Größe/Aufrufer/Fundstelle; Vorlage Schritt 6 „kurze Texte“ streichen; Abnahme (4) Probe auf Originaltexte mit Befehl und Ergebnis im PR (0 Treffer). |
| P2 `docs/analyse/README.md` gemeinsam | **behoben** | Z. 154–155 und 158: „gemeinsam mit `ton` und `abgleich-s7`, je eine eigene Zeile; wer später mergt, rebased“; Modellzeile wiederholt es. Der Satz „keine gemeinsamen Dateien“ ist weg. |
| P2 Ausnahme Vorlage | **behoben** | Zuständigkeit Z. 166: „`docs/vorlagen/*` (außer der neuen `abdeckung-grafik.md`, Spur `abdeckung`)“; Dateiliste nennt sie „neue Vorlage“; Änderungen (Schritt 6, Modell Opus, `--write`, Stand-SHA) stehen im Inhalt Z. 148–150. Zusätzlich `docs/originaldateien.md` und `tools/claude/*` der Leitstelle zugeordnet – stimmig. |
| P2 Übernahmeweg | **behoben** | Z. 139–143: Übergabekommentar der Leitstelle in #183 vor dem Go (`docs/handoffs/VORLAGE.md`, Head `aa1341b`, `Bearbeiter: frei`); Spur prüft Head, legt `paket/abdeckung` von aktuellem `main` an, übernimmt per `git checkout aa1341b -- <dateien>`, kein Rebase, kein Force-Push; #183 bleibt Draft und wird nach Merge geschlossen. `git cat-file -t aa1341b` → `commit`. Den Kommentar in #183 gibt es noch nicht (`issues/183/comments` leer) – laut Plan erst „vor dem Go“, also noch kein Mangel; vor dem Go prüfen. |

### 2. Neue Anmerkungen zur Behebung (P3, nicht blockierend)

- **N-1 Probe (4) unscharf:** „jede Zeichenfolge aus druckbaren Zeichen mit mindestens 8 Zeichen“ lässt offen, ob maximale Läufe oder jede 8-Zeichen-Teilfolge gemeint sind;
  Letzteres liefert Zufallstreffer (Wörter wie „Overlay“ in eigenem Text). Vorschlag: Befehl in der Spur festlegen (Läufe an Leerzeichen/Satzzeichen trennen, Treffer einzeln beurteilen und im PR begründen).
- **N-2 `git checkout aa1341b -- <dateien>` bei gemeinsamen Dateien:** gilt auch für `tools/reverse-engineering/README.md` und `docs/analyse/README.md`. Bis jetzt gleich `main` (kein Diff `af4ad17..origin/main`
  in beiden), aber wenn `ton`/`abgleich-s7` zuerst mergen, überschreibt `checkout` deren Zeilen. Besser für diese zwei Dateien nur den #183-Abschnitt/die Zeile auf `main` anwenden.

### 3. Offen aus dem Erstreview (nicht im Auftrag der Behebung, im Plan unverändert)

- **P2 Abnahme (2) „Summen der Farben = Größe der Dateien“** steht unverändert (Z. 156). Weiter nicht erfüllbar: 106.192 + 127.951 = 234.143 Byte gegen 204.655 Byte Funktionen (Erstreview §2).
  Die Spur würde ihre eigene Abnahme verfehlen. Vorschlag aus dem Erstreview: „Summe der Farben = Summe der Funktionsgrößen der Karte (Ausgabe „Probe“ wahr); nicht erfasste Bytes im Bericht benennen“.
- **P2 Ziel/Reihenfolge** unverändert (Z. 138 „Gesamtabschluss nach Runde 5“; Ablauf Z. 67–68 ohne Abhängigkeit von `abdeckung`): Ergebnis kann am Rundenende veraltet sein; Schlusslauf oder Zieleingrenzung fehlt.
- **P3 Datum** (`datetime.date.today()` im HTML) in der Abnahme „zweimal gleicher Inhalt“ nicht ausgenommen.
  Falls die Leitstelle diese bewusst auf den Spurlauf verschiebt, genügt ein Satz im Plan; ohne Satz bleibt Abnahme (2) falsch.

### 4. `AGENTS.md` §4 und Formalia

- Neue Zeile „und `Desktop → Audio (Tonausgabe) → Core`“ (Diff `1f82f8a..3aaf016`, +1) setzt **N-1 aus `docs/reviews/2026-12-11-schutz-ton.md`** um; Wortlaut deckt sich mit der Regel
  „`Desktop → Audio → Core`“ im selben Abschnitt und mit R5-D2. Sie steht ohne Leerzeile unter der Kette und liest sich als Fortsetzung des Satzes – stimmig.
  Hinweis (bekannt, N-2 des Tonreviews): `Audio.csproj` verweist heute nur auf `Formats`, nicht auf `Core`; die Zeile beschreibt den Plan von `ton`, nicht den Ist-Stand.
- Konfliktmarken: `git grep -nE '^(<<<<<<<|=======|>>>>>>>)'` auf Head `3aaf016` → keine Treffer. Zuständigkeitsabschnitt Z. 164–169 ist zusammenhängend (Leitstelle, Wellen, eigener Statusabschnitt).
- PR #297: `mergeable: true`, `mergeable_state: clean`, kein Entwurf; keine Check-Runs auf `3aaf016` (nur Doku, `paths-ignore`).

## Merge-Empfehlung (Nachprüfung)

**Nein** (Label `review-nein`), nur wegen der noch unveränderten **P2-Abnahme (2)** (nicht erfüllbar) und – falls die Leitstelle es nicht bewusst anders will – der Zielreihenfolge.
Die vier Befunde aus dem Auftrag sind behoben, `AGENTS.md`-Zeile und Konfliktauflösung sind in Ordnung. Mit einer Zeile für Abnahme (2) und einem Satz zur Reihenfolge/Datum genügt
eine Delta-Prüfung der Leitstelle; die Anmerkungen N-1/N-2 darf die Spur umsetzen.

---

## Nachprüfung 2 (Head `15eadc83b947fed3c1037a6d395b6775cd5e7b59`)

- Prüfer: Claude Sonnet 5.5, frische Sitzung „Bomb R5 abdeckung Plan – Nachprüfung 2“, kein Anteil an Plan oder früheren Reviews.
- Geprüft: PR #297 Head `15eadc8` (vorher `3aaf016`). Beleg: `git diff 3aaf016 15eadc8 --stat` → nur `docs/arbeitspakete.md` (+14 −7); nur Doku,
  kein `tools/pruefen.sh`. Konfliktmarken in `docs/arbeitspakete.md` auf `15eadc8`: keine. PR #297: `mergeable: true`, `mergeable_state: clean`.

| Punkt | Ergebnis | Beleg |
|---|---|---|
| N-1 Probe (4) unscharf | **behoben** | Abnahme (4): „jeder maximale Lauf aus druckbaren Zeichen (getrennt an Trennzeichen der Ausgabe wie Komma, Tabulator, Tags) mit mindestens 8 Zeichen … 0 Treffer oder jeder Treffer einzeln als eigenes Wort begründet, Befehl und Ergebnis im PR“. |
| N-2 `git checkout` bei gemeinsamen Dateien | **behoben** | Übernahme: „für die gemeinsamen `docs/analyse/README.md` und `tools/reverse-engineering/README.md` nur die Zeile bzw. den Abschnitt aus #183 auf den aktuellen Stand anwenden, nicht die ganze Datei“; „11 Dateien“ im Übernahmesatz zu „die Dateien“ geändert. |
| P2 Abnahme (2) Summen | **behoben** | „Summe der Farben = Summe der Funktionsgrößen der Karte (Ausgabe „Probe“ wahr), nicht erfasste Bytes von `BOMB.EXE`/`BOMB.OVR` im Bericht benannt“ – erfüllbar (Erstreview: 204.655 Byte Funktionen, Probe wahr). |
| P3 Datum | **behoben** | Abnahme (1): „das Erzeugungsdatum ist ausgenommen oder kommt aus dem Base-Commit“. |
| P2 Ziel/Reihenfolge | **teilweise behoben, ein Rest** | Neu: Teil 4 „Schlusslauf“ nach Merge `abgleich-s7` (Teile-Liste und Ablauf-Zeile 68 „Nebenspur `abdeckung` Teil 4 … Voraussetzung Merge `abgleich-s7`“). Rest siehe unten. |

### Rest zu P2 Ziel/Reihenfolge (P2, kleine Änderung)

- Die Zeile „Rundenende | P3-Lauf `p3-runde-5` (mit #291), Gesamtabschluss | Welle 2“ (Z. 69) hängt weiter nur an Welle 2, nicht an Teil 4. Das Ziel (Z. 138)
  nennt den Überblick aber „Grundlage für den Gesamtabschluss“, Teil 4 „Grundlage für den Gesamtabschluss“. Ohne Abhängigkeit kann der Gesamtabschluss
  mit dem Stand aus Teil 3 beginnen – genau der Fall des Erstreviews (veraltet nach `ton`/`abgleich-s7`).
  Behebung: Voraussetzung der Rundenende-Zeile „Welle 2, `abdeckung` Teil 4“.
- Teil 4 hat in der Ablauf-Tabelle keine Go-Angabe (Zeile 67 „Go Nutzer“ nur für Teile 1–3; Zeile 68 nur „Merge `abgleich-s7`“). `AGENTS.md` §2.8: Spuren starten
  nur nach Go; Fortsetzungen legt die Leitstelle ohne neues Go an, ein neuer Spurteil nach Merge ist keine Fortsetzung. Ein Satz genügt: entweder
  „Go für Teile 1–4 gilt für die Spur“ oder „Teil 4 nur nach Go Nutzer“. Ebenso: Teil 4 braucht einen eigenen Branch (`paket/abdeckung` ist mit Teil 3 gemergt) und
  einen eigenen Statuseintrag – im Plan nur „eigener kleiner PR“, Branchname offen (nicht blockierend, nur klären).

### Merge-Empfehlung (Nachprüfung 2)

**Nein** (Label `review-nein`), nur wegen der Rundenende-Abhängigkeit und der Go-Angabe zu Teil 4 (zwei kleine Textänderungen in `docs/arbeitspakete.md` Z. 68–69).
Alle fünf Punkte aus dem Auftrag außer P2 Ziel/Reihenfolge sind behoben; sonst keine neuen Befunde im Delta. Danach genügt eine Delta-Prüfung der Leitstelle.

---

## Nachprüfung 3 (Head `f2a05cffcb004a93175e436677659461c0f9cbee`)

- Prüfer: Claude Sonnet 5.5, frische Sitzung „Bomb R5 abdeckung Plan – Nachprüfung 3“, kein Anteil an Plan oder früheren Reviews.
- Geprüft: PR #297 Head `f2a05cf` (vorher `15eadc8`). Beleg: `git diff 15eadc8 f2a05cf --stat` → nur `docs/arbeitspakete.md` (+5 −4); nur Doku,
  kein `tools/pruefen.sh`. Konfliktmarken in `docs/arbeitspakete.md` auf `f2a05cf`: keine. PR #297: `mergeable: true`, `mergeable_state: clean`.

| Rest aus Nachprüfung 2 | Ergebnis | Beleg |
|---|---|---|
| Rundenende-Zeile ohne Abhängigkeit von Teil 4 | **behoben** | Z. 69: „Rundenende \| P3-Lauf `p3-runde-5` (mit #291, #302), Gesamtabschluss \| Welle 2, Merge `abdeckung` Teil 4“. |
| Teil 4 ohne Go-Angabe | **behoben** | Z. 67: „Go Nutzer (gilt für Teile 1–4)“; Teile-Liste Z. 155: „das Go der Spur gilt auch für diesen Teil“. Vereinbar mit `AGENTS.md` §2.8 (Go des Nutzers liegt vor, 11.12.2026). |
| Teil 4: Branch und Statuseintrag offen | **behoben** | Z. 68 und Z. 155: Branch `paket/abdeckung-schluss`, „eigener kleiner PR und Statuseintrag“. |

- Neue Referenz im Delta: #302 ist ein offenes Issue (Testlücke Desktop-Ablauf), kein PR; als P3-Posten der Runde 5 neben #291 plausibel. Kein Befund.
- Sonst keine neuen Befunde im Delta.

### Merge-Empfehlung (Nachprüfung 3)

**Ja** (Label `review-ja`). Alle Reste aus Nachprüfung 2 behoben; Delta nur Doku, PR mergeable. Merge nach der Merge-Prüfung der Leitstelle (`zusammenarbeit.md` §6) mit Head-SHA `f2a05cf`.
