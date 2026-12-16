# Bomb Redone spielen

Anleitung für die **Testversion 0.9** (Windows). Bomb Redone ist die originalgetreue Portierung von **Tank Wars 3.2**
(Kenneth Morse, MS-DOS, 1992). Das Spiel enthält **keine** Dateien von Tank Wars; sie werden aus einer eigenen Kopie gelesen
(Entscheidung R7-D3 = A).

## Voraussetzungen

- Windows 10 oder 11, 64 Bit (x64). .NET muss nicht installiert sein (das ZIP enthält die Laufzeit).
- Die Originaldateien von Tank Wars **Release 3.2** (Paket `bomb32.zip`).
- Die Testversion ist nicht signiert; Windows SmartScreen kann beim ersten Start warnen („Weitere Informationen“ →
  „Trotzdem ausführen“).

## Originaldateien beschaffen und ablegen

1. Das Paket `bomb32.zip` von Tank Wars 3.2 besorgen und entpacken.
2. Das ZIP von Bomb Redone (`BombRedone-<version>-win-x64.zip`) in einen eigenen Ordner entpacken.
3. In dessen Ordner `gamedata` (liegt neben `BombRedone.exe`) mindestens diese vier Dateien kopieren:
   `BOMB.EXE`, `BOMB.OVR`, `BOMB1.RAW`, `BOMB2.RAW`. Die übrigen Dateien des Pakets dürfen dazu, werden aber nicht gebraucht.
4. Optional `BOMB.CFG`: Einstellungen, die das Programm `BOMBCFG.EXE` des Originals (nur unter DOS bzw. DOSBox) schreibt. Ohne
   `BOMB.CFG` gelten die Voreinstellungen von `BOMBCFG.EXE` (Entscheidung R1-D5 = C).

**Startprüfung:** Beim Start vergleicht das Spiel die vier Dateien mit den SHA-256-Prüfsummen von Release 3.2 (Entscheidung
R7-D5 = C). Fehlt eine oder stammt sie aus einer anderen Version, zeigt es eine Meldung (englisch) mit dem Namen der Datei und dem
gefundenen Ordner; eine Taste beendet das Programm. `BOMB.CFG`, Spielstände und die übrigen Paketdateien werden nicht geprüft.

**Suchorte:** Das Spiel sucht einen Ordner `gamedata`, der `BOMB.EXE` enthält, nacheinander im aktuellen Arbeitsordner und
dessen übergeordneten Ordnern, dann im Ordner von `BombRedone.exe` und dessen übergeordneten Ordnern. Der erste Treffer gilt.

## Start

`BombRedone.exe` starten. Wie das Original beginnt das Spiel mit dem Titelbild, danach folgt das Hauptmenü. Die Version
steht im Fenstertitel.

## Steuerung

- Bedienung wie im Original (Tastatur und Maus), beschrieben in `BOMB.DOC` des Originalpakets.
- **F1** in einer Runde: Tastenübersicht „Control List“ des Originals (alle Tasten der Runde und die „Any Time“-Tasten).
- **F10:** Boss-Taste wie im Original (Esc auf dem Boss-Bildschirm speichert als `BOSS` und beendet).
- **Strg+Q:** Spiel abbrechen (Abfrage), **Strg+P:** Status/Pause, **F3/F4:** Hintergrund langsamer/schneller, **Strg+R:**
  neue Hintergrundfarben, **Strg+S:** Ton an/aus.
- Nur im Remake: **F11** Vollbild an/aus, **F12** Korrektur auf 4:3 an/aus (Voreinstellung an). Das Fenster lässt sich frei
  vergrößern; das Bild wird ganzzahlig skaliert.
- Beenden: wie im Original über das Spielende oder Strg+Q, sonst das Fenster schließen (Alt+F4).

## Spielstände

Wie im Original liegen die Spielstände (`<NAME>.TWS`, beim Speichern mit der Boss-Taste `BOSS.TWS`) im Ordner der
Originaldateien, also in `gamedata`. Spielstände des Originals lassen sich dort ablegen und mit „Load Game“ laden.

## Bekannte Grenzen

- **Startparameter des Originals** (`NEW`, `SKIP`, `PT`/`PV`, Schalter für die Konfiguration, `SHOWMEM` u. a.) gibt es nicht
  (Entscheidung R6-D6), ebenso den Entwicklermodus `BOMB DEBUG` (R6-B1).
- **Genähert (Klasse K):** Stellen, an denen das Remake das Original ohne vollständigen Beleg nachbildet, z. B. Zeitpunkte
  einzelner Bildwechsel. Liste: [analyse/restliste-v1-klassen.csv](https://github.com/kaaasi/bomb-redone/blob/main/docs/analyse/restliste-v1-klassen.csv).
- **Bewusst anders (Klasse E):** Ersatz für DOS-Hardware (Systemuhr, Tastatur, Maus, Takt, PC-Lautsprecher als
  Rechteckwelle), die freie 8×8-Ersatzschrift statt der Schrift der VGA-Karte, die 4:3-Korrektur, sicheres Einlesen beschädigter
  Dateien und korrigierte Endlosschleifen des Originals in Randfällen. Liste: dieselbe Datei.
- Nur Windows (Entscheidung R7-D4 = C). Unter Linux und macOS lässt sich das Spiel aus dem Quelltext bauen (`README.md`).

## Fehler melden

Befunde bitte als Issue im Repository `kaaasi/bomb-redone` melden: Version (Fenstertitel), was passiert ist und – wenn möglich –
der Spielstand.

**Lizenz:** keine; alle Rechte vorbehalten (Entscheidung R7-D2 = C). Tank Wars ist ein Werk von Kenneth Morse.
