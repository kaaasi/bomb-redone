# Erstreview: P3 aus Runde 9, Tastendrücke im Zug, MIRV-Dialog, Zielwahl und F1-Hilfe (#498)

- **PR:** #498 · **Base:** `6352ea40a4cca054693722e8bd9b55a34bf23287` · **Head:** `274dc183887f43f4148b2aa097d7f94c8cc393c4`
- **Reviewer:** Claude Code (konfiguriert: Opus 5.6), eigene Sitzung ohne Implementierungskontext, 29.12.2026
- **Stand:** `git rev-parse HEAD` = Head, `git status --porcelain` leer, SDK 10.0.402, Linux, Referenz-Repo `5dd8fdd`

## 1. Merge-Empfehlung: **ja**

Gilt genau für `274dc183887f43f4148b2aa097d7f94c8cc393c4`. P3-1 bis P3-4 und R9-D13 sind behoben, die drei Mutationen aus P3-2 werden rot. Ohne gleichzeitige
oder vor einem Dialog wartende Drücke ist der Head in allen Proben bitgleich zur Base. Offen sind zwei Befunde P3, kein P0 bis P2.

## 2. Befunde

### P3-1: Tastatur: Ein Pfeil, der mit dem Schuss gedrückt und gehalten wird, wechselt auch die Zeile im MIRV-Dialog

[`PlayfieldTurnDriver.cs`, `DropPresses`](https://github.com/kaaasi/bomb-redone/blob/274dc183887f43f4148b2aa097d7f94c8cc393c4/src/BombRedone.UI/Screens/PlayfieldTurnDriver.cs#L392-L396):
Beim Öffnen gesperrt werden nur Tasten, deren Druck noch keine Abfrage hatte. Der Pfeil hatte seine schon im Zug. Er zählt deshalb zweimal: einmal für die Kraft und einmal im Dialog.

- **Probe:** MIRV gewählt, 60 Hz, mit Ton, ↓ und Leertaste zusammen in Bild 10, Leertaste 2 Bilder lang.

  | ↓ gehalten | TS 8 | TS 101 |
  |---|---|---|
  | 3 oder 8 Bilder | Kraft 499, Dialog auf Zeile 1 | Kraft 499, Zeile 0 |
  | 60 Bilder | Kraft 499, Zeile 1 | Kraft 499, Zeile 1 |

  Mit dem Gamepad bleibt es in allen sechs Fällen bei Zeile 0, weil dort beim Öffnen jeder gehaltene Knopf gesperrt wird (`_padHeldBack`). Die Zielwahl ist nicht betroffen.
- **Wirkung gering:** Der Dialog wird nicht bestätigt, und der Spieler sieht die rote Zeile. Eine gehaltene Taste wirkt in der Originalroutine auch (`MirvKeys` liest die Tastentabelle).
  Auf der Base fiel der Schuss hier gar nicht (P3-1 aus #496), der Fall ist also neu erreichbar.
- **Vorschlag:** beim Öffnen alle gehaltenen Tasten sperren wie beim Gamepad, oder die Grenze in `zug.md` §9 nennen.

### P3-2: Testlücke: Zielwahl ab dem zweiten Zug

[`PlayfieldTurnDriver.cs`, `Start`](https://github.com/kaaasi/bomb-redone/blob/274dc183887f43f4148b2aa097d7f94c8cc393c4/src/BombRedone.UI/Screens/PlayfieldTurnDriver.cs#L103-L104):
Derselbe Treiber spielt alle Züge. Alle neuen Tests spielen nur einen Zug mit Zielwahl.

- **Mutation** `_targetOpened = false;` in `Start` entfernt: alle 205 Tests aus `PlayfieldTurnTempoTests`, `PadTurnTests` und `KeyHelp*` bleiben grün.
- **Folge:** eigene Probe mit drei Zügen nacheinander (TS 101 mit Ton, zweiter Druck 4 Bilder nach dem ersten). Mit der Mutation: „Keyboard, turn 2: the second press has chosen the target“.
  Der Head ist richtig: alle drei Züge mit Tastatur, Gamepad und Maus grün. Base: schon im ersten Zug rot.
- Ebenso grün bleibt der Test ohne `_mouseHeldBack = MouseButtons.None;` in `Start` (Folge nicht einzeln gemessen).
- **Vorschlag:** einen Test mit zwei Zügen und Lenkung ergänzen.

### Geprüft, kein Befund

- Drückt ein Gamepad-Spieler im selben Bild einen Pfeil und einen Waffenknopf, kommt der Pfeil zuerst (Tastatur: Waffe zuerst). Jeder Druck zählt einmal, das Ergebnis ist gleich.
- Geht zugleich mit einem Pfeil eine Taste ohne Bedeutung (z. B. G) herunter, braucht sie jetzt eine eigene Abfrage. Der gehaltene Pfeil setzt dafür eine Abfrage aus. Das verschiebt
  Bild und Ton um eine Abfrage und fällt unter „gleichzeitige Drücke“.
- `zug.md` §9, R9-D11, R9-D13, `tastenhilfe.md` §3.3 und `spielen.md` beschreiben das gemessene Verhalten richtig, bis auf den Fall in P3-1.

**Erwartet offen, bestätigt:** Windows, echtes Gamepad und echte Maus sind nicht geprüft. #500 ist offen und gehört nicht zu diesem PR (der Diff ändert nichts am Desktop-Projekt).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, `bilder` und `ton` geladen, Commit `274dc183887f43f4148b2aa097d7f94c8cc393c4`): **bestanden**. CI auf dem Head: Build grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 4387 | 0 | 1 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3731 | 0 | 325 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3731 | 656 | 1 |

Der übersprungene Test ist laut PR der in `UserDataTests`, der einen Nutzer ohne Administratorrechte braucht (auch hier lief alles als root).

Die eigenen Proben sind nicht eingecheckt. Sie laufen in Kopien von Base und Head, die Tastatur geht dabei durch `DesktopInput` und `HeldKeyTable` mit `KeyBindings`.

**Gegenbeispiele aus #496 und #498**

| Befund | Probe | Base | Head |
|---|---|---:|---:|
| P3-1 | je 1500 Ketten aus bis zu 8 Drücken, oft im selben Bild (TS 20–200; 60, 144, 240 Hz): Tastatur / geänderte Tasten / Gamepad falsch | 453 / 470 / 535 | 0 / 0 / 0 |
| P3-3, R9-D13 | beliebige Drücke zwischen Schuss und Dialog, siehe (2) | 8655 von 27 000 falsch | 0 |
| P3-3 | I gehalten, dreimal Leertaste (TS 8, 20, 101): `Impatient_presses…` | – | grün, ohne das Verwerfen rot |
| R9-D13 | TS 101 mit Ton, zweiter Druck 4 Bilder nach dem ersten | Ziel bestätigt | Zielwahl offen |
| P3-4 | „Control List“ auf A, F1 in der Zielwahl | – | „Select Target: A“, kein „Help: A“, kein „Fire“; Bild angesehen |

**P3-2 und weitere Mutationen** (19 auf dem Head, dieselben 205 Tests)

- Rot wie verlangt: `now` statt `now & ~p.Buttons` (1 Test), ohne `Scancode.I` (4), ohne `Scancode.H` (4).
- Rot: Pfeile ohne eigene Abfrage (8), Pfeil verdeckt den Schuss (6), MIRV-Dialog ohne Verwerfen (9), ohne Warten auf die Maus (1), ohne Sperre gehaltener Tasten (4), mit `SingleKeys` (1);
  Zielwahl ohne Verwerfen (3), getippte Tasten bleiben (11), gehaltene Maustaste zählt (4), Maus im Bild des Öffnens zählt (2); Hilfe: Seite 2 wie Seite 1 (1), „Help“ immer (2), ohne Dialog (2).
- Maustaste wird nie wieder frei: Der Testlauf endet nicht (nach über 8 Minuten abgebrochen), fällt also nur als Hänger auf.
- Grün geblieben: die beiden aus P3-2 dieses Berichts.

**(1) Bitgleich zur Base**

- 12 000 Zufallszüge (Tastatur, geänderte Tasten, Gamepad, Maus; je 1500 mit getrennten und mit überlappenden Drücken; TS 0–200; 60, 144, 240 Hz; auch lange gehalten, Alt, Umschalt,
  Panzerdaten). Zielwahl in rund 7100, MIRV-Dialog in rund 4900 Zügen. Bildschirm, Palette, Panzerwerte, Zahl der Befehle in jedem Bild sowie Ziel und MIRV-Wahl gleich: 0 Abweichungen.
- 42 Programmläufe mit Originaldaten (neue Partie und sechs Spielstände, je sechs Startwerte, zusammen 319 080 Bilder), dazu eine Partie nur mit dem Gamepad in zwei Läufen: Bild, Ton und
  `RandSeed` jedes Bilds gleich. Die 42 Aufzeichnungsdateien sind Byte für Byte gleich, und alle 42 der Base laufen auf dem Head ohne Abweichung (beide mit gleicher Versionsangabe gebaut).

**(2) R9-D11 und R9-D13** (18 Kombinationen aus Eingabeart, Belegung und Dialogen, je 1500 Züge)

- Beliebige Tasten, Knöpfe und Klicks vom Schuss bis zum Öffnen, teils darüber hinaus gehalten. Belegungen: Schuss auf K, auf → und auf RT. Dialoge: Zielwahl, MIRV, beide nacheinander.
- Head: 0 von 27 000 falsch. Kein Dialog wird bestätigt oder verstellt, danach zählt jeder Druck genau einmal, auch im ersten Bild nach dem Öffnen. Jeder Zug lässt sich beenden.

**(3) F1**

- Normaler Zug und Tastatur unverändert: 307 Tafeln (alle Steuerarten, zwei geänderte Tastaturen, 300 zufällige Gamepad-Belegungen) pixelgleich zur Base.
- Die Zeilen der drei Dialogtafeln decken sich mit `FromPad` und mit dem, was die Knöpfe in `PadTurnTests` bewirken; B steht nur auf Seite 2. Ohne Gamepad erscheinen die Tasten.

**Fundstellen** in `BOMB.OVR` disassembliert: `O9:0935`/`O9:093D` (0x1EB52, 0x1EB5A) rufen vor der Zielwahl `UC48:02AB` und `UC48:0269` auf (Tastaturpuffer), `O7:0E97` (0x1B82D) wartet nur aufs
Loslassen beider Maustasten. Beides trägt die Begründung von A195. Zählung der Marker (80 Dateien, 170 Zeilen) und erzeugte Restliste stimmen.

**Akzeptierte `[APPROX]`:** A193 (Hilfe in den Dialogen, Remake-Erweiterung, #496), A194 (R9-D11 = A, Grenze in P3-1), A195 (R9-D13 = A), A167 mit den Ergänzungen aus #496.

**Annahmen:** Das Fenster meldet eine Taste einmal je Druck (`DesktopInput.Read`, so gelesen). Verhalten von SDL, Gamepad und Maus am Gerät nicht geprüft.
