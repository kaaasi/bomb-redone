# Review: Sitzung 8, Block C der DOSBox-Vorlage (PR #342)

**Reviewer:** Claude Code (geplanter Lauf „Bomb R6 Sitzung 8 Taste – Review“, Claude Sonnet 5.5; Sitzungsname nicht setzbar, hier genannt),
unabhängige Sitzung ohne Implementierungskontext · **Datum:** 14.12.2026 · **Base:** `dcc3a02` (= `main`) · **Head:** `a3d33cdf450cd31806687d15535b481e238cb358`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer). Nur Doku (1 Datei, +13/−4); kein SDK in der Sitzung, `tools/pruefen.sh` nicht ausgeführt.
Maßstab: `docs/analyse/tastenhilfe.md` §1–5 auf `paket/tastenhilfe` (Head `626a148`; §1–5 gegenüber `4c3f0df` aus dem #341-Kommentar unverändert,
geprüft mit `git diff 4c3f0df 626a148 -- docs/analyse/tastenhilfe.md`: nur §6/§7 geändert).

## 1. Merge-Empfehlung

**Nein** für genau diesen Head (nur Codelesen). Inhaltlich stimmt Block C mit §1–5 überein (F1 ohne Strg, nur in der Runde, Schließwege, Strg+Q mit
N/Y und „Game Aborted......“, `BOMB DEBUG` mit Esc, Platzhalter ersetzt, Strg+F1 = Keymapper). Für den automatischen Agenten bleiben aber vier
P2-Lücken (Reihenfolge „C zuletzt“ nicht erzwungen, Rotation im Video widerspricht der Analyse, `DEBUG`-Ablauf mehrdeutig, Rückkehr ohne Bild).
Merge-Prüfung Nr. 5 verlangt behobene P2; Korrektur klein (Text), Delta-Prüfung der Leitstelle genügt.

## 2. Befunde

Beleg bei Doku-PRs: Textstelle des Heads gegen Textstelle der Analyse (`T:` = `docs/analyse/tastenhilfe.md` auf `paket/tastenhilfe`).

**P2-1 – „Block C zuletzt“ ist nur eine Empfehlung und widerspricht der Tabelle**
[Zeile 316](https://github.com/kaaasi/bomb-redone/blob/a3d33cdf450cd31806687d15535b481e238cb358/docs/vorlagen/dosbox-aufnahme.md?plain=1#L316):
„Block C **am besten** zuletzt“; die Tabelle ([Z. 288–293](https://github.com/kaaasi/bomb-redone/blob/a3d33cdf450cd31806687d15535b481e238cb358/docs/vorlagen/dosbox-aufnahme.md?plain=1#L288))
führt C an dritter Stelle, vor D und E, und Schritt 3a der Vorlage („Empfehlung (Reihenfolge des Plans) zuerst“) empfiehlt die Tabellenreihenfolge.
Ein Agent ohne Rückfrage nimmt A, B, C, D, E; Strg+Q → Y (Schritt 3) und `BOMB DEBUG` unterbrechen dann D und E (Stände laden, Neustart mit `BOMB PT`).
Auftrag war „Block C zuletzt“. Beleg: `grep -n "zuletzt\|C – Tasten" docs/vorlagen/dosbox-aufnahme.md` → Z. 291 (Tabelle) und Z. 316 (Hinweis), keine
Reihenfolgeangabe „A, B, D, E, C“. Fix: Zeile in der Tabelle ans Ende und im Text „Reihenfolge A, B, D, E, C“ (verbindlich, auch für die Auswahl nach 3a).

**P2-2 – Video „mit Palettenrotation“ widerspricht der Analyse**
[Zeile 308–309](https://github.com/kaaasi/bomb-redone/blob/a3d33cdf450cd31806687d15535b481e238cb358/docs/vorlagen/dosbox-aufnahme.md?plain=1#L308):
„Video von etwa 5 s mit Palettenrotation; Maus bewegen“. T §3 Schritt 1 und §3.1 „Palette“: Rotation wird beim Öffnen **aus**gemacht
(`0C79:001E`), „die Rotation steht still, solange sie offen ist“; der Mauszeiger ist ebenfalls aus (`UE11:005A`). Ein Agent, der Rotation erwartet,
meldet „unsicher“ und wiederholt (Regel 4 der Vorlage), oder er hält ein Standbild für den Fehlschlag. Zu prüfen ist das Gegenteil: keine Rotation
und kein Zeiger im geöffneten Bild, beides wieder da nach dem Schließen. Fix: Video von Öffnen bis nach Esc (damit Wiederanlauf sichtbar), Erwartung
„Rotation steht, Mauszeiger unsichtbar, danach wieder“ nennen. Beachten: Start/Stopp per Computer Use haben Sekunden Verzug (Vorlage Z. 215).

**P2-3 – `BOMB DEBUG`: Ablauf mehrdeutig und teils unsichtbar**
[Zeile 313–314](https://github.com/kaaasi/bomb-redone/blob/a3d33cdf450cd31806687d15535b481e238cb358/docs/vorlagen/dosbox-aufnahme.md?plain=1#L313):
„Bild der ersten Abfrage … Press any key“, „Esc in der ersten Abfrage“. T §5: Vor dem ersten Schritt `EXITPROC INSTALL` warten **zwei Abfragen
einer anderen Prozedur** (`0DBD:01C0`, „10 `ReadKey` bis zum Hauptmenü, 8 aus `0DBD:0183`“); die zwei Schritte `CYCLER` und `TITLE` laufen schon im
Grafikmodus 13h, ihr Text ist **nicht sichtbar**, die Taste wird trotzdem abgewartet; zwischen den Schritten erscheinen ohne Abfrage „Memory Usage
Summery……“ und „Checking for Microsoft Compatible Mouse....“. Folgen: (a) Der Agent kann die „erste Abfrage“ mit einer der zwei fremden verwechseln;
dann prüft sein Esc nicht `0431:0241` (beide enden mit Rückgabewert 10, das Bild unterscheidet sich aber). (b) Bei den letzten zwei Schritten sieht er
kein „Press any key“ und hält das Programm für hängend. Fix: „Esc an der ersten Abfrage mit ‚<SCHRITT> - Press any key to continue‘ (`EXITPROC INSTALL`)“;
„die letzten zwei Schritte zeigen keinen Text (Grafikmodus), trotzdem Enter drücken“; Speicherübersicht und Mausmeldung als Bild einschließen.
Offen in der Vorlage: ob `BOMB PT DEBUG` oder `BOMB DEBUG` gilt, sagt die Vorlage nicht (alle Sitzungen starten mit `BOMB PT`, Z. 142/206);
T §5 belegt nur `DEBUG` allein → `BOMB DEBUG` ist richtig, aber ausdrücklich „ohne PT“ nennen.

**P2-4 – „Rückkehr“ wird nicht belegt**
[Zeile 308–309](https://github.com/kaaasi/bomb-redone/blob/a3d33cdf450cd31806687d15535b481e238cb358/docs/vorlagen/dosbox-aufnahme.md?plain=1#L308):
Schritt 1 verlangt nur „zurück mit Esc“, kein Bild nach der Rückkehr (anders als N in Schritt 3). T §1/§3 Schritt 7 behaupten: Bild bytegleich
wiederhergestellt, Spiel läuft an derselben Stelle weiter. Ohne Bild vor und nach dem Schließen ist diese Aussage im Original nicht belegt. Der alte
Block C hatte „Rückkehr“ ausdrücklich (`git show origin/main:docs/vorlagen/dosbox-aufnahme.md | grep -n Rückkehr` → Z. 291). Fix: je Spielertyp ein
Bild unmittelbar vor F1 und eines nach Esc.

**P3-1 – Schließwege und Nicht-Schließer ungeprüft (Verdacht, kein Fehler)**
T §1 nennt Esc, Enter, Leertaste, linke/rechte Maustaste als Schließer; F1, A, Q, F10 schließen nicht (nur Probe im Emulator, nicht im Original auf DOSBox).
Block C nutzt nur Esc. Billig ergänzbar: Spielertyp Maus mit Mausklick schließen, Typ Computer mit Leertaste, dazu einmal F1 im geöffneten Fenster (bleibt offen).

**P3-2 – „Bild, dass nichts geschieht“ (Schritt 2) kann täuschen**
[Zeile 310](https://github.com/kaaasi/bomb-redone/blob/a3d33cdf450cd31806687d15535b481e238cb358/docs/vorlagen/dosbox-aufnahme.md?plain=1#L310):
Titel und Menüs verarbeiten Tasten selbst (Titelfolge wartet auf Taste). Besser: „es erscheint keine Übersicht“ und Bild vor und nach F1. Die Eigenheit
(nach F10 + Leertaste außerhalb einer Runde wirkt F1 überall, T §1) fehlt; die Sitzung nutzt F10 nicht, ein Satz „vor Schritt 2 kein F10“ genügt.

**P3-3 – Strg+Q/Y ohne Erwartungswerte**
[Zeile 311–312](https://github.com/kaaasi/bomb-redone/blob/a3d33cdf450cd31806687d15535b481e238cb358/docs/vorlagen/dosbox-aufnahme.md?plain=1#L311):
Die Erwartung „`  Game Aborted......`“ in Zeile 1, Rückgabewert 1 (T §4) steht nicht im Block; der Agent kann nicht erkennen, ob das Bild passt, und liest den
Rückgabewert nicht ab (DOSBox: `IF ERRORLEVEL 1 ECHO ja` bzw. bei `DEBUG`/Esc `IF ERRORLEVEL 10 ECHO ja`; kein `%ERRORLEVEL%` in DOSBox 0.74). Außerdem ist die
Abfrage nur als Bild gefordert: T §6 hält „Palettenrotation steht in der Abfrage“ als `[APPROX]` (Original: läuft weiter) – ein Video von ~5 s der Abfrage würde das klären.

**P3-4 – Verweis auf Datei, die auf `main` fehlt; Zeitrahmen**
[Zeile 304–305](https://github.com/kaaasi/bomb-redone/blob/a3d33cdf450cd31806687d15535b481e238cb358/docs/vorlagen/dosbox-aufnahme.md?plain=1#L304):
`docs/analyse/tastenhilfe.md` liegt nur auf `paket/tastenhilfe` (`git ls-tree origin/main docs/analyse | grep tasten` → leer). Merge von #342 vor #341
ergibt einen toten Verweis; Reihenfolge der Merges beachten oder Satz streichen (Block ist ohnehin selbsttragend). 30 min (Z. 291) sind für 3 Spielstände
im Spiel, bis zu 3 Videos mit Sekundenverzug und rund 20 Bilder knapp; „offen“ ist erlaubt, daher nur P3. Der Satz „Steht dort noch der Platzhalter“
(Z. 281) ist nach der Ersetzung toter Text, harmlos.

## 3. Ausgeführte Prüfungen

- `git rev-parse HEAD` = `a3d33cd…`, `git status --porcelain` leer; `git diff origin/main...pr342` (nur `docs/vorlagen/dosbox-aufnahme.md`).
- Block C gegen `docs/analyse/tastenhilfe.md` §1–5 (`git show tastenhilfe:…`) Satz für Satz verglichen; §1–5 zwischen `4c3f0df` und `626a148` unverändert.
- `grep` auf Platzhalter („_(trägt“) → keiner mehr; Strg+F1-Hinweis vorhanden und richtig (DOSBox 0.74: Strg+F1 = Keymapper).
- Nicht ausgeführt: `tools/pruefen.sh` (kein `dotnet`, Doku-PR ohne Code), kein Lauf in DOSBox, keine Originaldaten. CI hat für den Head keine Check-Runs.
- Akzeptierte `[APPROX]`: keine in diesem PR. Annahme (nicht belegt): Strg+Q ist in der DOSBox-Zuordnung nicht belegt.

## 4. Nachprüfung (Delta `a3d33cd..ce09c63`)

**Prüfer:** Claude Code (geplanter Lauf „Bomb R6 Sitzung 8 Taste – Nachprüfung“, Claude Sonnet 5.5; Sitzungsname nicht setzbar, hier genannt), frische
Sitzung ohne Implementierungskontext · **Datum:** 14.12.2026 · **Head #342:** `ce09c631aa002dfed2fc9c0931d42719bf0fb82f` (`git rev-parse origin/prozess/sitzung8-taste`).
Delta: `git diff --stat a3d33cd ce09c63` → nur `docs/vorlagen/dosbox-aufnahme.md` (+22/−16). Maßstab: `docs/analyse/tastenhilfe.md` auf `paket/tastenhilfe`
(Head jetzt `409d678`; die in §0 genannten Hashes `4c3f0df`/`626a148` sind im Klon nicht mehr vorhanden, der Zweig wurde neu aufgebaut – §1–5 wurden daher
am jetzigen Stand gelesen, nicht per Diff verglichen). Kein SDK, nur Doku; `tools/pruefen.sh` nicht ausgeführt, CI hat für den Head keine Check-Runs.

### 4.1 Ergebnis je Befund

| Befund | Stand | Beleg (Head `ce09c63`, `dosbox-aufnahme.md`) gegen `T` = `tastenhilfe.md` |
|---|---|---|
| P2-1 Reihenfolge | **behoben** | Tabelle Z. 288–293 endet mit Block C; Z. 294 „**Reihenfolge verbindlich A, B, D, E, C** (auch bei der Auswahl nach Schritt 3a): C beendet das Programm.“ Schritt 3a (Z. 27) verweist auf die Reihenfolge des Plans, kein Widerspruch. |
| P2-2 Rotation im Video | **behoben** | Z. 297–298 und 307–310: Rotation und Mauszeiger „still bzw. aus“, danach wieder; Video „vom Öffnen bis nach dem Schließen“, Erwartung „Rotation steht, kein Mauszeiger, danach wieder wie vorher“. Entspricht T §3 Schritt 1 und 7, §3.1 „Palette“. |
| P2-3 `DEBUG`-Ablauf | **behoben** | Z. 317–322: „Start **ohne** `PT`“, zuerst zwei Abfragen einer anderen Prozedur (T §5: `0DBD:01C0`), dann je Schritt „`<SCHRITT> - Press any key to continue`“, erster `EXITPROC INSTALL`; Speicherübersicht und Mausmeldung ohne Abfrage genannt (Reihenfolge wie T §5); letzte zwei Schritte ohne Text, trotzdem Enter; Esc „an der Abfrage `EXITPROC INSTALL` (nicht an den zwei ersten)“, `IF ERRORLEVEL 10` (T §5: `Halt(10)`). |
| P2-4 Rückkehr | **behoben** | Z. 308–309: Bild unmittelbar vor F1, Bild der Übersicht, Video, Bild nach dem Schließen (Belegt T §3 Schritt 7 „Bildschirm bytegleich“). |
| P3-1 Schließwege | **behoben** | Z. 297 und 310–312: Tastatur Esc, Maus Mausklick, Computer Leertaste, einmal F1 im offenen Fenster; „F1, A, Q, F10 schließen nicht“ = T §1. |
| P3-2 Schritt 2 | **behoben** | Z. 314: „Bild vor und nach F1 – es erscheint **keine** Übersicht“; Z. 299–300 „Vor Schritt 2 kein F10“ (T §1 „Eigenheit des Originals“). |
| P3-3 Erwartungswerte | **behoben** | Z. 315–317: Video der Abfrage mit Frage nach der Rotation (T §4: läuft im Original weiter, T §6 `[APPROX]` Remake steht); „`  Game Aborted......`“ in Zeile 1 (T §4); `IF ERRORLEVEL 1 ECHO ja` / `IF ERRORLEVEL 2 ECHO zwei` ohne Ausgabe (`Halt(1)`). |
| P3-4 toter Verweis, Zeit, Platzhaltersatz | **behoben** | Verweis jetzt „`tastenhilfe`, PR #341“ ohne Dateipfad (PR #341 offen, Zweig `paket/tastenhilfe`); Zeit 45 min; Platzhaltersatz ersetzt durch „ist unten eingetragen (F1)“. |

### 4.2 Neue Befunde im geänderten Teil

Keine P1/P2. Zwei P3 (Verdacht bzw. Schönheit), kein Merge-Hindernis:

**P3-5 – Wie `BOMB DEBUG` ein zweites Mal gestartet wird, steht nicht da.**
Z. 321: „Enter bis zum Titel. Danach neu `BOMB DEBUG` und Esc …“. Das Programm läuft nach dem Titel weiter; der Weg zurück an die DOSBox-Eingabe
(Menü beenden? Strg+Q gilt nur in der Runde, T §1) fehlt. Ein Agent ohne Rückfrage kann hängen bleiben. Der Satz war schon im alten Block ähnlich
unbestimmt, die Zeile ist aber umgeschrieben. Fix: „Programm über das übliche Beenden (Menü/Titel) verlassen“ oder: zweiter Start gleich als eigener Schritt
„Esc an `EXITPROC INSTALL`“ und die erste Durchlauf-Aufnahme danach (dann braucht es keinen Neustart nach dem Titel, nur einen nach dem Abbruch).

**P3-6 – Zeile 281 und Zeile 321 sind überlang (184 bzw. mehr als 150 Zeichen).**
Die übrigen Absätze der Vorlage sind bei etwa 140 Zeichen umbrochen; Zeile 281 hat den Umbruch verloren („Voraussetzung … Kurzaufruf … Konfiguration, Ablage“ in einer Zeile).
Nur Form.

### 4.3 Empfehlung

**Merge: ja** für Head `ce09c63` (Delta-Prüfung; Doku-PR, Merge-Prüfung Nr. 5: alle P2 behoben, P3 offen und benannt). P3-5 kann mit dem nächsten Doku-Fix oder
vor dem Go der Sitzung 8 erledigt werden; die Leitstelle entscheidet. Merge-Reihenfolge nicht mehr wichtig (kein Dateiverweis auf `tastenhilfe.md`).

### 4.4 Ausgeführte Prüfungen (Nachprüfung)

- `git rev-parse origin/prozess/sitzung8-taste` = `ce09c63…`; `gh api pulls/342` → offen, Label `review-nein`, Head wie oben.
- `git diff a3d33cd ce09c63` vollständig gelesen; jede Zeile der Spalte „Stand“ oben mit `git show ce09c63:docs/vorlagen/dosbox-aufnahme.md` und `tastenhilfe.md` §1–5 abgeglichen.
- `git grep` nach „Block C“/„Tastenübersicht“ außerhalb der Vorlage: `docs/arbeitspakete.md` nennt keine Reihenfolge oder Zeit für Block C → keine Folgeänderung nötig.
- Nicht ausgeführt: DOSBox-Lauf, `tools/pruefen.sh`, Originaldaten.
