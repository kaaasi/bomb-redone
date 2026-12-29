# Arbeitspakete

Die Portierung ist in Pakete (Spuren) aufgeteilt, die parallel in eigenen Chats bearbeitet werden können. Jede Spur hat einen
Branch `paket/<name>` mit einem PR, eigene Dateien und klare Abnahmekriterien. Regeln und Einrichtung: [AGENTS.md](../AGENTS.md).
Den Status pflegt jede Spur nur in ihrem eigenen Abschnitt. Abgeschlossene Runden stehen in [archiv/](archiv/).

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Plan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)). **Spuren starten erst nach dem Go des Nutzers.**

## Aktuelle Runde: Runde 10 – noch nicht geplant

Runde 9 ist abgeschlossen ([archiv/runde-9.md](archiv/runde-9.md)). Nach R7-D11 = A folgt eine große Erweiterung nach Wahl des Nutzers: E11
(Netzwerkspiel), E7 (Computergegner) oder E8 (neue Waffen), siehe `erweiterungen/katalog.md`. Den Plan legt die Leitstelle der Runde 10 vor;
Spuren beginnen erst nach dem Go des Nutzers.

Aus Runde 9 zu übernehmen:

- #502 und #505 (P3) in den P3-Lauf am Rundenende,
- Befunde aus den offenen Proben.

### Offene Proben des Nutzers unter Windows

Nötig ist eine Testversion mit #498 und #503 (Stand `c643d6d` oder neuer).

- **Vollbild (#503):** Prüfschritte in der
  [Übergabe von #503](https://github.com/kaaasi/bomb-redone/pull/503#issuecomment-8198321103), ergänzt um Mausklick im Vollbild, Alt+Tab und Minimieren
  (`reviews/2026-12-29-vollbild.md`, P3-2). Dazu die Meldung bei fehlender `BOMB.EXE`.
- **Schnelles Tippen** (Punkt E, R9-D10, R9-D11, R9-D13): mit zwei Fingern überlappend I und Tab, mit gekaufter Lenkung H und Bild auf: Jeder Druck
  zählt einmal. Mit MIRV und mit Lenkung mehrmals schnell feuern: Dialog und Zielwahl bleiben offen.
- **Wiedervorlage Leitstelle ab 05.01.2027:** Punkt J der Windows-Probe vom 29.12.2026 (Kommentar in #489), vom Nutzer um eine Woche verschoben:
  Spiel samt `gamedata`, ohne `userdata`, nach `C:\Program Files\BombRedoneProbe` kopieren und ohne Administratorrechte starten. Erwartet: Es
  läuft normal, legt dort kein `userdata` an und schreibt nichts nach `%LOCALAPPDATA%\VirtualStore`. Die Administratorabfrage bestätigt der
  Nutzer; Kopieren und späteres Löschen nur nach seiner Zustimmung.
- **Xbox-Controller**, sobald einer vorhanden ist (am 29.12.2026 keiner): Prüfschritte in der
  [Übergabe von #489](https://github.com/kaaasi/bomb-redone/pull/489#issuecomment-8131686665).
- **Ton:** Urteil des Nutzers; die Probe per Computer use konnte ihn nicht beurteilen.

### Status

- 29.12.2026: Runde 9 archiviert; Runde 10 wartet auf die Planung (Leitstelle).
