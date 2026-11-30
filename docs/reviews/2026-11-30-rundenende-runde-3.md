# Review: Rundenende Runde 3 (PR #208)

Geprüft: Head `4d690e37d08c1760134dd30471736d863dfe3746`, Base `c3a6a60` (`git rev-parse HEAD` = Head, `git status --porcelain` leer).
Reviewer: Claude Sonnet 5.5, frische Sitzung, geplanter Lauf. Nur Doku (3 Dateien: `docs/arbeitspakete.md`, `docs/archiv/runde-3.md`,
`docs/entscheidungen.md`).

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Das Archiv enthält den Plan und Status der Runde 3 aus der Base ohne inhaltlichen Verlust, die
Ergebnistabelle stimmt mit den PRs, alle relativen Links lösen auf, R4-D1 bis R4-D3 sind in beiden Dateien gleich. Keine P0–P2.
Tests und `tools/pruefen.sh` nicht ausgeführt (nur Doku, kein Code, kein SDK nötig); dafür gilt die CI des PR.

## 2. Befunde

Keine P0–P2. Zwei P3 (Hinweise, kein Blocker):

- **P3-1** [`docs/archiv/runde-3.md` Z. 1](../archiv/runde-3.md): Die Überschrift der Base trug die Daten „R3-D1/D2 entschieden
  15.11.2026, Go Welle 1 15.11.2026; Welle 1 gemergt 16.11.2026; Folgespuren geplant 29.11.2026, R3-D3/D4 entschieden 29.11.2026“. Das
  Archiv nennt nur „Plan 15.11.2026, abgeschlossen 29.11.2026“. Die Daten stehen weiter in den Entscheidungsblöcken, den Statuszeilen und
  der Tabelle (Merge-Daten); es geht nichts verloren, nur die Kurzfassung in der Überschrift.
  Beleg: `diff <(git show c3a6a60:docs/arbeitspakete.md) docs/archiv/runde-3.md`, Zeile 1/8.
- **P3-2** [`docs/archiv/runde-3.md` Z. 349](../archiv/runde-3.md): Eine Zeile ist neu gegenüber der Base („29.11.2026 (Leitstelle):
  Review #202 ja, gemergt (#201); P3 #203“). Sachlich richtig (#201 und #202 gemergt 29.11.2026, #203 offen), nur nicht „ohne Änderung“
  übernommen. Kein Handlungsbedarf.

## 3. Geprüftes

**Archiv gegen Base.** `diff` Base-`arbeitspakete.md` (347 Zeilen) gegen `runde-3.md` (355 Zeilen): Unterschiede nur (a) neuer Kopf mit
Ergebnistabelle und „In Runde 4 übernommen“ (Z. 1–19), (b) Abschnittsüberschrift „Plan und Status (Stand Rundenende)“, (c) 8 Zeilen mit
Linkpräfix `../` (`analyse/…` → `../analyse/…`, `vorlagen/…` → `../vorlagen/…`, `archiv/runde-2.md` → `runde-2.md`), (d) P3-2. Der übrige
Text ist zeilengleich: Entscheidungen R3-D1–R3-D4, alle Spurabschnitte, Restlücken, Zuständigkeiten, Status.

**Links.** Skript (`python3 -I`) prüft jeden relativen Markdown-Link in `docs/archiv/runde-3.md` und `docs/arbeitspakete.md` gegen das
Dateisystem: keine Fehlstellen. Anker nicht geprüft.

**Ergebnistabelle gegen GitHub** (`gh api repos/kaaasi/bomb-redone/issues/<nr>`): #147, #148, #149, #170, #180, #190, #191, #201, #207
gemergt (16.11. bzw. 29.11.2026, passend zu den Tabellendaten); Reviews #150, #154, #162, #171, #181, #192, #193, #202 gemergt; #204
Gesamtreview (Titel „keine Freigabe für 773e3c3“) passt zu „nein an `773e3c3`“; #205 (R3-G1) und #206 (R3-G2) geschlossen, nicht
gemergt (durch Fix #207 behoben, wie in der Tabelle). `docs/reviews/2026-11-29-gesamtreview-runde-3.md` und die Reviewdateien der
Spuren existieren. Tabelle nennt je Spur nur das Haupt-Review (Nachprüfungen stehen in den Spurabschnitten) – ausreichend.

**„In Runde 4 übernommen“.** Offene Issues #203 (P3, offen) und #102 (Hinweis, offen) sind genannt. Sitzung-5-Punkte aus Base Z. 148–157
und 254–256 sind gedeckt: Punkte 6–13 (Krater bis Wertung nach Toten), Stände Nr. 2–8, Hintergrund None neu (`s4_14` zeigt Sky), Wand NO
bei Wind < 0, Klick auf den Namen (#207), `[APPROX]`-Liste (Takt Rotation R3-D4, `MaxFrameMs`, Spurpunkt/Erdrutsch, 15 ms je Flugtick,
DAC). Nicht übernommen: „`TIME` abgelehnt (R2-D3 Rückfall D)“ – bewusst abgeschlossen, daher richtig.

**R4-D1–R4-D3.** `docs/arbeitspakete.md` (Optionstabellen, „entschieden: A, Nutzer 30.11.2026“) und `docs/entscheidungen.md`
(Abschnitt „Runde 4 (30.11.2026)“): Gegenstand und gewählte Option A gleich in allen drei; die Kurzfassung in `entscheidungen.md`
weicht nur im Wortlaut ab, nicht im Inhalt. Neue Datei verweist auf die richtigen Grundlagen (`runde.md` §6.5/§6.6, `spielstand.md`).

**Erwartet offen (bestätigt).** Spuren der Runde 4 sind nicht geschnitten; der Status nennt als nächsten Schritt den Schnitt von Welle 1
(`computer-grund`) durch die nächste Leitstellen-Sitzung. Kein Abschnitt „Zuständigkeit für gemeinsame Dateien“ und keine
Branch-/Base-Angaben für Runde 4 – erwartet.

**Verweise aus anderen Dateien.** `docs/vorlagen/dosbox-aufnahme.md` (Sitzung 5: None neu, Wand NO) bleibt konsistent zum Archiv.
`leitstelle-start.md` Z. 23 verweist auf den Abschnitt „Integration …“ in `arbeitspakete.md`; er entsteht mit der nächsten Integration
neu (Vorlage, kein toter Link). Keine Treffer für `arbeitspakete.md#<anker>` außerhalb Archiv/Reviews.

## 4. Ausgeführte Prüfungen und `[APPROX]`

- `git rev-parse HEAD`, `git status --porcelain`; `git diff --stat c3a6a60 pr208` (3 Dateien, +389/−318)
- `diff` Base-Plan gegen Archiv; Linkprüfung (siehe oben); `gh api` je PR/Issue der Tabelle
- Nicht ausgeführt: `tools/pruefen.sh` (nur Doku). Originaldaten nicht geprüft.
- Neue `[APPROX]`: keine (Doku). Die im Archiv geführten `[APPROX]` sind unverändert übernommen, hier nicht neu bewertet.
