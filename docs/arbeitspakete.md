# Arbeitspakete

Die Portierung ist in Pakete (Spuren) aufgeteilt, die parallel in eigenen Chats bearbeitet werden können. Jede Spur hat einen
Branch `paket/<name>` mit einem PR, eigene Dateien und klare Abnahmekriterien. Regeln und Einrichtung: [AGENTS.md](../AGENTS.md).
Den Status pflegt jede Spur nur in ihrem eigenen Abschnitt. Abgeschlossene Runden stehen in [archiv/](archiv/).

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Plan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)). **Spuren starten erst nach dem Go des Nutzers.**

## Aktuelle Runde: Runde 4 – Computer, Speichern und Laden (Entwurf 29.11.2026, R4-D1 bis R4-D3 entschieden 30.11.2026)

Runde 3 abgeschlossen: [archiv/runde-3.md](archiv/runde-3.md) (Übernommenes oben in der Tabelle dort). Grundlagen: [analyse/runde.md](analyse/runde.md)
§6.5/§6.6 (Computer), [formate/spielstand.md](formate/spielstand.md) (Speichern, Laden, „Benötigte Originalstände“), R1-D3, #71.
Spuren und Startaufrufe schneidet die Leitstelle nach den Entscheidungen; Regeln wie Runde 3.

### Entscheidungen der Runde (Vorlage Leitstelle 29.11.2026; entschieden vom Nutzer 30.11.2026: wie empfohlen)

**R4-D1 – Umfang – entschieden: A (Nutzer 30.11.2026).** Problem: offen sind sieben Computerarten (`runde.md` §6.5, §6.6 offen: Schussprotokoll, Sichtlinien), Speichern
(Autosave, Dialog `O3:46DE`) und Laden samt Abgleich der Stände Nr. 2–8, Ton (E5) und der Bildvergleich der Sitzung-4-Punkte 6–12.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Computer (alle Arten) und Speichern/Laden; Ton in Runde 5 | Partie wie im Original ohne Ton; beide Teile je per Probe prüfbar | zwei große Bereiche, Speichern wartet auf Sitzung 5 |
| B: nur Computer | eine Baustelle, unabhängig von Aufnahmen | Spielstände bleiben eine weitere Runde offen |
| C: nur Speichern/Laden und `tws-abgleich` | klein, schließt R1-D3 | hängt ganz an Sitzung 5 |
| D: A + Ton | erste vollständige Fassung | drei Bereiche, Ton ohne Vorarbeit (E5: nur Gerüst) |

Empfehlung: **A**.

**R4-D2 – Reihenfolge, solange Sitzung 5 fehlt – entschieden: A (Nutzer 30.11.2026).** Problem: Die Stände Nr. 2–8 kommen vor der Speichern-Spur (Nutzer 29.11.2026);
Computer brauchen keine Aufnahme.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Welle 1 Computer (Probe bitgleich wie Runde 3) sofort nach Go; `tws-abgleich`, dann Speichern/Laden nach Ablage der Sitzung 5; Bildvergleich Punkte 6–12 als Folgespur | Runde läuft ohne Warten, Reihenfolge wie vom Nutzer gewünscht | Speichern-Teil hängt am Termin der Aufnahme |
| B: Speichern gegen die Probe (Emulator schreibt `*.TWS`) sofort, Abgleich der Stände nachträglich | nichts wartet | widerspricht „Stände vor der Speichern-Spur“ |
| C: alles erst nach Sitzung 5 | ein Durchgang mit Bildern | Runde wartet auf den Nutzer |

Empfehlung: **A**.

**R4-D3 – Zuschnitt der Computer – entschieden: A (Nutzer 30.11.2026).** Problem: sieben Arten teilen Zielwahl und Schussprotokoll (`DS:4A80`), unterscheiden sich in
Zielen und Einkauf.

| Option | Vorteil | Nachteil |
|---|---|---|
| A: eine Spur `computer-grund` (Gemeinsames, Einkauf, eine Art) und danach parallel zwei Spuren für die übrigen Arten | Gemeinsames einmal, dann parallel | zwei Wellen |
| B: eine Spur für alle Arten | ein Review | sehr lang, Fortsetzungsgrenze 3 knapp |
| C: je Art eine Spur, sofort parallel | schnell | gemeinsamer Code mehrfach, Konflikte |

Empfehlung: **A**.

### Status

- 29.11.2026: Runde 3 archiviert; Entwurf Runde 4.
- 30.11.2026: R4-D1 = A, R4-D2 = A, R4-D3 = A (Nutzer). Nächster Schritt: neue Leitstellen-Sitzung schneidet Welle 1 (`computer-grund`) mit Branch, Base, Dateigrenzen, Abnahme und legt sie zum Go vor.
