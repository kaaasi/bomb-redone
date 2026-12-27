# Nachprüfung: Plan Runde 9 (PR #476)

- Base `80b923332277be6f98ba6a584925d7b6ab599f39` · Head `71b665dab3022a4168f3cce75f5395d9412d4356` (Checkout geprüft, sauber)
- Delta `8e402a4..71b665d` (nur `docs/arbeitspakete.md`); Erstreview: Review-PR #477, `2026-12-27-plan-runde-9.md`
- Reviewer: Claude, frische Sitzung ohne Mitarbeit am PR · **nur Codelesen** (reine Doku, `tools/pruefen.sh` entfällt)

## 1. Merge-Empfehlung: **nein**

P2-2 und P2-3 sowie alle sieben P3 sind eindeutig geregelt. Von P2-1 ist MIRV und Tastenübersicht geregelt, aber der neue Satz
behauptet für die Zielwahl etwas, das dem Code widerspricht. Behebbar mit einem Satz; nur P2, daher genügt danach die
Delta-Prüfung der Leitstelle (`zusammenarbeit.md` §5 Punkt 4).

| Befund | Stand |
|---|---|
| P2-1 Ersatz in MIRV und Übersicht | **teilweise**: MIRV und Übersicht geregelt, Zielwahl neu falsch (unten) |
| P2-2 „Waffe zurück“ | behoben; Rest P3 (unten) |
| P2-3 Dateigrenzen `gamepad` | behoben (`PlayfieldTurnDriver.cs`, `PlayfieldRoundScreen.cs`, `ScreenInput.cs`, „Teil 1 bis 3“) |
| P3 Nr. 1 Gamepad bei Tastaturspielern | behoben (Trennung nur im Zug, Abnahme angepasst) |
| P3 Nr. 2 Aufzeichnung | behoben: kein Satz für `einstellungen` (`ProgramRun.cs` nimmt `Held` nach `HeldScancodes` auf), Version 2 bei `gamepad` samt Dateien |
| P3 Nr. 3 Speicherzeitpunkt | behoben |
| P3 Nr. 4 „nur Tests“ | behoben (`DesktopGame.cs` erlaubt) |
| P3 Nr. 5 Y/N | behoben (A = Y, B = N) |
| P3 Nr. 6 `bombtool` | behoben (`TwsCommand.cs` in den Dateigrenzen) |
| P3 Nr. 7 Ladedialog | behoben (#478 in Teil 4, „erst nachstellen“) |

Erwartet offen, bestätigt: #466, #472, #478 sind offen (nur geplant).

## 2. Befunde

### P2-1 (Rest): Die Zielwahl liest die Tastentabelle nicht

[arbeitspakete.md Z. 55–56](https://github.com/kaaasi/bomb-redone/blob/71b665dab3022a4168f3cce75f5395d9412d4356/docs/arbeitspakete.md#L55-L56): „Der Ersatz gilt überall, wo die Runde die Tabelle liest, also auch in Zielwahl und
MIRV-Dialog“. Die Tastatur-Zielwahl ([TurnSession.cs Z. 700–782](https://github.com/kaaasi/bomb-redone/blob/71b665dab3022a4168f3cce75f5395d9412d4356/src/BombRedone.Core/Turn/TurnSession.cs#L700-L782))
liest nur den BIOS-Puffer (`Input.KeyPressed`/`ReadKey`, Pfeile als Scancode 75/77, Ende mit Zeichen 13/32), also die
getippten Zeichen, die laut Satz davor unverändert bleiben. Eine unbeaufsichtigte Spur müsste wählen: Zielwahl zusätzlich
übersetzen (gegen „getippte Zeichen bleiben unverändert“) oder die Originaltasten lassen (gegen „auch in Zielwahl“).

Beleg:

```
$ sed -n 700,782p src/BombRedone.Core/Turn/TurnSession.cs | grep -c Scancode
0
$ sed -n 700,782p src/BombRedone.Core/Turn/TurnSession.cs | grep -n "KeyPressed\|ReadKey"
33:                while (!Input.KeyPressed);
35:                key = UpCase(Input.ReadKey());
38:                    key = Input.ReadKey();
```

Vorschlag (kleinster Eingriff, passt zu F1 mit Originaltasten): „… also auch im MIRV-Dialog (dort wählen die Tasten für
Kraft). Die Zielwahl liest getippte Zeichen und behält ←/→, Leertaste und Enter.“ Soll die Belegung auch dort gelten, muss
der Plan das ausdrücklich als Ausnahme von „getippte Zeichen bleiben unverändert“ sagen.

### P3

1. **Voreinstellung „Waffe zurück“ bei umbelegter „Waffe vor“** ([Z. 56–57](https://github.com/kaaasi/bomb-redone/blob/71b665dab3022a4168f3cce75f5395d9412d4356/docs/arbeitspakete.md#L56-L57)). Liegt „vor“
   auf einer neuen Taste und steht „zurück“ auf Umschalt+Tab: Die Originaltaste Tab ist laut „ersetzt“ frei, Umschalt mit der
   neuen „vor“-Taste bedeutet „zurück“. Offen, ob Umschalt+Tab daneben weiter gilt und ob Tab dann für eine andere Aktion
   wählbar ist. Ein Halbsatz genügt. Beleg: Wortlaut; Code: `grep -n "k\[Scancode.Tab\]" src/BombRedone.Core/Turn/TurnSession.cs`.

## 3. Ausgeführte Prüfungen

| Prüfung | Ergebnis |
|---|---|
| `git rev-parse HEAD` / `git status --porcelain` | `71b665d` / leer |
| `git diff --stat 8e402a4 71b665d` | 1 Datei, `docs/arbeitspakete.md` |
| `git diff --stat 80b9233 71b665d` | 3 Dateien, alle unter `docs/` |
| Neue Sätze gegen Code (`TurnSession.cs`, `DesktopInput.cs`, `KeyHelpScreen.cs`, `PlayfieldTurnDriver.cs`, `GameFlow.cs`) | bis auf P2-1 (Rest) stimmig |
| Issues #466, #472, #478 (`gh api`) | offen |
| `tools/pruefen.sh` | entfällt, nur Doku |

`[APPROX]`: unverändert nur geplant. Nicht geprüft: Originaldaten, Verhalten von MonoGame `GamePad`.
