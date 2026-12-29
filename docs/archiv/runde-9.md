# Runde 9 – Bedienung (Plan 27.12.2026, abgeschlossen 29.12.2026)

Go des Nutzers am 27.12.2026 für alle vier Spuren. Ergebnis: **Einstellungen (E3) und Gamepad (E4) sind auf `main`**, der Hänger ohne brauchbare
Waffe (#472) ist behoben. Ohne Zutun des Spielers bleibt das Spiel bitgleich, bis auf den Knopf „Settings“ im Hauptmenü (R9-D2), das randlose
Vollbild (R9-D12) und die unten genannten Korrekturen. Entscheidungen R9-D1 bis R9-D13: [entscheidungen.md](../entscheidungen.md).

| Ergebnis | Stand |
|---|---|
| `keine-waffe` | #481 (Erstreview #488); erledigt #472 |
| `einstellungen` (E3) | #482 (Erstreview #487, Fixlauf, Delta-Prüfung der Leitstelle) |
| `gamepad` (E4) | #489 (Erstreview #490 „nein“ wegen P2-1, Fixlauf, Delta-Prüfung der Leitstelle) |
| `p3-runde-9` | #491 (Erstreview #492, Fixlauf, Delta-Prüfung der Leitstelle); erledigt #466, #478, #484 |
| `tasten-ueberlappung` (R9-D10) | #494 (Erstreview #495); erledigt #493 |
| `p3-tastendruecke` (R9-D11, R9-D13) | #498 (Erstreview #501); erledigt #496 |
| `vollbild` (R9-D12) | #503 (Erstreview #504); erledigt #500 |

**Gesamtreview** (Codex, #497): „ja“ für `4d290a8`, ein P3 zur F1-Hilfe, mit #498 behoben. #498 und #503 kamen danach und haben je ein eigenes
Erstreview.

**Korrekturen am Ablauf:** Im Zug zählt jeder kurze Tastendruck genau einmal, auch überlappend oder im selben Bild (R9-D10; Grenzen in
`analyse/zug.md` §9). Drücke vor dem Öffnen von MIRV-Dialog und Zielwahl verfallen (R9-D11, R9-D13). Findet ein Computer keine brauchbare Waffe nach
seinen Regeln, nimmt er eine vorhandene (R9-D7).

**Probe unter Windows** (29.12.2026, Stand `4d290a8`, [Bericht](https://github.com/kaaasi/bomb-redone/pull/489#issuecomment-8193116577), bedient
von Claude per Computer use): Ablageort, Einstellungen, Neustart, Partie, Wiedergabe und Protokoll bestanden. Zwei Fehler (abgeschnittenes
Vollbild, Startmeldung ohne Ordner) stehen in #500 und sind mit #503 behoben, unter Windows aber noch nicht bestätigt: Das abgeschnittene Bild
trat unter Linux und Wine nicht auf, seine genaue Ursache ist nicht belegt. Eine einmalig falsche Fensterlage (899,241) blieb ungeklärt; #503 fand
im Code keinen Weg dorthin. Schnelles Tippen (Punkt E) war nur ohne Überlappung prüfbar.

**Offen** (Einzelheiten in `arbeitspakete.md`, „Offene Proben des Nutzers“): Nachprüfung des Vollbilds, schnelles
Tippen mit Überlappung, Start unter `C:\Program Files` (Punkt J,
ab 05.01.2027), Xbox-Controller, Urteil zum Ton.

**Bekannte Folgen:** Spielstände mit Gamepad-Spieler passen nicht zum Original (R9-D5). Aufzeichnungen haben Format 3 und laufen weiterhin nur mit
genau der Version, die sie geschrieben hat.

**Offene Issues am Rundenende:** #502 und #505 (beide P3).

## Plan und Status (Stand Rundenende)

## Runde 9 – Bedienung (Plan Leitstelle 27.12.2026, R7-D11 = A)

Runde 8 ist abgeschlossen ([archiv/runde-8.md](runde-8.md)). Go des Nutzers für alle vier
Spuren am 27.12.2026, Start nach Review und Merge dieses Plans. Entscheidungen R9-D1 bis R9-D6: [entscheidungen.md](../entscheidungen.md). Grundsatz aus `erweiterungen/katalog.md`: Ohne Zutun des Spielers bleibt das Spiel bitgleich;
einzige Ausnahme ist der neue Knopf im Hauptmenü (R9-D2 = B).

| Spur | Inhalt | Reihenfolge | Modell |
|---|---|---|---|
| `keine-waffe` | #472: Hänger ohne brauchbare Waffe (R8-D3 = C, R9-D1) | 1., gleichzeitig mit `einstellungen` | Claude Opus 5.6 |
| `einstellungen` | E3: Einstellungen im Remake | 1. | Claude Opus 5.6 |
| `gamepad` | E4: Gamepad-Steuerung | 2., nach dem Merge von `keine-waffe` und `einstellungen` | Claude Opus 5.6 |
| `p3-runde-9` | #466 samt Nachträgen, #478, #484 (R9-D7), weitere P3 der Runde | zuletzt | Claude Opus 5.6 |

`keine-waffe` ändert nur Core und teilt mit `einstellungen` nur die Restliste (`restliste-v1*`, je eigene Einträge; wer später mergt, rebased).
`gamepad` ändert auch `TurnSession.cs` und beginnt deshalb erst, wenn beide gemergt sind. `einstellungen` und `gamepad` teilen sich `DesktopGame.cs`,
`DesktopInput.cs` und `docs/spielen.md` und laufen deshalb nacheinander. Danach Gesamtreview (ChatGPT) und Probe des Nutzers unter Windows.

### Spur `keine-waffe` (#472)

- **Inhalt:** Am Zugbeginn (`TurnSession.Begin`) bekommt ein Panzer genau eine Baby Missile und sie als gewählte Waffe, wenn keine Waffe
  Bestand über 0 hat; auch, wenn nur der Laser mit höchstens 100 übrig ist (R9-D1 = A; der Laserrest bleibt). Gilt für Menschen und Computer, `[APPROX]`. In allen
  anderen Fällen bitgleich.
- **Mitprüfen, nicht mitändern:** A087 und A089 (`Intelligence.Execute`, `Lobber`): Dort endet das Spiel mit einer Ausnahme, wenn ein Computer
  nur Waffen besitzt, die seine Wahl nicht erreicht. In 8000 Zufallspartien (Review #471) kam das nicht vor. Lässt es sich mit einem im Spiel
  erreichbaren Bestand auslösen: Beleg und Optionen in die Übergabe (`AGENTS.md` §2.10).
- **Dateien:** `src/BombRedone.Core/Turn/TurnSession.cs`, `tests/BombRedone.Core.Tests/Turn/**`, `docs/analyse/zug.md`,
  `docs/analyse/restliste-v1.md` und `restliste-v1-klassen.csv` (neuer Eintrag, Klasse E).
- **Abnahme:** rote Tests mit Zeitgrenze vor dem Fix: Bestand leer; nur Laser 1, 99 und 100. Gegenproben: Laser 101 und jede andere einzelne
  Waffe bleiben unverändert; Computer aller sieben Arten schießen danach. Vorhandene Proben und Zufallspartien bitgleich. `tools/pruefen.sh --schnell`.
- **Status:** 27.12.2026 fertig, wartet auf Erstreview (#481). A089 und ein weiterer Hänger mit Laserrest bei Computern: Optionen in der Übergabe.

### Spur `einstellungen` (E3)

- **Teil 1, Datei und Lautstärke:** `userdata/settings.json` mit Version, gelesen und geschrieben wie `window.json` (Entwurfsdatei, Rückfall auf
  die Voreinstellung bei fehlender oder beschädigter Datei, Größengrenze). Lautstärke 0–100 %, Voreinstellung 100 % = heutiger Ton. Sie wirkt erst
  **am Tongerät** (`SpeakerOutput.Device`), nicht auf die Werte in `SampleQueue`: `SoundLeft` sucht den letzten Wert ungleich 0 und steuert über
  `TurnEnded` den Ablauf; Stumm darf ihn nicht ändern.
- **Teil 2, Knopf im Hauptmenü und Bildschirm (R9-D2 = B):** Knopf „Settings“ im Stil von „Load Game“ unter diesem (freie Fläche links unten), Taste S
  und Mausklick; die fünf Einträge und ihre Marken bleiben, wie sie sind. Der Bildschirm ist englisch, bedienbar mit Tastatur und Maus: Lautstärke, Vollbild,
  4:3, Tasten, Spieloptionen merken, Zurücksetzen. F11 und F12 gelten weiter. Kein Zugang während einer Partie (das Hauptmenü kommt dort nicht wieder).
  Die Bildvergleiche des Hauptmenüs nehmen genau das Rechteck des Knopfs aus; alle anderen Pixel bleiben gleich. Knopf `[APPROX]` („nur Remake“).
- **Aufzeichnung:** Der Bildschirm liegt außerhalb der aufgezeichneten Bildschirme: Solange er offen ist, bekommt das Spiel kein Update, danach zählt die
  Pause nicht als vergangene Zeit, und noch gehaltene Tasten wirken erst nach dem Loslassen. In der Wiedergabe öffnet er sich nicht, das Spiel läuft
  gleich weiter. Tasten wirken vor `Held`, Spieloptionen stecken in `Config`, Lautstärke und Bild ändern den Ablauf nicht.
  Nur die geltende Belegung braucht einen eigenen Satz (`RecordingFormat.Version` 2), weil die Tastenübersicht sie zeigt und ihr Bild in die Prüfpunkte eingeht.
- **Teil 3, Tasten im Zug (R9-D4 = B):** Winkel, Kraft, Kraft schnell, Waffe vor/zurück, Schuss, Richtung, H und V. Die neue Taste **ersetzt** die
  Originaltaste (samt Ziffernblock) in der Tastentabelle `DS:452A` (`DesktopInput.HeldScancodes`); getippte Zeichen (`ScreenInput.Keys`) bleiben
  unverändert, damit Menüs und Namenseingabe normal gehen. Der Ersatz gilt überall, wo die Runde die Tabelle liest, also auch im
  MIRV-Dialog (dort wählen die Tasten für Kraft). Die Zielwahl liest getippte Zeichen und behält ←/→, Leertaste und Enter. Sonderfall „Waffe zurück“ (Original: Umschalt+Tab): Eine eigene Taste dafür setzt Umschalt und Tab
  in der Tabelle; Umschalt mit der Taste für „Waffe vor“ bedeutet immer „zurück“. Liegt „vor“ auf einer
  neuen Taste, ist Tab frei (auch mit Umschalt) und wieder belegbar. Voreinstellung und Zurücksetzen: Tab und Umschalt+Tab. Festlegungen gegen Aussperren: **Enter** schießt und bestätigt immer, Enter und Esc schließen die Übersicht immer; je Aktion genau eine Taste,
  Doppelbelegung wird abgelehnt oder getauscht; nicht belegbar sind Esc, Enter, Strg, Alt, Umschalt, F-Tasten, Ziffern, Y und N. Solange Strg gehalten ist, gilt
  die Originalbelegung (Strg+S, P, R, Q, M). **Tastenübersicht (F1), Nutzer 27.12.2026:** Für Tastaturspieler steht in jeder Zeile mit geänderter Belegung der Name der geltenden Taste (H und V in ihrer
  gemeinsamen Zeile beide), beim Schuss auch Enter, sobald seine Taste geändert ist (`[APPROX]`, nur Remake). Ohne geänderte Belegung bleibt das Bild bitgleich zum
  Original; lange Tastennamen müssen in die Zeile passen. Die Taste für die Richtung (I) hat im Original keine Zeile: Nur wenn sie geändert ist, steht
  rechts neben „Keyboard:“ (y = 21) „Change Direction: <Taste>“ in den Farben der anderen Zeilen.
- **Teil 4, Spieloptionen merken (R9-D3 = B):** Schalter, Voreinstellung aus; Werte aus „Game Options“ und „Sound Options“ sowie „Games“. Gespeichert wird
  beim Verlassen dieser Bildschirme und der Einstellungen sowie bei START; Strg+S während einer Partie zählt nicht. Die gemerkten Werte
  überlagern den Inhalt der `BOMB.CFG` (bzw. die Voreinstellungen), **bevor** `GameRecorder.Config` ihn aufnimmt; die Wiedergabe braucht
  `settings.json` nicht. `BOMB.CFG` wird nie geschrieben.
- **Dateien:** neue Dateien in `src/BombRedone.Desktop/` und `src/BombRedone.UI/Screens/`; `DesktopGame.cs`, `DesktopInput.cs`, `ProgramRun.cs`, `PlaybackLoop.cs`,
  `SpeakerOutput.cs`, `GameFlow.cs`, `MenuScreen.cs`, `KeyHelpScreen.cs`, `KeyHelpKeyScreen.cs`, `GameRecorder.cs`, `GameReplay.cs`, `Recording*.cs`,
  `docs/analyse/tastenhilfe.md`, `docs/anforderungen/bildschirme.md` (B4a); `src/BombRedone.Formats/GameConfig.cs` (nur
  Schreiben in Bytes); `tests/BombRedone.Desktop.Tests/**`, `tests/BombRedone.UI.Tests/**`, `tests/BombRedone.Formats.Tests/**`,
  `docs/spielen.md`, `docs/anforderungen/menue.md`, `docs/analyse/restliste-v1*` (nur eigene neue Einträge).
- **Abnahme der Tastenübersicht:** Bild mit unveränderter Belegung (vorhandene Prüfsummen), nur geänderter Richtung, teilweise und
  vollständig geänderter; Wiedergabe ohne `settings.json` mit mindestens 300 Updates lang geöffneter Übersicht (Abstand der Prüfpunkte), Gegenprobe ohne den
  Belegungssatz wird rot.
- **Abnahme:** ohne `settings.json` ganze Partien bitgleich zur Base (`RandSeed`, Tonbefehle, Bildschirm bis auf den Knopf). Dieselbe Partie mit
  Lautstärke 0 und 100 % hat denselben Ablauf, auch mit Computern. Aufzeichnung mit gemerkten Optionen, ersetzten Tasten und einem Besuch der Einstellungen
  lässt sich ohne `settings.json` wiedergeben; dabei wird nichts gespeichert. Beschädigte, zu große und schreibgeschützte Datei: Spiel läuft.
  Fehlerprotokoll ohne neue persönliche Angaben. `tools/pruefen.sh --schnell`.
- **Status:** 27.12.2026 alle vier Teile fertig, wartet auf Review (#482). Nachträglich vom Nutzer (27.12.2026): Die Tastenübersicht (F1) zeigt
  geänderte Tasten so, wie sie eingestellt sind; dafür Aufzeichnungsformat 2 (`tastenhilfe.md` §3.2).
  Erstreview „ja“ (#487); Fixlauf fertig: P3-1 (gehaltene Tasten ohne Scancode) und „Change Direction“ in der Übersicht, wartet auf die Delta-Prüfung.

### Spur `gamepad` (E4)

R9-D5 = C (eigene Steuerart), R9-D6 = B + C + D (anfangs aus, Belegung wählbar, Namen per Gamepad).

- **Technik:** MonoGame `GamePad`; ein Zustand je Update, übersetzt in Eingaben, **bevor** die Aufzeichnung sie aufnimmt. Die Wiedergabe braucht
  kein Gamepad. Ist das Gamepad ausgeschaltet, wird es nicht abgefragt und **kein** Bild ändert sich.
- **Teil 1, Steuerart:** Schalter „Gamepad“ in den Einstellungen, Voreinstellung aus; der Zustand gehört als neuer Satz in die Aufzeichnung
  (`RecordingFormat.Version` 3), ebenso alles andere, wovon der Ablauf neu abhängt. Nur wenn er an ist, zeigt die
  Spielerauswahl unter „COMPUTER“ das Wort „GAMEPAD“. Neue Steuerart 4 (`PlayerControl`); jede Stelle, die Tastatur, Maus und Computer
  unterscheidet, per Codesuche prüfen (Zug, Zielwahl, MIRV, Statistik „Human (G)“, Teams, Spielstand). Spielstände schreiben 4 und lesen 1 bis 4; ohne
  Gamepad-Spieler bleiben sie bytegleich zum Original.
- **Teil 2, Zug:** Der Zug läuft wie bei der Tastatur, liest für den Gamepad-Spieler aber nur das Gamepad (Tastentabelle und, für die
  Zielwahl, getippte Zeichen: Steuerkreuz links/rechts und A). Alle angeschlossenen Gamepads gelten gleich,
  auch bei mehreren Gamepad-Spielern (Festlegung der Leitstelle: eines reicht, weitergeben genügt). **Kein Gamepad angeschlossen oder ausgeschaltet** (abgezogen,
  geladener Spielstand): Dann steuert die Tastatur diesen Spieler, damit der Zug nie hängt. Jederzeit-Tasten der Tastatur gelten immer.
- **Teil 3, Menüs:** Das Gamepad bedient alle Bildschirme vom Titel bis zum Spielende, auch „Load Game“, Einstellungen, Einkauf mit „+“ und „-“, Teams,
  Status, Tastenübersicht und die Abfragen mit Y/N (A = Y, B = N). Menüs und Einkauf nehmen Tastatur und Gamepad zugleich; die Trennung nach Steuerart
  gilt nur für den Zug samt Zielwahl und MIRV-Dialog. Vorher je Bildschirm per Codesuche prüfen, ob er erreichbar und verlassbar ist.
- **Teil 4, Belegung:** im Zug frei wählbar in den Einstellungen, ohne Doppelbelegung, mit Zurücksetzen; in Menüs fest. Voreinstellung:

  | Gamepad | im Zug | in Menüs |
  |---|---|---|
  | Steuerkreuz, linker Stick | Winkel, Kraft | Pfeiltasten |
  | A / B | Schuss / V | Enter / Esc |
  | X / Y | Richtung wechseln / H | Leertaste („+“) / „-“ |
  | LB / RB | Waffe zurück / vor | frei für Teil 3 |
  | LT / RT | Kraft schnell − / + | frei für Teil 3 |
  | Back / Start | Tastenübersicht / Status und Pause | frei für Teil 3 |

- **Teil 5, Namen:** Spieler-, Team- und Spielstandnamen mit dem Gamepad: auf/ab wechselt das Zeichen an der Schreibmarke, links/rechts bewegt sie, A
  bestätigt, X löscht. Umsetzung über die vorhandenen Tastenwörter der Namensfelder, ohne neue Bilder; erlaubt sind nur die Zeichen, die das Feld auch
  von der Tastatur nimmt.
- **Tastenübersicht (F1), Nutzer 27.12.2026:** für Gamepad-Spieler eine eigene Liste mit der geltenden Belegung im Stil der anderen (`[APPROX]`, nur Remake);
  steuert ersatzweise die Tastatur, zeigt sie deren Tasten. Die Belegung gehört in die Aufzeichnung.
- **Randfälle:** Fenster ohne Fokus: Gamepad wirkt nicht. Abziehen bei gehaltenem Knopf: gilt als losgelassen. Totzone für Stick und Schultertasten mit
  getrennter Schwelle für Drücken und Loslassen.
- **Dateien:** neue Dateien in `src/BombRedone.Desktop/`; die Dateien der Spur `einstellungen`; `src/BombRedone.Core/Setup/**`, `Turn/TurnSession.cs`,
  `Save/**`, `Battle/StatisticValues.cs`; `src/BombRedone.Formats/` (nur Steuerart im Spielstand); `src/BombRedone.UI/Screens/` (Spielerauswahl, Namensfelder,
  Tastenübersicht, `PlayfieldTurnDriver.cs`, `PlayfieldRoundScreen.cs`, `ScreenInput.cs` und die in Teil 1 bis 3 nötigen); `GameRecorder.cs`, `GameReplay.cs`,
  `Recording*.cs`; `src/BombRedone.Tools/TwsCommand.cs` (Name der Steuerart); alle Testprojekte; `docs/spielen.md`, `docs/anforderungen/spielerauswahl.md`, `docs/anforderungen/bildschirme.md` (B4a), `docs/formate/spielstand.md`,
  `docs/analyse/restliste-v1*` (nur eigene neue Einträge).
- **Abnahme:** Übersetzung mit Werten statt Gerät getestet (jeder Knopf, Totzone, Fokus, Abziehen, Rückfall auf die Tastatur). Eine Partie vom Titel bis zum
  Spielende nur mit Gamepad-Werten samt Namen, Einkauf, Speichern und Laden, aufgezeichnet und ohne Gamepad wiedergegeben. Ausgeschaltet: Bilder, Spielstände und
  Ablauf bitgleich zur Base. Im Zug reagieren Tastaturspieler nicht auf das Gamepad und umgekehrt (außer dem Rückfall auf die Tastatur). `tools/pruefen.sh --schnell`.
- **Status:** 28.12.2026 Erstreview „nein“ (P2-1, P3-1, P3-2); Fixlauf fertig samt R9-D8 (Taste G) und R9-D9, wartet auf die Delta-Prüfung (#489). Mit einem
  echten Gamepad noch nicht geprüft: Prüfschritte in der Übergabe.

### P3-Lauf `p3-runde-9` (#466)

- **Teil 1, Zug:** dieselbe Taste zweimal innerhalb einer Verzögerung (`PlayfieldTurnDriver.cs`); roter Test zuerst. Zeilennummern in `restliste-v1.md`.
- **Teil 2, Fehlerprotokoll:** Ordnername mit Zeilenumbruch (`ErrorReport.cs`, nur Linux); roter Test zuerst.
- **Teil 3, Tests** (kleine Umstellung in `DesktopGame.cs` erlaubt, damit sich die Übergaben ohne Fenster testen lassen)**:** `NumberedFiles.DeleteOld` bei gescheitertem Löschen; Name der Aufzeichnung im Protokoll; `UserData.Folder` für
  Aufzeichnung und Fenstereinstellungen in `DesktopGame`; Kraftgrenze 32767 nur im Ersatzfall (Windless Wit: Energie 19, Ziel (−181, −151), Winkel 40);
  `ComputerRandomBattlesTests` um `Play` 166, 580, 1666, 2434, 2714, 3661, 4024, 4197, 4947. Jeder Test mit Gegenprobe (Mutation wird rot).
- **Teil 4:** Verdacht aus dem Plan-Review (#478): Ladedialog öffnet sich nach einem Lesefehler womöglich sofort wieder
  (`MenuScreen._loadGame`); erst nachstellen. Dazu weitere P3 der Runde.
- **Teil 5, Waffenwahl der Computer (#484, R9-D7 = A):** Findet die Wahl nichts Brauchbares, nimmt der Computer eine Waffe, die er noch hat. In `Intelligence.Execute`
  überspringt die vorhandene Suche einen Laser mit höchstens 100, außer er ist schon die gewählte Waffe (`tank.Weapon`; sonst wird die Originalprobe `befehl`
  Fall 28 rot). In `Lobber` folgt nach der erfolglosen Suche 4 → 3 → 2 → 1 → 11 → 0 eine zweite Stufe 12, 11, …, 2 mit höchstens einem Umlauf; findet auch
  sie nichts (Bestand nur in 13 bis 17), bleibt die Ausnahme A089. `[APPROX]`, sonst bitgleich. Eigene Dateien: `src/BombRedone.Core/Computer/Intelligence.cs`,
  `Lobber.cs`, Tests dazu, `docs/analyse/computer.md`, `restliste-v1*` (A087, A089). Eigene Abnahme: rote Tests mit Zeitgrenze für beide Fälle (Zahlen in der
  Übergabe von #481) mit Rifleman, Twanger, Lobber und Lob & Shoot; vorhandene Proben und Zufallspartien bitgleich.
- **Für den ganzen Lauf:** Dateien: die genannten samt Tests, `docs/analyse/zug.md`. Abnahme: `tools/pruefen.sh --schnell`.
- Die Doku-Berichtigung in `archiv/runde-8.md` (Nachtrag aus #475) ist mit diesem Plan erledigt.
- **Status:** 28.12.2026 alle fünf Teile fertig (#491, Claude Opus 5.6), Erstreview „ja“ (#492). #478 hat sich bestätigt und ist behoben.
  Fixlauf fertig: P3-1 behoben, wartet auf die Delta-Prüfung; P3-2 (überlappende kurze Drücke, Vorbestand) wartet auf die Entscheidung des Nutzers.

### Probe des Nutzers unter Windows (Rundenende)

- Neuer Ablageort aus Runde 8 (#474): Ordner `userdata` neben `BombRedone.exe`, Meldungsfenster, Start unter `C:\Program Files`; F11 aus dem maximierten Fenster.
- Einstellungen aus dem Hauptmenü, Lautstärke, ersetzte Taste, gemerkte Spieloptionen nach Neustart.
- Xbox-Controller: Zug, Menüs, Namen, eigene Belegung, Abziehen und Wiederanstecken.
- **Wiedervorlage Leitstelle ab 05.01.2027, offen:** Punkt J der Windows-Probe vom 29.12.2026 (Kommentar in #489), vom Nutzer um eine Woche verschoben:
  Spiel samt `gamedata`, ohne `userdata`, nach `C:\Program Files\BombRedoneProbe` kopieren und ohne Administratorrechte starten. Erwartet: Es läuft normal,
  legt dort kein `userdata` an und schreibt nichts nach `%LOCALAPPDATA%\VirtualStore`. Die Administratorabfrage bestätigt der Nutzer; Kopieren und späteres Löschen nur nach seiner Zustimmung.

### Status

- 25.12.2026: Runde 8 archiviert; Runde 9 wartet auf die Planung (Leitstelle).
- 27.12.2026: R9-D1 bis R9-D6 entschieden, Go des Nutzers für alle vier Spuren; Plan geprüft (#477, #479) und gemergt (Leitstelle).
- 27.12.2026: Vorgabe des Nutzers: F1 zeigt geänderte Tasten und die Belegung des Gamepads; Spur `einstellungen` hat sie im Startaufruf (Leitstelle).
- 29.12.2026: Alle Spuren und Fixläufe gemergt, Gesamtreview „ja“; Runde 9 abgeschlossen (Leitstelle).
