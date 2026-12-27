# Arbeitspakete

Die Portierung ist in Pakete (Spuren) aufgeteilt, die parallel in eigenen Chats bearbeitet werden können. Jede Spur hat einen
Branch `paket/<name>` mit einem PR, eigene Dateien und klare Abnahmekriterien. Regeln und Einrichtung: [AGENTS.md](../AGENTS.md).
Den Status pflegt jede Spur nur in ihrem eigenen Abschnitt. Abgeschlossene Runden stehen in [archiv/](archiv/).

**Koordination:** Die Leitstelle verteilt Pakete, prüft und mergt Pull Requests und pflegt Plan und Doku
(Rollen: [prozess/zusammenarbeit.md](prozess/zusammenarbeit.md)). **Spuren starten erst nach dem Go des Nutzers.**

## Aktuelle Runde: Runde 9 – Bedienung (Entwurf Leitstelle 27.12.2026, R7-D11 = A)

Runde 8 ist abgeschlossen ([archiv/runde-8.md](archiv/runde-8.md)). Die Spuren beginnen erst nach dem Go des Nutzers und nach den
Entscheidungen R9-D1 bis R9-D6 (unten). Grundsatz aus `erweiterungen/katalog.md`: Ohne Zutun des Spielers bleibt das Spiel bitgleich.

| Spur | Inhalt | Reihenfolge | Modell |
|---|---|---|---|
| `keine-waffe` | #472: Hänger ohne brauchbare Waffe (R8-D3 = C, R9-D1) | 1., gleichzeitig mit `einstellungen` | Claude Opus 5.6 |
| `einstellungen` | E3: Einstellungen im Remake | 1. | Claude Opus 5.6 |
| `gamepad` | E4: Gamepad-Steuerung | 2., nach dem Merge von `einstellungen` | Claude Opus 5.6 |
| `p3-runde-9` | #466 samt Nachträgen, weitere P3 der Runde | zuletzt | Claude Opus 5.6 |

`keine-waffe` ändert nur Core und berührt keine Datei von `einstellungen`. `einstellungen` und `gamepad` teilen sich `DesktopGame.cs`,
`DesktopInput.cs` und `docs/spielen.md` und laufen deshalb nacheinander. Danach Gesamtreview (ChatGPT) und Probe des Nutzers unter Windows.

### Offene Entscheidungen des Nutzers

**R9-D1: Nur noch ein Laserrest als Waffe (#472).** R8-D3 = C gilt für den leeren Bestand. Bei der Planung gefunden: Hat ein Panzer nur noch
Laser mit Bestand 1–99, hängt das Spiel ebenso (`TurnSession.ChangeWeapon`); bei genau 100 wechselt es endlos auf dieselbe Waffe, der Zug
endet nie. Der Laser verbraucht beim Schuss so viel Bestand, wie die Kraft beträgt; ein Rest ist also möglich. Probe: Kommentar in #472.

| Option | Vorteil | Nachteil |
|---|---|---|
| **A (Empfehlung):** auch dann eine Baby Missile; der Laserrest bleibt | gleiche Regel wie R8-D3, kein Hänger | weitere `[APPROX]` |
| B: Laserrest darf abgefeuert werden | Rest ist nutzbar | ändert die Regel des Originals, dass der Laser mehr als 100 braucht |
| C: so lassen | kein Aufwand | das Spiel hängt weiter |
| D: erst in DOSBox nachstellen | Verhalten des Originals belegt | Aufnahme nötig; Ergebnis ist vermutlich derselbe Hänger |

**R9-D2: Wo öffnet man die Einstellungen?**

| Option | Vorteil | Nachteil |
|---|---|---|
| **A (Empfehlung):** eigenes Fenster mit F9, überall außer im Boss-Bildschirm; das Spiel steht solange still | Originalbilder unverändert, auch mitten im Zug erreichbar | Taste muss man kennen (Hinweis in `spielen.md` und im Fenstertitel) |
| B: neuer Eintrag im Hauptmenü | leicht zu finden | verändert ein Originalbild; während des Spiels nicht erreichbar |
| C: nur eine Datei von Hand bearbeiten | wenig Aufwand | unbequem, Fehler beim Tippen |
| D: eigenes Fenster vor dem Spielstart | Original unberührt | ein Schritt mehr bei jedem Start, im Spiel nicht erreichbar |

**R9-D3: Was gehört in die Einstellungen?**

| Option | Vorteil | Nachteil |
|---|---|---|
| A: Lautstärke, Tasten, Vollbild und 4:3 | kleinster Umfang | Spieloptionen (Wände, Wind, Effect, …) beginnen weiter bei jedem Start neu |
| **B (Empfehlung):** wie A, dazu der Schalter „Spieloptionen merken“ (Voreinstellung aus): die Werte aus „Game Options“ und „Sound Options“ gelten beim nächsten Start wieder | ersetzt `BOMBCFG.EXE` für alles, was die Menüs zeigen; `BOMB.CFG` bleibt unverändert | etwas mehr Aufwand |
| C: alle Werte der `BOMB.CFG` (auch Geschwindigkeiten) im Fenster | vollständiger Ersatz | viele technische Werte, großes Fenster |
| D: `BOMB.CFG` selbst schreiben | Einstellungen gelten auch im Original | ändert Dateien im Ordner der Originale (gegen R1-D3) |

**R9-D4: Wie werden Tasten belegt?** Betrifft nur die Tasten im Zug (Winkel, Kraft, Kraft schnell, Waffe vor/zurück, Schuss, Richtung, H, V).

| Option | Vorteil | Nachteil |
|---|---|---|
| **A (Empfehlung):** je Aktion eine zusätzliche Taste; die Originaltaste gilt weiter | man kann sich nicht aussperren, die Tastenübersicht (F1) bleibt richtig | Originaltasten werden nicht frei |
| B: Taste ersetzt die Originaltaste | volle Freiheit | F1 zeigt Falsches, Zurücksetzen nötig |
| C: feste Sätze zur Auswahl (Original, WASD) | einfach zu bedienen | keine eigenen Wünsche; W und D sind auch Tasten des Cheats |
| D: keine Belegung, nur Ton | wenig Aufwand | Teil von E3 entfällt |

**R9-D5: Für wen gilt das Gamepad?**

| Option | Vorteil | Nachteil |
|---|---|---|
| **A (Empfehlung):** wie eine zweite Tastatur: jedes angeschlossene Gamepad steuert den Tastaturspieler, der am Zug ist | keine Änderung an Spielerauswahl und Spielständen; ein Gamepad reicht für alle | niemand ist vor fremden Eingaben geschützt |
| B: jedes Gamepad fest einem Spieler zuordnen | klare Zuordnung | Zuordnung einrichten und merken, mehr Aufwand |
| C: neue Steuerart „Gamepad“ neben Tastatur, Maus und Computer | sichtbar in der Spielerauswahl | verändert Originalbilder; Spielstände passen nicht mehr zum Original |

**R9-D6: Umfang und Voreinstellung des Gamepads.** Der Katalog verlangt „standardmäßig aus“.

| Option | Vorteil | Nachteil |
|---|---|---|
| **A (Empfehlung):** Zug und Menüs, feste Belegung, Voreinstellung **an**; Namen und Spielstandnamen weiter mit der Tastatur | anstecken und spielen; ohne Gamepad ändert sich nichts | Ausnahme vom Katalog |
| B: wie A, Voreinstellung aus | Regel des Katalogs eingehalten | muss erst mit F9 eingeschaltet werden |
| C: wie A, dazu Belegung frei wählbar | eigene Wünsche | mehr Aufwand, größeres Fenster |
| D: wie A, dazu Namen mit dem Gamepad eingeben | ganz ohne Tastatur spielbar | neue Eingabehilfe über Originalbildern |

### Spur `keine-waffe` (#472)

- **Inhalt:** Am Zugbeginn (`TurnSession.Begin`) bekommt ein Panzer genau eine Baby Missile und sie als gewählte Waffe, wenn keine Waffe
  Bestand über 0 hat; bei R9-D1 = A auch, wenn nur der Laser mit höchstens 100 übrig ist. Gilt für Menschen und Computer, `[APPROX]`. In allen
  anderen Fällen bitgleich.
- **Mitprüfen, nicht mitändern:** A087 und A089 (`Intelligence.Execute`, `Lobber`): Dort endet das Spiel mit einer Ausnahme, wenn ein Computer
  nur Waffen besitzt, die seine Wahl nicht erreicht. In 8000 Zufallspartien (Review #471) kam das nicht vor. Lässt es sich mit einem im Spiel
  erreichbaren Bestand auslösen: Beleg und Optionen in die Übergabe (`AGENTS.md` §2.10).
- **Dateien:** `src/BombRedone.Core/Turn/TurnSession.cs`, `tests/BombRedone.Core.Tests/Turn/**`, `docs/analyse/zug.md`,
  `docs/analyse/restliste-v1.md` und `restliste-v1-klassen.csv` (neuer Eintrag, Klasse E).
- **Abnahme:** rote Tests mit Zeitgrenze vor dem Fix: Bestand leer; bei R9-D1 = A auch Laser 1, 99 und 100. Gegenproben: Laser 101 und jede andere einzelne
  Waffe bleiben unverändert; Computer aller sieben Arten schießen danach. Vorhandene Proben und Zufallspartien bitgleich. `tools/pruefen.sh --schnell`.

### Spur `einstellungen` (E3)

Beschrieben für R9-D2 = A, R9-D3 = B, R9-D4 = A; bei anderer Wahl passt die Leitstelle den Abschnitt vor dem Start an.

- **Teil 1, Datei und Lautstärke:** `userdata/settings.json` mit Version, gelesen und geschrieben wie `window.json` (Entwurfsdatei, Rückfall auf
  die Voreinstellung bei fehlender oder beschädigter Datei, Größengrenze). Lautstärke 0–100 %, Voreinstellung 100 % = heutiger Ton. Sie wirkt erst
  **am Tongerät** (`SpeakerOutput.Device`), nicht auf die Werte in `SampleQueue`: `SoundLeft` sucht den letzten Wert ungleich 0 und steuert über
  `TurnEnded` den Ablauf; Stumm darf ihn nicht ändern.
- **Teil 2, Fenster mit F9:** englischer Text in der 8×8-Schrift, bedienbar mit Tastatur und Maus: Lautstärke, Vollbild, 4:3, Tasten, Spieloptionen merken,
  Zurücksetzen. F11 und F12 gelten weiter. Solange es offen ist, bekommt das Spiel kein Update, der Ton steht, die Aufzeichnung wächst nicht. Nach
  dem Schließen zählt die Pause nicht als vergangene Zeit, und noch gehaltene Tasten wirken erst nach dem Loslassen. F10 schließt das Fenster und öffnet den
  Boss-Bildschirm.
- **Teil 3, Tasten im Zug:** Die zusätzliche Taste setzt nur den Eintrag der Originaltaste in der Tastentabelle `DS:452A` (`DesktopInput.HeldScancodes`).
  Die getippten Zeichen (`ScreenInput.Keys`) bleiben unverändert, damit Menüs und Namenseingabe normal gehen. Abgelehnt werden Tasten, die schon
  etwas bedeuten: alle Originaltasten im Zug samt Ziffern und Cheat (Einfg, Entf, C, W, G, D), Esc, Strg, Alt, Umschalt, F-Tasten, Y, N, M, Q, S, P, R.
- **Teil 4, Spieloptionen merken:** Die gemerkten Werte überlagern den Inhalt der `BOMB.CFG` (bzw. die Voreinstellungen), **bevor** `GameRecorder.Config` ihn
  aufnimmt. So enthält die Aufzeichnung die wirksamen Werte, und die Wiedergabe braucht `settings.json` nicht. `BOMB.CFG` wird nie geschrieben.
- **Wiedergabe:** Lautstärke, Vollbild und 4:3 lassen sich ändern, gespeichert wird nichts; die Tastenbelegung hat keine Wirkung.
- **Dateien:** neue Dateien in `src/BombRedone.Desktop/` und `src/BombRedone.UI/Screens/`; `DesktopGame.cs`, `DesktopInput.cs`, `ProgramRun.cs`, `PlaybackLoop.cs`,
  `SpeakerOutput.cs`, `GameFlow.cs`; `src/BombRedone.Formats/GameConfig.cs` (nur Schreiben in Bytes, falls nötig);
  `tests/BombRedone.Desktop.Tests/**`, `tests/BombRedone.UI.Tests/**`, `tests/BombRedone.Formats.Tests/**`, `docs/spielen.md`.
- **Abnahme:** ohne `settings.json` und ohne F9 ganze Partien bitgleich zur Base (`RandSeed`, Bildschirm, Tonbefehle). Dieselbe Partie mit Lautstärke 0
  und 100 % hat denselben Ablauf, auch mit Computern. Aufzeichnung mit gemerkten Optionen, zusätzlichen Tasten und einer F9-Pause mitten im Flug
  lässt sich ohne `settings.json` wiedergeben. Beschädigte, zu große und schreibgeschützte Datei: Spiel läuft. Fehlerprotokoll ohne neue persönliche Angaben.

### Spur `gamepad` (E4)

Beschrieben für R9-D5 = A und R9-D6 = A.

- **Technik:** MonoGame `GamePad` (vier Gamepads); ein Zustand je Update, erst in `DesktopInput` in Tasten übersetzt. Die Aufzeichnung enthält nur
  die übersetzten Tasten, ihr Format bleibt gleich, und die Wiedergabe braucht kein Gamepad.
- **Zwei Wege wie bei der Tastatur:** Der Zug liest die Tastentabelle, die Menüs lesen getippte Tasten. Deshalb darf ein Knopf je Weg etwas anderes bedeuten:

  | Gamepad | im Zug (Tastentabelle) | in Menüs (getippt) |
  |---|---|---|
  | Steuerkreuz, linker Stick | Pfeiltasten: Winkel, Kraft | Pfeiltasten |
  | A | Enter: Schuss | Enter |
  | B | V | Esc |
  | X | I: Richtung wechseln | Leertaste (umschalten, im Einkauf „+“) |
  | Y | H | „-“ (im Einkauf) |
  | LB / RB | Umschalt+Tab / Tab: Waffe | – |
  | LT / RT | Bild ab / Bild auf: Kraft schnell | – |
  | Back / Start | – / Strg+P: Status und Pause | F1: Tastenübersicht / – |

- **Randfälle:** Fenster ohne Fokus: Gamepad wirkt nicht. Abziehen während eines gehaltenen Knopfs: Taste gilt als losgelassen. Totzone für Stick und
  Schultertasten mit getrennter Schwelle für Drücken und Loslassen. Gleichzeitig Tastatur und Gamepad: beide gelten. Schalter im Fenster mit F9.
- **Vor der Umsetzung prüfen:** jeder Bildschirm per Codesuche, ob er mit diesen Knöpfen erreichbar und verlassbar ist (auch Auswahl der
  Gegnerliste, Teams, MIRV-Dialog, Strg+Q-Abfrage). Sackgassen mit Vorschlag in die Übergabe.
- **Dateien:** neue Datei in `src/BombRedone.Desktop/`, `DesktopGame.cs`, `DesktopInput.cs`, das Fenster aus `einstellungen`,
  `tests/BombRedone.Desktop.Tests/**`, `tests/BombRedone.UI.Tests/**` (nur das Fenster), `docs/spielen.md`.
- **Abnahme:** Übersetzung mit Werten statt Gerät getestet (jeder Knopf, Totzone, Fokus, Abziehen); eine Partie vom Titel bis zur Wertung nur mit
  Gamepad-Werten, aufgezeichnet und ohne Gamepad wiedergegeben; ohne Gamepad bitgleich zur Base. Echte Geräte: Probe des Nutzers unter Windows.

### P3-Lauf `p3-runde-9` (#466)

- **Teil 1, Zug:** dieselbe Taste zweimal innerhalb einer Verzögerung (`PlayfieldTurnDriver.cs`); roter Test zuerst. Zeilennummern in `restliste-v1.md`.
- **Teil 2, Fehlerprotokoll:** Ordnername mit Zeilenumbruch (`ErrorReport.cs`, nur Linux); roter Test zuerst.
- **Teil 3, nur Tests:** `NumberedFiles.DeleteOld` bei gescheitertem Löschen; Name der Aufzeichnung im Protokoll; `UserData.Folder` für
  Aufzeichnung und Fenstereinstellungen in `DesktopGame`; Kraftgrenze 32767 nur im Ersatzfall (Windless Wit: Energie 19, Ziel (−181, −151), Winkel 40);
  `ComputerRandomBattlesTests` um `Play` 166, 580, 1666, 2434, 2714, 3661, 4024, 4197, 4947. Jeder Test mit Gegenprobe (Mutation wird rot).
- **Teil 4:** weitere P3 der Runde. **Dateien:** die genannten samt Tests, `docs/analyse/zug.md`. **Abnahme:** `tools/pruefen.sh --schnell`.
- Die Doku-Berichtigung in `archiv/runde-8.md` (Nachtrag aus #475) ist mit diesem Plan erledigt.

### Probe des Nutzers unter Windows (Rundenende)

- Neuer Ablageort aus Runde 8 (#474): Ordner `userdata` neben `BombRedone.exe`, Meldungsfenster, Start unter `C:\Program Files`; F11 aus dem maximierten Fenster.
- Fenster mit F9, Lautstärke, eigene Taste, gemerkte Spieloptionen nach Neustart; Gamepad im Zug, in Menüs und beim Abziehen.

### Status

- 25.12.2026: Runde 8 archiviert; Runde 9 wartet auf die Planung (Leitstelle).
- 27.12.2026: Plan vorgelegt; wartet auf R9-D1 bis R9-D6 und das Go des Nutzers (Leitstelle).
