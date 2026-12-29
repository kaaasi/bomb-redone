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
gefundenen Ordner; eine Taste beendet das Programm. Fehlt `BOMB.EXE` oder der ganze Ordner `gamedata`, nennt sie den Ordner, in dem die Dateien
erwartet werden (`gamedata` neben `BombRedone.exe`). Ein sehr langer Pfad ist am Anfang mit „...“ gekürzt.
`BOMB.CFG`, Spielstände und die übrigen Paketdateien werden nicht geprüft.

**Suchorte:** Das Spiel sucht einen Ordner `gamedata`, der `BOMB.EXE` enthält, nacheinander im aktuellen Arbeitsordner und
dessen übergeordneten Ordnern, dann im Ordner von `BombRedone.exe` und dessen übergeordneten Ordnern. Der erste Treffer gilt.

## Start

`BombRedone.exe` starten. Wie das Original beginnt das Spiel mit dem Titelbild, danach folgt das Hauptmenü. Die Version
steht im Fenstertitel.

## Steuerung

- Bedienung wie im Original (Tastatur und Maus), beschrieben in `BOMB.DOC` des Originalpakets. Nur im Remake: Gamepad (siehe „Gamepad“).
- **F1** in einer Runde: Tastenübersicht „Control List“ des Originals (alle Tasten der Runde und die „Any Time“-Tasten). Geänderte Tasten
  (siehe „Einstellungen“) stehen dort so, wie sie eingestellt sind.
- **F10:** Boss-Taste wie im Original (Esc auf dem Boss-Bildschirm speichert als `BOSS` und beendet).
- **Strg+Q:** Spiel abbrechen (Abfrage), **Strg+P:** Status/Pause, **F3/F4:** Hintergrund langsamer/schneller, **Strg+R:**
  neue Hintergrundfarben, **Strg+S:** Ton an/aus.
- Nur im Remake: **F11** Vollbild an/aus, **F12** Korrektur auf 4:3 an/aus (Voreinstellung an). Das Fenster lässt sich frei
  vergrößern; das Bild wird ganzzahlig skaliert.
- Größe und Lage des Fensters, maximiert, Vollbild und 4:3 merkt sich das Spiel (siehe „Fenster“).
- Beenden: wie im Original über das Spielende oder Strg+Q, sonst das Fenster schließen (Alt+F4).

## Einstellungen

Nur im Remake: Knopf **„Settings“** im Hauptmenü (Taste **S** oder Mausklick). Während einer Partie sind die Einstellungen nicht erreichbar.
Pfeiltasten oder linke/rechte Maustaste ändern einen Wert, Enter wählt, Esc geht zurück. Änderungen gelten sofort.

- **Volume:** Lautstärke 0 bis 100 % (Voreinstellung 100 %). Auf den Spielablauf hat sie keinen Einfluss.
- **Full Screen, 4:3 Picture:** wie F11 und F12, die weiter überall gelten.
- **Keys:** Tasten im Zug (Winkel, Kraft, Waffe, Schuss, Richtung, Lenkung H und V). Die neue Taste **ersetzt** die des Originals samt
  der auf dem Ziffernblock.
  - Enter schießt immer. Umschalt mit der Taste für die nächste Waffe geht immer zur vorigen.
  - Jede Taste gilt für eine Aktion; eine vergebene lehnt das Spiel ab. Nicht wählbar sind Esc, Enter, Strg, Alt, Umschalt, F-Tasten, die Ziffern über
    den Buchstaben, Y und N sowie Umlaute.
  - Menüs, Namenseingabe und die Zielwahl der Lenkung (←/→, Leertaste, Enter) behalten ihre Tasten. Solange Strg gehalten wird, gelten die
    Originaltasten.
  - „Original Keys“ stellt alle Tasten des Originals wieder her.
- **Gamepad, Gamepad Buttons:** siehe „Gamepad“.
- **Remember Game Options:** merkt sich „Game Options“, „Sound Options“ und „Games“ für den nächsten Start (Voreinstellung aus). Die gemerkten
  Werte gehen denen der `BOMB.CFG` vor; die Datei selbst ändert das Spiel nie. Was während einer Partie umgeschaltet wird (Strg+S, F3, F4), zählt nicht.
- **Restore Defaults:** alles auf dieser Seite auf die Voreinstellung.

Lautstärke, Tasten, Gamepad und Spieloptionen stehen in `userdata\settings.json`. Fehlt die Datei oder ist sie beschädigt, gelten die Voreinstellungen;
lässt sie sich nicht schreiben, gelten Änderungen bis zum Beenden.

## Gamepad

Nur im Remake, anfangs **aus**: in den Einstellungen „Gamepad“ auf YES stellen (Taste S im Hauptmenü). Gedacht für Xbox-Controller; andere gehen, soweit
MonoGame sie kennt. Alle angeschlossenen Gamepads gelten gleich, eines reicht zum Weitergeben. Der linke Stick wirkt wie das Steuerkreuz.

**Spieler:** Ist das Gamepad eingeschaltet, steht in der Spielerauswahl unter „COMPUTER“ zusätzlich **„GAMEPAD“** (LB/RB oder Mausklick; eine Taste gibt
es dafür nicht, G startet wie im Original das Spiel). Im Zug steuert nur das Gamepad diesen Spieler, Tastatur- und Mausspieler reagieren nicht darauf. Ist keines angeschlossen oder ist es
ausgeschaltet, steuert ihn die Tastatur; das wechselt auch mitten im Zug. Strg+Q, F1, F10 und die anderen Jederzeit-Tasten der Tastatur gelten immer.

| Gamepad | im Zug (wählbar) | in Menüs (fest) |
|---|---|---|
| Steuerkreuz, linker Stick | Winkel, Kraft | Pfeiltasten; gehalten wiederholen sie |
| A / B | Schuss / Lenkung V | Enter / Esc; in Abfragen Y / N |
| X / Y | Richtung wechseln / Lenkung H | Leertaste („+“ im Einkauf) / „-“ |
| LB / RB | Waffe zurück / vor | siehe unten |
| LT / RT | Kraft schnell − / + | – |
| Back / Start | Tastenübersicht / Status und Pause (jeder Knopf außer dem Steuerkreuz schließt sie) | siehe unten |

- **Hauptmenü:** LB „Load Game“, RB „Settings“. **Spielerauswahl:** LB/RB wechselt die Steuerart, A öffnet den Namen, Start (oder B) startet.
- **Wertung:** A weiter, LB „Save“, RB „Add“, auf/ab öffnet die Statistik der nächsten Zeile. **„SAVE GAME“:** A speichert, X neuer Name, Y Autosave, B
  Abbruch, Back speichert und beendet.
- **Zielwahl der Lenkung:** immer Steuerkreuz links/rechts und A. **MIRV-Dialog:** auf/ab, A oder X bestätigt, B zurück. Liegen Tastenübersicht oder Status
  auf einem dieser Knöpfe (Steuerkreuz, A, im MIRV-Dialog auch B und X), öffnet er dort kein Fenster.
- **Namen und Zahlen:** auf/ab wechselt das Zeichen an der Schreibmarke, links/rechts bewegt sie, X löscht (hinter dem Namen das letzte Zeichen), A bestätigt.
- **Eigene Belegung:** Einstellungen, „Gamepad Buttons“: Zeile wählen, A, dann den neuen Knopf drücken. War er vergeben, tauschen beide Aktionen den Knopf. Dazu
  muss das Gamepad eingeschaltet sein. „Original Buttons“ stellt die Tabelle wieder her. F1 bzw. Back zeigt im Zug die geltende Belegung,
  in der Zielwahl und im MIRV-Dialog deren feste Knöpfe.
- **Fenster ohne Fokus:** Das Gamepad wirkt nicht. Ein Knopf, der beim Anstecken, beim Wechsel ins Fenster oder beim Wechsel des Bildschirms schon gedrückt
  ist, zählt erst nach dem Loslassen.
- **Grenzen:** Der Einkauf eines Mausspielers geht wie im Original nur mit der Maus. Die Panzerdaten (Zifferntasten im Zug) gibt es mit dem Gamepad nicht.
- **Spielstände** mit einem Gamepad-Spieler passen nicht zum Original; alle anderen bleiben, wie sie sind.

## Eigene Dateien des Spiels

Einstellungen (`settings.json`), Fenster (`window.json`), Aufzeichnungen (`.bombrec`) und Fehlerprotokolle (`report-….txt`) liegen im Ordner `userdata`
neben `BombRedone.exe` (Entscheidung R8-D4). Er entsteht, sobald das Spiel zum ersten Mal etwas speichert.

- **Schreibgeschützter Spielordner** (z. B. unter `C:\Program Files`): Das Spiel läuft normal, merkt sich aber keine Einstellungen und
  schreibt weder Aufzeichnung noch Fehlerprotokoll. Besser in einen beschreibbaren Ordner entpacken, z. B. `C:\Spiele`.
- **Neue Version in einem neuen Ordner:** Die Einstellungen beginnen neu. Wer sie behalten will, kopiert `settings.json` und `window.json` in den neuen
  Ordner `userdata`.
- **Alter Ablageort:** Frühere Versionen speicherten in `%LOCALAPPDATA%\BombRedone`. Das Spiel benutzt diesen Ordner nicht mehr und übernimmt
  nichts daraus; er kann von Hand gelöscht werden.

## Fenster

Beim Beenden speichert das Spiel Größe und Lage des Fensters, ob es maximiert ist, Vollbild (F11) und 4:3-Korrektur (F12) in
`userdata\window.json`; der nächste Start stellt sie wieder her. Aus dem Vollbild kehrt F11 zum Fenster von vorher
zurück, auch nach einem Neustart.

- Das Vollbild ist ein randloses Fenster über den ganzen Bildschirm, auf dem das Fenster liegt. Die Auflösung des Bildschirms bleibt, wie sie ist
  (Entscheidung R9-D12 = A); das Bild wird ganzzahlig vergrößert, der Rest ist schwarz.
- Die Grundeinstellung (Fenster 960 × 720 in der Mitte, 4:3 an) gilt, wenn die Datei fehlt oder beschädigt ist, wenn der Bildschirm des
  Fensters nicht mehr da ist oder wenn das Fenster auf einen kleineren nicht mehr passt. Von Hand zurücksetzen: Datei löschen.
- Nach einem Absturz gelten die Einstellungen vom letzten ordentlichen Beenden. Laufen zwei Spiele, zählt das zuletzt beendete.
- Eine Wiedergabe (siehe unten) übernimmt die Einstellungen, ändert sie aber nicht. Auf den Spielablauf haben sie keinen Einfluss.
- Lässt sich die Datei nicht lesen oder schreiben, läuft das Spiel normal.

## Spielstände

Wie im Original liegen die Spielstände (`<NAME>.TWS`, beim Speichern mit der Boss-Taste `BOSS.TWS`) im Ordner der
Originaldateien, also in `gamedata`. Spielstände des Originals lassen sich dort ablegen und mit „Load Game“ laden.

## Aufzeichnung und Wiedergabe

Das Spiel zeichnet jeden Programmlauf auf, damit sich Fehler genau nachstellen lassen. Die Dateien liegen im
Ordner `userdata` und heißen nach dem Start, z. B. `2026-12-24_190512.bombrec`. Die letzten 10 bleiben erhalten; ältere
löscht der nächste Start. Wer eine behalten will, benennt sie um oder kopiert sie. Lässt sich nicht schreiben (Rechte, voller
Datenträger), läuft das Spiel ohne Aufzeichnung weiter; ältere bleiben dann erhalten.

Ging die Uhr einmal vor, zählen neue Dateien ab der neuesten vorhandenen weiter (`…_2`, `…_3`), damit immer die letzten 10 Läufe
bleiben. Die Zeit im Namen stimmt dann nicht, bis die Uhr sie überholt oder die Dateien mit der falschen Zeit gelöscht oder umbenannt
sind. Für die Fehlerprotokolle gilt dasselbe; der richtige Zeitpunkt steht im Protokoll.

Eine Aufzeichnung enthält alle Eingaben im Spiel, geänderte Tasten und Knöpfe, `BOMB.CFG` (mit gemerkten Spieloptionen), die Namen der Spielstände und geladene Spielstände, aber keine
Originaldateien und keine Ordnernamen. Sie bleibt auf dem Rechner; das Spiel überträgt nichts. Etwa 3 MB je Spielstunde.

**Wiedergeben:** in der Eingabeaufforderung im Ordner des Spiels

```
BombRedone.exe --replay userdata\2026-12-24_190512.bombrec
```

- Fenstertitel und eine Marke unten rechts zeigen „REPLAY“. Tastatur und Maus steuern dabei nichts, ein Besuch der Einstellungen fehlt; F11, F12 und das Schließen des
  Fensters gehen.
- Auf dem Datenträger ändert sich nichts: Spielstände bleiben im Arbeitsspeicher, eine Wiedergabe wird nicht aufgezeichnet. Nur auf
  Wunsch (`--report`) entsteht ein Fehlerprotokoll.
- Nötig sind genau die Version (mit Commit), die Originaldateien und die Schriften der Aufzeichnung. Passt etwas nicht oder weicht die
  Wiedergabe ab, zeigt das Spiel eine Meldung (englisch) mit dem Grund; eine Taste beendet das Programm.
- Eine nach einem Absturz unvollständige Aufzeichnung läuft bis zum Absturz, eine beschädigte bis kurz vor die beschädigte Stelle.
- Dateien über 128 MB (mehr als 40 Spielstunden) lehnt die Wiedergabe ab.

## Fehlerprotokoll

Stürzt das Spiel ab, schreibt es eine Textdatei in den Ordner `userdata`, z. B. `report-2026-12-24_190512.txt`, und zeigt in einem
Meldungsfenster, was passiert ist und wo die Datei liegt. Das gilt auch für Fehler, bevor das Spielfenster erscheint (z. B. fehlende
Grafikunterstützung). Die letzten 10 Protokolle (je höchstens 1 MB) bleiben erhalten; Aufzeichnungen, `settings.json` und `window.json` sind davon nicht
betroffen.

- **Inhalt:** Version mit Commit, Windows-Version, Grafik- und Tongerät, Name der Aufzeichnung, Meldungen des Laufs, Fehler mit
  Aufrufliste.
- **Nicht enthalten:** Ordner, Benutzer- und Rechnername, Inhalte und Namen von Spielständen, Inhalt der `BOMB.CFG`. Der Name des
  Tongeräts steht so da, wie Windows ihn nennt; wer ein Gerät nach sich benannt hat, sieht vor dem Weitergeben nach.
- Das Protokoll bleibt auf dem Rechner; das Spiel überträgt nichts.
- **Ohne Absturz:** `BombRedone.exe --report` schreibt das Protokoll beim Beenden, z. B. wenn der Ton fehlt.
- **Bei einer Wiedergabe** entsteht nur mit `--report` ein Protokoll
  (`BombRedone.exe --replay "<Aufzeichnung>" --report`). Dabei wird kein älteres gelöscht: Gibt es schon 10, entsteht keines.
- Kein Protokoll gibt es, wenn das Programm von außen beendet wird oder der Fehler im Grafiktreiber selbst liegt. Lässt es sich nicht
  speichern, sagt das Meldungsfenster das.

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
das Fehlerprotokoll (`report-….txt`) und die Aufzeichnung des Laufs (`.bombrec`) oder der Spielstand.

**Lizenz:** keine; alle Rechte vorbehalten (Entscheidung R7-D2 = C). Tank Wars ist ein Werk von Kenneth Morse.
