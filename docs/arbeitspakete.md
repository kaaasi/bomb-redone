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

**R6-D1 – Umfang.** Problem: Dem Remake fehlen noch drei Teile des Originals (Abdeckung, Gruppe „Offen, nicht geplant“): die
Statistik eines Spielers bzw. Teams und der Dialog „Add“ der Wertung (4.862 Byte; gewählt bleibt der Bildschirm stehen), die
Tastenübersicht (2.724 Byte, Bildschirm mit Maus und Palettenrotation) und zwei Meldungen beim Programmende bzw. Abbruch (198 Byte).
Danach steht die Abschlussprüfung der originalgetreuen Fassung an. Vorhandene Originalbilder: Statistik eines Spielers (`s7_20`); für
Teamstatistik, Add-Dialog und Tastenübersicht keines.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: alle drei Lücken nachbauen, danach Abschlussprüfung | Original vollständig | zwei Wellen, braucht Bilder von Teamstatistik, Add und Tastenübersicht |
| B: Statistik/Add nachbauen, Tastenübersicht und Meldungen als bekannte Lücke | spielrelevanter Teil vollständig, eine Welle | Tastenübersicht fehlt |
| C: keine Lücke nachbauen, nur dokumentieren, Abschlussprüfung | schnell | Wertung bleibt unvollständig |
| D: A und parallel erste Erweiterungen | schneller Fortschritt | vermischt Originaltreue und Erweiterung vor der Abschlussprüfung |

Empfehlung: **A**.

**R6-D2 – Plattformgruppe in der Abdeckung.** Problem: Funktionen, die das Remake durch die Plattform ersetzt, sind rot (1.279 Byte,
Gruppe „Plattform, Kandidat grau“): der Tastatur-Handler INT 09h (`re-grundlagen.md` §1, G5; einzelne Funktionen derselben Einheit sind
schon blau oder grün, weil die Tastentabelle nachgebildet ist), dazu Funktionen, die laut Abdeckungs-README den Handler einhängen, den
Prozessor prüfen oder initialisieren – deren Zweck ist in `docs/analyse/` noch nicht belegt.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: rot lassen | ehrlich, kein Aufwand | Rot überzeichnet die Lücken |
| B: grau mit Beleg je Funktion (Liste `GREY`, Disassembly-Nachweis) | sachlich, gleiche Regel wie Borland/Crt | Nachweis je Funktion nötig |
| C: nur den INT-09h-Handler grau (Beleg G5), Rest rot | ein Beleg liegt vor | nur je Funktion möglich, Rest bleibt unklar |
| D: neue Farbe „ersetzt“ | klar getrennt | Vorlage und Werkzeuge ändern |

Empfehlung: **B**.

**R6-D3 – Reste aus Sitzung 7 (#312, #318 Nr. 2).** Problem: Gegenprobe Ton für Spiel 3 und den Zufallsteil sowie Vorlauf- und
Optionsbilder sind nicht verglichen; die betroffenen Prozeduren sind schon grün oder blau.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: kurze DOSBox-Sitzung 8 (automatisch) mit Bildern von Teamstatistik, Add und Tastenübersicht für R6-D1 und den Resten, danach Abgleich | ein Aufnahmegang für alles | Aufnahmezeit |
| B: Reste ohne neue Aufnahme mit vorhandenen Bildern auswerten, Rest als bekannte Lücke | keine Aufnahme | Lücken bleiben teils; für R6-D1 = A/B fehlen Bilder |
| C: Reste schließen als „nicht nötig“ | kein Aufwand | Ton Spiel 3 unbelegt |

Empfehlung: **A** (bei R6-D1 = A oder B sind ohnehin Bilder nötig).

### Ohne Entscheidung geplant (Leitstelle)

- **Kleinspur „Fundstellen und Marker“:** Gruppe „Umgesetzt, Fundstelle fehlt“ (1.014 Byte) mit `[ORIGINAL]`-Fundstellen versehen; Gruppe
  „Ohne Aufrufer“ (237 Byte) per Disassembly als ungenutzt belegen (dann grau mit Beleg) oder Aufruf über Zeiger finden; veraltete Marker
  A059/A063/A122 anpassen. Ziel: vor der Abschlussprüfung ist jedes Rot einer Entscheidung zugeordnet.
- **P3-Lauf der Runde:** #331 Rest (Rundung `ton.md` §10.1, Boss-Taste Rundenabschluss im Test), Restlücke Eingabe MonoGame →
  `ScreenInput` in `DesktopGame` (#328).
- **Zuständigkeit für gemeinsame Dateien:** wie Runde 5 (`docs/archiv/runde-5.md`, Abschnitt „Zuständigkeit für gemeinsame Dateien“);
  die Spuren der Runde 6 ergänzen die Liste beim Schneiden.
- **Abschlussprüfung:** neu laufen lassen der Abdeckung; Rot nur noch mit Entscheidung. Hinweis: Text in `docs/arbeitspakete.md` mit
  Adressen färbt Funktionen in der Karte als „dokumentiert“ – Pläne nennen deshalb keine Adressen roter Funktionen.

### Status

- 14.12.2026: Runde 5 archiviert; Entwurf Runde 6 (Leitstelle).
