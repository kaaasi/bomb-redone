# Arbeitspakete

Die Portierung ist in Pakete (Spuren) aufgeteilt, die parallel in eigenen Chats bearbeitet werden können. Jede Spur hat einen
Branch `paket/<name>` mit einem PR, eigene Dateien und klare Abnahmekriterien. Regeln und Einrichtung: [AGENTS.md](../AGENTS.md).
Den Status pflegt jede Spur nur in ihrem eigenen Abschnitt. Abgeschlossene Runden stehen in [archiv/](archiv/).

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Plan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)). **Spuren starten erst nach dem Go des Nutzers.**


## Aktuelle Runde: Runde 5 – Ton und Restlücken (Entwurf 11.12.2026)

Runde 4 abgeschlossen: [archiv/runde-4.md](archiv/runde-4.md) (Übernommenes oben in der Tabelle dort). Grundlagen:
[analyse/re-grundlagen.md](analyse/re-grundlagen.md) §5 (Ton nur über `Crt.Sound`/`NoSound`, PIT-Kanal 2; 105 Aufrufe, fast alle in
O4–O7), [analyse/bildvergleich-s5.md](analyse/bildvergleich-s5.md) (Restlücken), E5 in [entscheidungen.md](entscheidungen.md).
Spuren und Startaufrufe schneidet die Leitstelle nach den Entscheidungen; Regeln wie Runde 4.

### Entscheidungen der Runde (Vorlage Leitstelle 11.12.2026, offen)

**R5-D1 – Umfang.** Problem: Nach Runde 4 fehlt dem Original nur noch der Ton (E5: eigene Synthese aus belegten Tonfolgen); dazu
kommen Restlücken aus Sitzung 5 (`s5_60`, Maus-Zielwahl, Todesexplosionen, Blitz).

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Ton und Restlücken, danach Gesamtabschluss „originalgetreue Fassung“ | schließt den originalgetreuen Teil ab | Restlücken brauchen DOSBox-Sitzung 7 |
| B: nur Ton | eine Baustelle, keine Aufnahme nötig | Restlücken bleiben offen |
| C: nur Restlücken, Ton später | kleine Runde | Partie bleibt stumm |
| D: Ton, Restlücken als `[APPROX]` dokumentieren statt nachstellen | schnell fertig | Originaltreue dort unbelegt |

Empfehlung: **A**.

**R5-D2 – Beleg für den Ton.** Problem: Die Probe kann jede Folge von `Sound(Hz)`, `NoSound` und `Delay(ms)` aus dem Originalcode
mitschreiben; offen ist, ob zusätzlich gegen eine Aufnahme geprüft wird.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Probe bitgleich (Folge aus Frequenz und Dauer je Ereignis), Klang im Desktop als Rechteckwelle | wiederholbar, wie Runden 3/4 | Klangfarbe des PC-Lautsprechers nur angenähert (`[APPROX]`) |
| B: A und Tonaufnahme aus DOSBox (Sitzung 7, WAV im Referenz-Repo) als Gegenprobe | Frequenzen und Längen zusätzlich am Klang belegt | Aufnahme nötig; DOSBox-Lautsprecher ist selbst emuliert |
| C: nur Aufnahme vergleichen | kein Emulatorskript | nicht bitgleich, schwer zu automatisieren |

Empfehlung: **A** (B nur, wenn Sitzung 7 ohnehin läuft).

**R5-D3 – Restlücken.** Problem: `s5_60` (Feld nach dem Todesbild) ist ohne Befund am Remake offen; Maus-Zielwahl und Zuordnung der
Todesexplosionen wurden in Sitzung 5 nicht aufgenommen (#260); Blitz ist nicht nachstellbar.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: DOSBox-Sitzung 7 (automatisch) für die Lücken, danach eine Bildvergleich-Spur | Beleg aus dem Original | Aufnahmezeit, zweite Welle |
| B: Analyse aus dem Disassembly ohne Aufnahme, Bildvergleich nur, wo Bilder schon da sind | keine Aufnahme | Maus-Zielwahl ohne Bild |
| C: als `[APPROX]`/bekannte Lücke dokumentieren | kein Aufwand | Originaltreue unvollständig |

Empfehlung: **A**.

### Status

- 11.12.2026: Runde 4 archiviert; Entwurf Runde 5 (Leitstelle).
