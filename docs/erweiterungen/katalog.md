# Katalog der Erweiterungen (Entwurf Leitstelle 16.12.2026, R7-D1 = C; Priorisierung nach dem Test von v0.9, R7-D6 = D)

Grundlage: Die originalgetreue Fassung ist abgeschlossen (`archiv/runde-6.md`). Erweiterungen dürfen das Originalverhalten nicht
verändern, solange der Spieler sie nicht wählt: jede Erweiterung ist **abschaltbar** und standardmäßig aus, außer sie betrifft nur die
Darstellung außerhalb des 320 × 200-Bilds (E1, E2); Ausnahmen: E12, die Aufzeichnung läuft immer (R8-D1 = A), und E15, das Protokoll entsteht bei einem Absturz. Aufwand: S ≈ ein Lauf, M ≈ eine Spur mit Fortsetzung, L ≈ eine Runde.

| Nr. | Erweiterung | Nutzen | Aufwand | Risiken / Voraussetzungen |
|---|---|---|---|---|
| **Darstellung und Bedienung** | | | | |
| E1 | **Erledigt (Runde 8).** Fenster/Vollbild, ganzzahlige Skalierung, 4:3 umschaltbar, Fenstergröße merken | Komfort | S | `Presentation` vorhanden (E6) |
| E2 | Optionale Bildfilter (scharf, CRT-Anmutung) | Anmutung | S | nur Desktop |
| E3 | **Erledigt (Runde 9).** Einstellungen im Remake (Ton, Lautstärke, Tastenbelegung) ohne `BOMBCFG.EXE` | Bedienung | M | `userdata\settings.json`, `BOMB.CFG` bleibt unverändert |
| E4 | **Erledigt (Runde 9), anfangs aus.** Gamepad-Steuerung | Bedienung | M | MonoGame-Eingabe; Zuordnung zu den Tastenwörtern |
| E5 | Moderne Tonausgabe: Lautstärke, Klangfarbe statt Rechteck (abschaltbar) | Anmutung | S–M | A084 bleibt Standard |
| **Spiel** | | | | |
| E6 | Rückgängig für den letzten Zielvorgang / Zielhilfe (Flugbahnvorschau, abschaltbar) | Einstieg | M | verändert Spielbalance → nur als Option |
| E7 | Zusätzliche Computergegner-Stufen (lernend, fair erklärend) | Wiederspielwert | M–L | Core-Erweiterung, Determinismus beibehalten |
| E8 | Neue Waffen / Gegenstände als Erweiterungspaket | Wiederspielwert | L | Datenformat für Waffen, Balance, eigene Grafik |
| E9 | Neue Hintergründe / Landschaftsgeneratoren | Abwechslung | M | `Playfield`-Erzeugung parametrisieren |
| E10 | Statistik über Partien hinweg, Bestenliste | Motivation | S–M | eigene Datei, keine TWS-Änderung |
| **Mehrspieler und Plattform** | | | | |
| E11 | Netzwerkspiel (LAN/Internet, Züge nacheinander) | großer Mehrwert | L | deterministischer Core vorhanden; Synchronisation, Lobby |
| E12 | **Erledigt (Runde 8).** Wiederholung/Replay einer Partie (Eingaben + Startwert speichern) | Analyse, Fehlerberichte | M | baut auf Determinismus auf; nützlich für Tests |
| E13 | Linux/macOS-Release | Reichweite | S | R7-D4 = C; nur Freischalten + Test |
| E14 | Browser-Fassung (WebAssembly) | Reichweite | L | MonoGame-Web, Originale im Browser laden |
| **Qualität** | | | | |
| E15 | **Erledigt (Runde 8).** Absturzbericht / Protokoll für Tester | schnellere Fehlersuche | S | Datenschutz: nur lokal |
| E16 | Automatischer Bildvergleich gegen alle Referenzbilder als ein Befehl (`bombtool vergleich`) | Pflege | S–M | nur mit Originaldaten |

**Reihenfolge (R7-D11 = A, Nutzer 23.12.2026):** Runde 8: E1, E12, E15 (erledigt, `archiv/runde-8.md`). Runde 9: E3 und
E4 (erledigt, `archiv/runde-9.md`). Als Nächstes eine große Erweiterung (E11 oder E7/E8) nach Wahl des Nutzers.
