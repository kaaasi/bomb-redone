# Arbeitspakete

Die Portierung ist in Pakete (Spuren) aufgeteilt, die parallel in eigenen Chats bearbeitet werden können. Jede Spur hat einen
Branch `paket/<name>` mit einem PR, eigene Dateien und klare Abnahmekriterien. Regeln und Einrichtung: [AGENTS.md](../AGENTS.md).
Den Status pflegt jede Spur nur in ihrem eigenen Abschnitt. Abgeschlossene Runden stehen in [archiv/](archiv/).

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Plan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)). **Spuren starten erst nach dem Go des Nutzers.**


## Aktuelle Runde: Runde 6 – Abschluss der originalgetreuen Fassung (Entwurf 14.12.2026)

Runde 5 abgeschlossen: [archiv/runde-5.md](archiv/runde-5.md) (Übernommenes oben dort). Grundlage: Abdeckungskarte
[analyse/abdeckung-grafik/README.md](analyse/abdeckung-grafik/README.md) (rot 10.314 Byte, 5,0 %; Zuordnung der roten Bereiche),
Wertung [anforderungen/wertung-einkauf.md](anforderungen/wertung-einkauf.md). Spuren und Startaufrufe schneidet die Leitstelle nach den
Entscheidungen; Regeln wie Runde 5.

### Entscheidungen der Runde (Vorlage Leitstelle 14.12.2026, offen)

**R6-D1 – Umfang.** Problem: Im Original fehlen dem Remake noch die Statistik eines Spielers bzw. Teams und der Dialog „Add“ der
Wertung (4.862 Byte, gewählt bleibt der Bildschirm stehen), die Tastenübersicht 0431:1A63 (2.724 Byte, Bildschirm mit Maus und
Palettenrotation) und zwei Meldungen beim Programmende/Abbruch (198 Byte). Danach steht die Abschlussprüfung der originalgetreuen
Fassung an.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: alle drei Lücken nachbauen, danach Abschlussprüfung | Original vollständig | zwei Wellen, braucht Bilder der Statistik und der Tastenübersicht |
| B: Statistik/Add nachbauen, Tastenübersicht und Meldungen als bekannte Lücke | spielrelevanter Teil vollständig, eine Welle | Tastenübersicht fehlt |
| C: keine Lücke nachbauen, nur dokumentieren, Abschlussprüfung | schnell | Wertung bleibt unvollständig |
| D: A und parallel erste Erweiterungen | schneller Fortschritt | vermischt Originaltreue und Erweiterung vor der Abschlussprüfung |

Empfehlung: **A**.

**R6-D2 – Plattformgruppe in der Abdeckung.** Problem: Tastatur-Handler INT 09h (`0C48`), sein Einhängen (`0C02:0000`/`044B`),
Prozessorprüfung `O2:05D8` und weitere Initialisierungen (1.279 Byte) sind rot, obwohl das Remake sie durch die Plattform ersetzt.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: rot lassen | ehrlich, kein Aufwand | Rot überzeichnet die Lücken |
| B: grau mit Beleg je Funktion (Liste `GREY`, Disassembly-Nachweis) | sachlich, gleiche Regel wie Borland/Crt | Nachweis je Funktion nötig |
| C: nur `0C48`/`0C02` grau, Rest rot | Beleg schon in `re-grundlagen.md` | Tastentabelle ist nachgebildet, Rest bleibt unklar |
| D: neue Farbe „ersetzt“ | klar getrennt | Vorlage und Werkzeuge ändern |

Empfehlung: **B**.

**R6-D3 – Reste aus Sitzung 7 (#312, #318 Nr. 2).** Problem: Gegenprobe Ton für Spiel 3 und den Zufallsteil sowie Vorlauf- und
Optionsbilder sind nicht verglichen; die betroffenen Prozeduren sind schon grün oder blau.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: kurze DOSBox-Sitzung 8 (automatisch) mit Statistik-, Add- und Tastenübersicht-Bildern für R6-D1 und den Resten, danach Abgleich | ein Aufnahmegang für alles | Aufnahmezeit |
| B: Reste ohne neue Aufnahme mit vorhandenen Bildern auswerten, Rest als bekannte Lücke | keine Aufnahme | Lücken bleiben teils |
| C: Reste schließen als „nicht nötig“ | kein Aufwand | Ton Spiel 3 unbelegt |

Empfehlung: **A** (bei R6-D1 = A oder B ohnehin Bilder nötig).

### Status

- 14.12.2026: Runde 5 archiviert; Entwurf Runde 6 (Leitstelle).
