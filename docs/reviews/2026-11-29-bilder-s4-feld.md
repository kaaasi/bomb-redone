# Review PR #190 – Spur `bilder-s4-feld` (Erstreview)

Reviewer: Claude Opus 5.5, geplanter Lauf, neue Sitzung ohne Implementierungskontext. Geprüft: Head
`1e4de85b18184b76451147709c53f01c6c143fd8` (Base `4c1fde0`), `git rev-parse HEAD` = Head, `git status --porcelain` leer,
Originaldaten aus `kaaasi/bomb-referenz` (`git ls-remote` erfolgreich), SDK 10.0.402.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Die Rotation ist unabhängig nachgeprüft: Mein eigener Lauf von `feld_rotation.py hashes` (alle
16 Fälle) liefert Satz, Handler, `dac0`, Takt-SHA, Stellung und Zähler exakt wie die Tabellen in `PaletteRotationProbeTests`
(12 Spielfeldfälle) und `MenuScreenRotationProbeTests` (3 Menüfälle); `befunde` bestätigt die drei Codebereiche per Prüfsumme.
Alle drei Läufe von `tools/pruefen.sh` sind grün, jede gezielte Mutation (unten) macht mindestens einen Test rot. Die
Hintergründe `s4_15`–`s4_29` und der Rundenbeginn `s4_30`/`s4_31` sind mit den gefundenen Startwerten pixelgleich (Tests mit
Originaldaten grün). Dateigrenzen eingehalten, kein Konflikt mit `paket/bilder-s4-zug` (`88bf950`, `git merge-tree` sauber,
dort keine Verwendung von `RotationReversed`). Kein P0–P2.

## 2. Befunde

Keine P0–P2.

**P3-1 `PaletteRotation.Remove` (`0C79:03A7`) ist ungenutzt und ungetestet**
([PaletteRotation.cs#L112](https://github.com/kaaasi/bomb-redone/blob/1e4de85b18184b76451147709c53f01c6c143fd8/src/BombRedone.Core/Graphics/PaletteRotation.cs#L112)).
Beleg: `grep -rn "\.Remove()" --include=*.cs src tests | grep -i rotation` → kein Treffer. Harmlos (das Original ruft es nur
beim Programmende); entweder entfernen oder mit einem Test versehen, wenn `O2:3FF8` (Verlassen) nachgebildet wird.

**P3-2 Hinweis (kein Fehler) – Rundenbeginn mit None:** Im Original zeigt DAC 30..59 dann den Stand früherer Bildschirme
(feld.md §12, Menürampe), im Remake `MenuGraphics.DefaultColors`. Da None keine Pixel in 30..59 zeichnet, ist das im Bild
unsichtbar; nur relevant, falls später DAC-Vergleiche über das ganze Bild kommen.

**Erwartet offen – bestätigt:**
- Befund None: `s4_14` zeigt Sky (gleicher DAC 30..49 wie `s4_23`, anderes Gelände; Test
  `The_picture_taken_as_None_shows_Sky_with_another_terrain` grün), das Remake bleibt beim Code (`O8:0000(0)` zeichnet nichts).
- Takt der Rotation `[APPROX]` (R3-D4, #189): `TimerTick` = 1193182/65536 Hz, `RetraceTick` ≈ 70,09 Hz; aus den Bildpaaren
  folgen Schritt und Puffer, nicht Frequenz und Richtung (Abstände nicht notiert) – korrekt so dokumentiert.

**Zu den Prüfpunkten:**
1. `PaletteRotation` ist je Takt bitgleich zur Probe (siehe oben), einschließlich Rückwärtslauf `0195` (b1, b4, b6:
   Schritte 0, 29, 28, …), Stars 20 Einträge mit Takten (Speed + 1) · 3, `PV` wie `PT` (R3-D4 = A, DOSBox-Fall „ohne Bit 7“
   bewusst nicht nachgebildet). Richtung `0428`: Umkehr bleibt über Runden und Menü erhalten, `0244` hängt immer `00E3` ein
   (Tests `Installing_hangs_the_forward_handler_even_after_a_turn`, Menü nach dem Kampf). Die `PT`-Bildpaare `s4_08`–`s4_12`
   sind Fenster der Puffer (Menü Schritte 10/5/26, Spielfeld 12 Schritte Abstand).
2. `SeedSearch.GradientSeeds`: Random(64) = Bits 16..21 hängen nur von den unteren 22 Bits ab – nachvollzogen
   (`seed * 0x08088405 + 1` modulo 2^22 ist abgeschlossen). Sechs Verlaufshintergründe, Stars (`329B541F`) und beide
   Rundenbeginne pixelgleich im Feld (8, 28)–(312, 192); Sky nach Rückfall D in Form und Farbe.
3. Neue optionale Parameter (`MenuScreen(…, rotation)`, `PlayfieldScreen(…, rotation, paletteSpeed)`) brechen keine Aufrufer
   (`RenderCommand`, Tests ohne Rotation unverändert); `RotationReversed` → `TurnsRotation` vollständig ersetzt (nur noch in
   alten Reviews erwähnt). Desktop: eine `PaletteRotation` je Programmlauf, nach jeder Runde „aus“ (`O3:787B`), nach dem
   Kampf `ResumeRotation` (`[APPROX]` ohne neues Zeichnen des Menüs, markiert). Nur `PlayfieldRoundScreen.Update` treibt die
   Rotation während der Runde (kein doppelter Takt; `PlayfieldScreen.Update` läuft dort nicht).

## 3. Ausgeführte Prüfungen

```
git ls-remote https://github.com/kaaasi/bomb-referenz HEAD          → 02140c4… (Zugriff ok)
git fetch origin pull/190/head && git checkout → rev-parse = 1e4de85…, status leer
tools/claude/fetch-reference.sh; … bilder; tools/claude/setup-workspace.sh ~/referenz/original/gamedata
tools/pruefen.sh                                                      → Ergebnis: bestanden
python3 -I tools/reverse-engineering/feld_rotation.py befunde         → 3 × ok
python3 -I tools/reverse-engineering/feld_rotation.py hashes          → 16 Zeilen, alle Werte = Testtabellen
```

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2325 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2112 | 0 | 84 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2112 | 213 | 0 |

**Gegenproben** (temporärer Worktree, gemeinsam angewandt, Zuordnung über die Fälle eindeutig;
`dotnet test … --filter Rotation|PlayfieldBackgroundPicture|OptionsScreen`):

| Mutation | rot |
|---|---|
| Rückwärts: `Position = Span` → `0` ([#L183](https://github.com/kaaasi/bomb-redone/blob/1e4de85b18184b76451147709c53f01c6c143fd8/src/BombRedone.Core/Graphics/PaletteRotation.cs#L183)) | Probe b4, b6 (b1); Menü nach dem Kampf |
| Stars-Takte `(speed + 1) · 3` → `speed · 3` ([Backgrounds.cs#L109](https://github.com/kaaasi/bomb-redone/blob/1e4de85b18184b76451147709c53f01c6c143fd8/src/BombRedone.Core/Playfield/Backgrounds.cs#L109)) | Probe b1, b1-pt-1; `Stars_rotate_twenty_entries_every_third_tick` |
| `GradientSeeds` nur `high < 512` ([SeedSearch.cs#L74](https://github.com/kaaasi/bomb-redone/blob/1e4de85b18184b76451147709c53f01c6c143fd8/src/BombRedone.Core/Playfield/SeedSearch.cs#L74)) | Bildtest Rectangles (`9C663F32`) |
| `RefreshField` überschreibt das Rotationsfenster ([PlayfieldScreen.cs#L132](https://github.com/kaaasi/bomb-redone/blob/1e4de85b18184b76451147709c53f01c6c143fd8/src/BombRedone.UI/Screens/PlayfieldScreen.cs#L132)) | `Refreshing_the_field_keeps_the_rotated_colours`, Richtungstest |
| Cycle Delay ohne `_rotation.Set` ([MenuScreen.cs#L200](https://github.com/kaaasi/bomb-redone/blob/1e4de85b18184b76451147709c53f01c6c143fd8/src/BombRedone.UI/Screens/MenuScreen.cs#L200)) | `CycleDelayChangesTheRunningRotation` |

Ergebnis: Core 6 rot / 29, UI 6 rot / 72.

**Akzeptierte `[APPROX]`:** Frequenz `PT`/`PV` (Hardware-Takte, R3-D4 = A); `0428` ohne Einbau lässt die Rotation aus (Original
ruft einen nie gesicherten Vektor); `ResumeRotation` ohne neues Zeichnen des Menüs; Sky-Gelände nur Lage/Statistik (Rückfall D).

**Annahmen (nicht geprüft):** Korrektheit des Emulators `feld_machine.py` selbst (früher reviewt, hier nur genutzt); Desktop-Ablauf
nicht interaktiv gestartet (kein Fenster), nur Codelesen von `DesktopGame`.
