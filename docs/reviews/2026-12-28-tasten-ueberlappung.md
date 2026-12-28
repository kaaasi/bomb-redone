# Erstreview Fixlauf tasten-ueberlappung (PR #494)

- **PR:** #494 · **Base:** `6f30e9bae3deef1fd7f5547b45afe685cbe89144` · **Head:** `87979c5bf0962b359c40b30b63f3e05215939559`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · Bomb R9 tasten-ueberlappung – Erstreview · 28.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; Proben und Mutationen in getrennten Arbeitsbäumen

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. #493 ist behoben: I, H, V, Tab, Umschalt+Tab und Bild auf/ab zählen in allen Proben je einmal und in der Reihenfolge
der Drücke, mit Tastatur, geänderten Tasten und Gamepad. Bei der Maus zählt jeder einzelne Klick einmal. Ohne überlappende Drücke ist alles bitgleich
zur Base, bis auf Fälle, die auf der Base falsch waren. Offen bleiben drei P3, keiner davon verhindert den Merge.

## 2. Befunde

### P3-1: Pfeil und Feuertaste (oder zwei Pfeile) im selben Bild: ein Druck geht verloren

[`PlayfieldTurnDriver.cs`, `SingleKeys` und `NotePress`](https://github.com/kaaasi/bomb-redone/blob/87979c5bf0962b359c40b30b63f3e05215939559/src/BombRedone.UI/Screens/PlayfieldTurnDriver.cs#L22):
Pfeile, Leertaste und Enter bekommen im selben Bild gemeinsam eine Abfrage, und die Routine behält nur den letzten Befehl. Sind beide Tasten bei der
nächsten Abfrage schon oben, fehlt ein Druck. Beispiel (TS 101 mit Ton, 60 Hz): Bild ab in Bild 0, Links und Leertaste zusammen in Bild 3. Ergebnis:
Kraft und Winkel ändern sich, der Schuss fällt nicht. Links und Rechts zusammen: nur Rechts zählt.

- Mit Pfeilen in den Ketten sind auf dem Head 115 von 6000 (Tastatur) und 98 von 6000 (Gamepad) falsch, auf der Base 4778 und 4933. Alle 213
  enthalten genau diesen Fall.
- Eine Kette war auf der Base zufällig richtig und ist jetzt falsch (Gamepad, TS 20 mit Ton, 240 Hz, Bilder): Rechts 1, V 3–10, Links 3,
  Schuss 3–13. Der Schuss fehlt.
- Vorbestand und selten, weil beide Tasten im selben Bild heruntergehen müssen. #493 nennt Pfeile und Feuern nicht als betroffen; `zug.md` §9 sagt aber
  „Jeder Druck zählt genau einmal“. Vorschlag: auch diesen Tasten je eine Abfrage geben oder die Grenze in `zug.md` §9 ergänzen.

### P3-2: Zwei Stellen des Fixes sind nicht durch Tests gesichert

Beide Mutationen lassen alle 72 Tests von `PlayfieldTurnTempoTests` grün, ändern aber das Verhalten (je 1500 Ketten der eigenen Proben):

| Mutation in `PlayfieldTurnDriver.cs` | Folge |
|---|---|
| `Poll`: `now & ~p.Buttons` durch `now` ersetzt | Maus ohne Überlappung, dazu Tasten der Tastatur: 195 falsch statt 0 |
| `SingleKeys` ohne `Scancode.I` | überlappende Drücke: Tastatur 10, geänderte Tasten 20, Umschalt+Tab 12, Gamepad 9 falsch statt 0 |

`SingleKeys` ohne `Scancode.H` bleibt ebenfalls grün (Folge nicht einzeln gemessen). Vorschlag: im nächsten P3-Lauf die Kette „Maus mit
Tasten der Tastatur“ und Ketten mit I und H im selben Bild wie ein Pfeil oder die Feuertaste ergänzen.

### P3-3: Ungeduldiges Feuern während des Wartens bestätigt den MIRV-Dialog mit (Hinweis zu Zweifelsfall 1 der Übergabe)

Waffe MIRV, I in Bild 1–20 gehalten, dazu dreimal kurz die Leertaste (Bilder 5–6, 10–11, 14–15), mit Ton, 60 Hz, TS 8, 20 und 101: Auf dem Head
fällt der Schuss mit Muster 0 und Zündung 0, ohne dass der Spieler im Dialog etwas wählt. Auf der Base geschieht nichts. Das folgt aus dem Wortlaut von
R9-D10 = A: Der erste Druck feuert, die beiden anderen bestätigen die zwei Seiten. Die Übergabe nennt nur den Schuss, nicht den Dialog. Die Leitstelle
sollte das mit Zweifelsfall 1 vorlegen (z. B. noch offene Drücke beim Öffnen des Dialogs verwerfen).

### Geprüft, kein Befund

- Eine bei der Abfrage noch gehaltene Bild- oder Pfeiltaste verdeckt weiter einen kürzeren Druck (z. B. TS 101, Bild auf 2–9, H 3–5: je nach Lage fehlt H).
  Das ist auf der Base und im Original so und steht in `zug.md` §9.
- Die Zweifelsfälle 2 und 3 der Übergabe sind richtig beschrieben. Zu 2: In den eigenen Ketten mit überlappenden Klicks fällt der Schuss in 552
  statt 339 von 6000 Ketten.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, `bilder` und `ton` geladen, Commit `87979c5bf0962b359c40b30b63f3e05215939559`): **bestanden**. CI auf dem Head: Build grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 4345 | 0 | 1 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3689 | 0 | 325 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3689 | 656 | 1 |

Übersprungen ist laut PR der Test in `UserDataTests`, der einen Nutzer ohne Administratorrechte braucht (auch hier lief alles als root).

**Gegenbeispiele** (je 40 Startlagen, Befehle der `TurnSession`)

| Ablauf | Base | Head |
|---|---|---|
| #493: I 1, I 4, I und Tab 5, Tab bis 12 (TS 20, 240 Hz, mit und ohne Ton) | I, I, I | I, I, Tab |
| I 1–2, I ab 3 oder 4 bis 5, Tab 4–12 (TS 20, 240 Hz), als ein und als zwei Drücke von I | Tab bzw. I, I oder I, Tab | I, Tab bzw. I, I, Tab |
| H 2 bis 3…6, Bild auf 3 (TS 101 mit Ton, 60 Hz) | H oder H, H | H, Bild auf |

**(1) Zufallsketten** (eigener Generator, je 6000 Ketten aus 2 bis 8 Drücken, TS 3 bis 200, 60/144/240 Hz, mit und ohne Ton, auch lange gehaltene Tasten
und Feuern am Ende; verglichen wird die ganze Befehlsfolge; Drücke im selben Bild in beliebiger Reihenfolge; Bild auf/ab und Pfeile ein Bild lang)

| Eingabe | ohne Überlappung: Base / Head falsch | mit Überlappung: Base / Head falsch |
|---|---:|---:|
| Tastatur: I, H, V, Tab, Bild auf, Bild ab, Leertaste | 0 / 0 | 4987 / 0 |
| dazu „Previous Weapon“ auf eigener Taste | 0 / 0 | 5076 / 0 |
| Tastatur, dazu Umschalt unabhängig gedrückt | 1584 / 0 | 5140 / 0 |
| Gamepad | 157 / 0 | 5143 / 0 |
| Tastatur bzw. Gamepad, dazu Pfeile (P3-1) | 0 / 0 bzw. 132 / 0 | 4778 / 115 bzw. 4933 / 98 |
| Maus, zur Hälfte mit Tasten der Tastatur | 664 / 0 | 201 / 0 von 5072 |

Maus mit Überlappung: Als richtig gilt wie im PR der Schuss oder nichts für die zweite Taste; dasselbe für einen Wechsel von einer Taste zur anderen
ohne Pause. Nicht gewertet sind 928 Ketten, in denen der Zeiger mit gehaltener Taste vom Kraftfeld wegwandert. Neu falsch gegenüber der Base
ist über alle Zeilen nur die eine Kette aus P3-1.

**(2) Gehaltene Tasten, Wiederholung, MIRV-Dialog, Hänger**

- Je 6000 Züge mit Tastatur, Gamepad und Maus, bis 1500 Bilder, mit Pausen zwischen den Drücken: gehaltene Tasten bis 90 Bilder, Alt und Umschalt dauernd
  gehalten, Panzerdaten, Cheat, Zielwahl und MIRV-Dialog. Winkel, Kraft, Richtung, Waffe, Lenkung, Ziel, Zahl der Abfragen und MIRV-Wahl
  sind nach jedem Bild gleich wie auf der Base (0 von 18 000 abweichend).
- Je 3000 Züge mit beliebig gemischten Tasten, Knöpfen und Klicks: Jeder Zug lässt sich danach beenden, keine Ausnahme.

**(3) Ganze Partien und Aufzeichnungen ohne überlappende Drücke**

- 56 Programmläufe mit Originaldaten (neue Partie und sechs Spielstände, je acht Startwerte, bis 12 000 Bilder; Tastatur, Maus, Computer): Bild, Ton und
  `RandSeed` jedes Bilds gleich, auch die Aufzeichnungsdateien sind Byte für Byte gleich.
- Alle 56 Aufzeichnungen der Base laufen auf dem Head ohne Abweichung bis zum Ende (für die Probe beide mit gleicher Versionsangabe gebaut).

**Mutationen:** Mit dem Treiber der Base sind 14 Fälle rot, wie im PR angegeben. Von 14 einzelnen Mutationen werden acht rot. Von den sechs grünen
stehen drei in P3-2; die übrigen drei (`HeldBefore` in `Poll`, `down[Tab] = false`, `if (alone)`) ändern in den eigenen Ketten nichts.

**Akzeptierte `[APPROX]`:** A167, um überlappende Drücke erweitert (R9-D10 = A); keine neuen Marker. **Annahmen:** nur unter Linux und ohne echte
Eingabegeräte geprüft; die Proben sind nicht eingecheckt.
