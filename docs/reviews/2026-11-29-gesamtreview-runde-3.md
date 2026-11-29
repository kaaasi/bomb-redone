# Gesamtreview Runde 3 · 29.11.2026

## 1. Merge-Empfehlung

**Nein für `773e3c3555deea318dcf53761dbb5faf0455a756`** (main, Base `aec025a`). Mit einer vom Spiel gelesenen Turmverzögerung über 100 ms bleibt ein menschlicher Zug dauerhaft stehen. Das betrifft Zielen und Feuern und blockiert die Partie. Bei der Standardverzögerung von 8 ms greift dieser Fehler nicht. Der zweite Befund betrifft einen einzelnen Zugangsweg zur Panzerinfo.

## 2. Befunde

**R3-G1 · P2 · Der Zug bleibt bei TurretSpeed > 100 stehen.** Der Desktop reicht den Wert aus Offset 31 der BOMB.CFG an den Zug weiter. Der Treiber begrenzt das angesparte Zeitbudget in jedem Frame auf 100 ms und wartet, bis es die vollständige Verzögerung erreicht. Bei TS=101 kann er die erste Eingabe nie abschließen. [PlayfieldTurnDriver.cs, Zeile 53](https://github.com/kaaasi/bomb-redone/blob/773e3c3555deea318dcf53761dbb5faf0455a756/src/BombRedone.UI/Screens/PlayfieldTurnDriver.cs#L53) · [DesktopGame.cs, Zeile 208](https://github.com/kaaasi/bomb-redone/blob/773e3c3555deea318dcf53761dbb5faf0455a756/src/BombRedone.Desktop/DesktopGame.cs#L208)

Originalprobe im Repo, mit `FONT` als Pfad zur Referenzschrift `dosbox-0.74-3-vga-8x8.bin`. Nur das TS-Wort in der synthetischen Startkonfiguration wird geändert.

```sh
python3 -I -c 'import sys; sys.path.insert(0,"tools/reverse-engineering"); import feld,zug; feld.DEFAULT_CFG[20]=(2,101); assert feld.default_cfg()[31:33]==bytes([101,0]); sys.exit(zug.main())' \
  --font "$FONT" run --seed 12345678 --shooter 1 --steps 'Right;Space'
```

Original: zweimal Delay 101, Winkel 75 → 74, Feuerkommando 5, Status `ok`. Gegenprobe in einer temporären Kopie des Heads mit dem vorhandenen Testtreiber:

```sh
f=tests/BombRedone.UI.Tests/Screens/PlayfieldTurnScreenTests.cs
sed -i '/var rig = new Rig(new TurnSettings(Delay: 16)/,+8{s/Delay: 16/Delay: 101/;s/rig.Run(10)/rig.Run(100)/;s/turned, 8, 11/turned, 14, 17/;}' "$f"
dotnet test tests/BombRedone.UI.Tests -c Release --filter FullyQualifiedName~The_delay_is_the_turret_speed_of_the_settings
```

Nach 100 Frames à 16 ms bei gehaltener Pfeiltaste: **0 Winkelschritte**, erwartet 14–17. Kontrollversuch in derselben Kopie: Nur den Zeitzuwachs je Frame auf 100 ms begrenzt und das angesparte Budget erhalten → derselbe Test grün.

**R3-G2 · P3 · Mausklick auf den Spielernamen öffnet die Panzerinfo nicht.** Das Original liest am Klickpunkt die Farbe des gezeichneten Namens. Im Remake zeichnet die UI den Namen, während die Trefferabfrage den separaten Core-Puffer liest. Der Klick auf den Panzer selbst bleibt verfügbar. [TurnSession.cs, Zeile 454](https://github.com/kaaasi/bomb-redone/blob/773e3c3555deea318dcf53761dbb5faf0455a756/src/BombRedone.Core/Turn/TurnSession.cs#L454) · [PlayfieldTurnView.cs, Zeile 69](https://github.com/kaaasi/bomb-redone/blob/773e3c3555deea318dcf53761dbb5faf0455a756/src/BombRedone.UI/Screens/PlayfieldTurnView.cs#L69)

```sh
python3 -I tools/reverse-engineering/zug.py --font "$FONT" run --seed 12345678 --shooter 1 --control 2 \
  --steps 'm:130,0,1;m:0,0,1;m:0,0,3' --polls
```

Original: Klick auf „Player 1“ bei (130,0) → Poll `info mouse`; nach Bestätigung wieder Eingabe. Zum Nachstellen im Remake diese Zeile in der temporären Kopie in das Array `All` von `PlayfieldTurnViewOriginalTests.cs` aufnehmen (Bildwerte aus den drei Original-Polls):

```csharp
new(40, "12345678", 2, 0, 0, 2, 1, 2, "-", "m:130,0,1;m:0,0,1;m:0,0,3", "-", "a19715ff542c1d8dc5002d1b d82a1eccc9e9d3ef7c599815 a19715ff542c1d8dc5002d1b", "a19715ff542c1d8dc5002d1b"),
```

`dotnet test tests/BombRedone.UI.Tests -c Release --filter FullyQualifiedName~Screen_at_every_poll_matches_the_probe` → 40 bestanden, nur der neue Fall rot. Das zweite Bild zeigt weiter das Spielfeld (`a19715ff…`).

**Testlücke.** Die bestehenden UI-Proben für Zugverzögerung und Panzerinfo blieben bei beiden Fehlern grün. Die beiden Gegenproben oben decken die Zeitgrenze und den Klick auf einen von der UI gezeichneten Namenspixel ab.

## 3. Ausgeführte Prüfungen

- Unabhängige Codex-Sitzung. `git rev-parse HEAD` ergab den oben genannten SHA, `git status --porcelain` vor und nach dem Schnelllauf leer. `dotnet --version` → 10.0.402. `tools/pruefen.sh --schnell` baute Release mit 0 Warnungen und 0 Fehlern. Prüfungen mit geändertem Test oder Code liefen in einem zweiten Worktree.
- Originaldaten: `sha256sum -c --quiet SHA256SUMS` im Originalordner erfolgreich. Referenzschrift, vier TWS, Beispiel-CFG und 54 von den Tests verwendete DOSBox-Bilder über den GitHub-Connector bezogen und per Git-Blob-SHA geprüft. Im Auftrag waren keine früheren Gegenbeispiele zum Wiederholen angegeben.

| Lauf am geprüften Head | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2361 | 0 | 0 |

- **Tod, Blitz, Rundenende (#170).** Reihenfolge von Schadensverarbeitung, Todesschleife, Blitz und Siegerprüfung in `RoundPlay` verfolgt. `tod.py --font "$FONT" runden --only 16` am Original lieferte drei Blitze vor dem Spielerwechsel. Der erste trat in Durchlauf 41 auf (RandSeed `18384E11`). Nach vier vorgegebenen Zügen endete die Probe mit `exhausted` und Exit 2. Der Schnelllauf prüfte separat alle sieben Todesbilder und das Ende ohne Überlebenden.
- **Waffen, Eingaben und Bilder (#147, #148, #191).** Schussauswahl für Ballistik, Laser und MIRV sowie Übergabe von Lenkung, Ziel, Bestand und Abwehr an den Schuss verfolgt. Im Lauf mit Originaldaten bestanden die Proben für Flugweg, Schaden und Bestand sowie die Bildvergleiche der Wände, Kopfzeile und Panzerinfo aus Sitzung 4.
- **Wertung und Einkauf (#149).** Rückgabe der Bestände und Punkte vor Bonus und Sortierung sowie Einkaufsberechtigung aus Punkten minus Ausgaben verfolgt. `folge.py --font "$FONT" cases --only 26` ergab am Original bei sieben Spielern und drei Mitgliedern des Siegerteams je 2333 Punkte. Das tote Mitglied kam von 30 auf 2363 Punkte und blieb bei zwei Siegen. Das stimmt mit dem getesteten Datensatz überein.
- **R3-D1 bis D3.** Mensch gegen Mensch war Prüfgegenstand. Originalstände aus Sitzung 3 liefen im Leser- und Satzreihenfolgetest. Computergegner, Speichern und Laden im Spiel sowie Stände Nr. 2–8 bleiben für Runde 4. R3-D2 stützt den Ablaufvergleich auf die Originalprobe. R3-D3 deckt mit den beiden Bildspuren die verfügbaren Punkte 1–5 ab.
- **Akzeptierte [APPROX], #190 / R3-D4.** `python3 tools/reverse-engineering/feld_rotation.py befunde` bestätigte alle drei Codebereiche. Die PT-Bildvergleiche bestanden. Schritt und Richtung folgen dem Handler. Der Takt folgt bei PT dem BIOS-Standard (18,2 Hz), bei PV dem angenommenen VGA-Rücklauf (rund 70 Hz). Für PV fehlt der bewegte DOSBox-Bildbeleg. Weitere bekannte Näherungen sind 15 ms je Flugtick und die ausstehende Soundausgabe.
- **Erwartet offen bestätigt.** #203 (P3), #102 (Hinweis), #183 (offener Entwurfs-PR außerhalb der Runde). Für DOSBox-Sitzung 5 bleiben Punkte 6–13 mit Bildvergleich in Runde 4, ein echtes None-Bild (`s4_14` zeigt Sky) und Wand NO links bei Wind < 0.
- **Prüfgrenze.** Keine manuell durchgespielte Fensterpartie oder Messung auf VGA-Hardware. Die Aussagen zu diesen Übergängen beruhen auf den genannten Core-/UI-Läufen, Originalproben und vorhandenen Aufnahmen.
