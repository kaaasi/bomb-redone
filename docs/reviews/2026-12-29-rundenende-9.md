# Erstreview Rundenende 9 (PR #506, nur Doku)

- **PR:** #506 · **Base:** `c643d6d5b7d2c311df25a98c35dcd8be9b622520` · **Head:** `d150c3158973e5507b9732073a8fe4f0df04c973`
- **Reviewer:** Claude Code (konfiguriert: Opus 5.6), eigene Sitzung ohne Umsetzungskontext · Bomb R9 rundenende – Erstreview · 29.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Plan und Status sind vollständig übernommen, Ergebnisse, Entscheidungen und Issues stimmen mit den Quellen überein,
alle Links lösen auf. Zwei P3: In den offenen Proben fehlt ein nur teilweise geprüfter Punkt, und in der Ergebnistabelle fehlt ein Fixlauf.
Beides lässt sich vor dem Merge oder mit dem Plan der Runde 10 ergänzen.

## 2. Befunde

### P3-1: Punkt E der Windows-Probe (schnelles Tippen) fehlt im Archiv und in den offenen Proben

[`docs/archiv/runde-9.md`, „Probe unter Windows“ und „Offen“](https://github.com/kaaasi/bomb-redone/blob/d150c3158973e5507b9732073a8fe4f0df04c973/docs/archiv/runde-9.md?plain=1#L24-L30),
[`docs/arbeitspakete.md`, „Offene Proben“](https://github.com/kaaasi/bomb-redone/blob/d150c3158973e5507b9732073a8fe4f0df04c973/docs/arbeitspakete.md?plain=1#L21-L32):
Der [Bericht](https://github.com/kaaasi/bomb-redone/pull/489#issuecomment-8193116577) nennt E „nur teilweise prüfbar“: Überlappende Drücke kann das
Werkzeug nicht erzeugen, und ob H zählt, war ohne gekaufte Lenkung nicht zu sehen. Gerade die Überlappung (R9-D10, #494) ist unter Windows also
ungeprüft. Das Archiv zählt die bestandenen Punkte und die zwei Fehler auf, E kommt weder dort noch unter „Offen“ vor.

- **Beleg:** `git show d150c31:<datei> | grep -c -E 'Schnelles Tippen|Punkt E|Überlappende Drücke|899,241|neue Testversion'` liefert für beide Dateien 0.
  Alle übrigen Punkte des Berichts sind erfasst (Tabelle in Abschnitt 3).
- **Gehört dazu:** Die Probe lief auf `4d290a8`, also vor #498. Drücke im selben Bild und das Verfallen vor MIRV-Dialog und Zielwahl (R9-D11, R9-D13)
  hat unter Windows noch niemand geprüft; #498 und sein Erstreview nennen das ausdrücklich.
- **Neue Testversion:** Die Übergabe von #503 verlangt sie für die Vollbild-Probe. In `arbeitspakete.md` steht das nicht, und der Eintrag hat anders
  als der zum Controller keinen Link.
- **Vorschlag** für „Offene Proben“ (dazu „schnelles Tippen“ unter „Offen“ im Archiv):
  - Vor der Liste: „Nötig ist eine neue Testversion mit #498 und #503.“
  - Neuer Punkt: „**Schnelles Tippen** (Punkt E): mit zwei Fingern überlappend I und Tab, mit gekaufter Lenkung H und BildAuf: Jeder Druck zählt einmal.
    Mit MIRV und mit Lenkung mehrmals schnell feuern: Dialog und Zielwahl bleiben offen.“
  - Bei „Vollbild“ den Link auf die [Übergabe von #503](https://github.com/kaaasi/bomb-redone/pull/503#issuecomment-8198321103).
- **Nebenbei:** Die einmalige Fensterlage 899,241 aus dem Bericht ist ungeklärt (#503: kein Weg im Code gefunden) und steht nur noch im geschlossenen
  #500. Ein Halbsatz im Archiv genügt.

### P3-2: Bei `einstellungen` fehlen Fixlauf und Delta-Prüfung

[`docs/archiv/runde-9.md`, Ergebnistabelle](https://github.com/kaaasi/bomb-redone/blob/d150c3158973e5507b9732073a8fe4f0df04c973/docs/archiv/runde-9.md?plain=1#L7-L15)
nennt für #482 nur „Erstreview #487“. Bei `gamepad` und `p3-runde-9` stehen Fixlauf und Delta-Prüfung dabei, hier nicht. So sieht es aus, als sei der
vom Erstreview geprüfte Stand gemergt worden.

- **Beleg:** #487 prüfte `5a894de`, gemergt wurde `522164c` (`gh api repos/kaaasi/bomb-redone/pulls/482 --jq .head.sha`). Der Merge-Kommentar in #482
  nennt „Delta `5a894de..522164c` geprüft durch Leitstelle“.
- **Vorschlag:** „#482 (Erstreview #487, Fixlauf, Delta-Prüfung der Leitstelle)“.

## 3. Ausgeführte Prüfungen

**Entfallen (nur Doku):** Build, `tools/pruefen.sh` und Originaldaten sind für diesen PR nicht nötig und nicht gelaufen. Auf dem Head gibt es keine
Check-Runs (`paths-ignore`). `git diff --stat` Base..Head: nur drei Dateien unter `docs/`; `git diff --check` ohne Meldung;
`originalschutz_pruefen.py`: keine Originaldateien.

**(1) Aussagen im Archiv:**

| Aussage | Ergebnis |
|---|---|
| PRs und Erstreviews der sieben Zeilen | alle gemergt, Zuordnung und Urteile stimmen; Ausnahme P3-2 |
| erledigte Issues #466, #472, #478, #484, #493, #496, #500 | geschlossen, jeweils beim Merge des genannten PR |
| Gesamtreview #497: Codex, „ja“ für `4d290a8`, ein P3 zu F1, mit #498 behoben | stimmt; #498 und #503 sind danach gemergt |
| R9-D1 bis R9-D13 | alle in `entscheidungen.md`; die im Archiv genannten Inhalte (D2, D5, D7, D10 bis D13) stimmen |
| Korrekturen am Ablauf, Grenzen in `zug.md` §9 | stimmt |
| Vollbild: Ursache nicht belegt, unter Linux und Wine nicht aufgetreten | stimmt mit #503 und #504 überein |
| Aufzeichnungen Format 3, nur mit genau derselben Version | `RecordingFormat.Version = 3`; `docs/spielen.md` ebenso |
| offene Issues #502, #505 | offen, beide P3; sonst kein offenes Issue |

**(2) Übernahme:** `diff` des Abschnitts ab „Aktuelle Runde“ (Base, 154 Zeilen) gegen den Abschnitt im Archiv (158 Zeilen). Unterschiede: Überschrift
ohne „Aktuelle Runde:“, zwei angepasste Links, die drei Zeilen zu Punkt J aus #499 und die neue Statuszeile. Sonst zeichengleich.

**(3) Offene Proben:**

| Quelle | Ergebnis |
|---|---|
| Bericht, A bis C, G, H | bestanden, im Archiv genannt |
| Bericht, D und I | Fehler, mit #503 behoben, Nachprüfung offen und eingetragen |
| Bericht, E | **fehlt** (P3-1) |
| Bericht, F | bestanden; das Urteil zum Ton ist eingetragen |
| Bericht, J, und #499 | eingetragen mit Termin, Ablauf, Erwartung und Zustimmung; nur Zeilenumbrüche und das Wort „offen“ weichen von #499 ab |
| Bericht, K | eingetragen; die verlinkten Schritte gelten laut Fixlauf in #489 weiter |
| Übergabe #503, vier Schritte | per Verweis eingetragen; Hinweis auf die neue Testversion fehlt (P3-1) |
| `2026-12-29-vollbild.md`, P3-2 | Mausklick, Alt+Tab und Minimieren eingetragen |

Der Commit von #499 (`4366dba`) ist Vorfahr des Heads; sein Inhalt kommt mit dem Merge von #506 auf `main`.

**(4) Links, Katalog, Runde 10:** Alle relativen Links und in Backticks genannten Doku-Dateien der drei Dateien sind vorhanden, beide verlinkten
Kommentare in #489 abrufbar. E3 und E4 sind als erledigt markiert. Die Reihenfolge in Katalog und `arbeitspakete.md` (E11, E7 oder E8 nach Wahl des
Nutzers) passt zu R7-D11 = A. Kein anderes Dokument verweist noch auf eine laufende Runde 9.

**Erwartet offen, bestätigt:** #502, #505 und die Proben des Nutzers unter Windows.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen:** Den Windows-Bericht habe ich als Quelle genommen, nicht nachgestellt.
