# Gesamtreview Runde 4

Sitzung: Bomb R4 Gesamtreview · Reviewer: Codex, unabhängige Sitzung ohne Umsetzungskontext.
Base `dfe4803ece5954e2564c8f34713d9a2300298764` · geprüfter Head `d0137c0c9c4ca51d6a977251f3fdbfa00838b2d4` · PR: keiner (`main`).
Checkout vor Prüfung: `git rev-parse HEAD` = Head, `git status --porcelain` leer. Aktuelles `main` bei Ablage: `121f089738c8dcdd9a66e9c0aa2e8dbae872dffc` (nur späteres Runde-5-Planungsdelta); Review gilt dem genannten Head.

## 1. Merge-Empfehlung

**Ja für den geprüften Head.** Kein neuer belegter Produktfehler bei den risikoorientierten Stichproben; Build und Schnelllauf mit Originaldaten bestanden. Die unten genannte Desktop-Testlücke begrenzt die Aussage, begründet allein aber kein Nein. Kein Merge durchgeführt.

## 2. Befunde

- Keine neuen nachgewiesenen Produktfehler P0–P3.
- **Testlücke:** Der tatsächliche Desktop-Ablauf mit Dateisystem und Eingabe (Speichern, Beenden, Laden, Fortsetzen und F10/Esc) wurde nicht interaktiv durchgespielt. Core-, Dialog- und Bildtests ersetzen diesen Ende-zu-Ende-Nachweis nicht; insbesondere bleibt der Übergang über `DesktopGame` und `FolderSaveStorage` offen. Kein nachgewiesener Produktfehler.
- Erwartet offen bestätigt: #291 und #260 waren bei Abfrage offen; `s5_60`-Restlücke und nicht nachstellbarer Blitz stehen in `docs/archiv/runde-4.md`. R4-D5 und R4-B4 sind als `[APPROX]` entschieden und implementiert, keine neuen Befunde.

## 3. Ausgeführte Prüfungen und Annahmen

- `dotnet --version` → `10.0.402`; `tools/pruefen.sh --schnell` auf dem angegebenen Head mit Originaldateien, Spielständen, Bildern und Referenzschrift; Build Release mit Warnungen als Fehler bestanden. Referenzdaten aus `kaaasi/bomb-referenz`, Original- und Schriftprüfsummen geprüft. Erstversuch mit unvollständigem Referenzcheckout scheiterte; nach Ergänzung der Daten vollständiger Lauf:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2972 | 0 | 0 |

- `python3 -I tools/reverse-engineering/speichern.py befunde` → 6/6 ok; `… --saves /tmp/bomb-review-data/original/spielstaende --font /tmp/bomb-review-data/schriften/dosbox-0.74-3-vga-8x8.bin cases` → 43 Fälle; `… --saves /tmp/bomb-review-data/original/spielstaende csharp` und `diff` gegen `SaveProbeData.cs` → gleich. Damit Stichprobe der Rohbytes, Lade-Seed und Speicher-/Boss-Abläufe gegen Originalcode, nicht der Desktop-Gesamtweg.
- `computer.py befunde`, `computer_wurf.py befunde`, `computer_sicht.py befunde` → alle Fundstellenprüfungen ok; `computer.py --font /tmp/bomb-review-data/schriften/dosbox-0.74-3-vga-8x8.bin init` → 49 Initialisierungsfälle. Computer-, Runden- und Bildtests einschließlich RandSeed liefen im Schnelllauf; keine vollständige unabhängige Rückführung aller Saaten.
- Diff und Aufrufer stichprobenartig gelesen: `BattleSequence` (Autosave/Sortierung/Shop), `SaveSession`/Desktop-Laden und Boss, Computer-Einkauf, gemeinsamer Bildschirmspeicher, Sichtlinien und Mass Kill. Die Originaldaten-Bildtests im Schnelllauf erfassen auch Schuss- und Mass-Kill-Szenarien. Keine im Auftrag benannten einzelnen Gegenbeispiele.
- Akzeptierte `[APPROX]`: R4-D5, R4-B4; ferner u. a. Boss vor erster Schlacht ohne Datei, Sichtlinien-Dauer ein Frame und Mass Kill nur während eines Zuges. Annahme: Die vorhandenen Probe- und Bildfälle sind repräsentativ für die geprüften Übergänge; keine Vollinventur, keine interaktive Desktop-Prüfung und keine vollständige Prüfung aller Rundenszenarien oder Entscheidungen.
