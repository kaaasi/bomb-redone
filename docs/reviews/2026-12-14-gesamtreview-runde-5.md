# Gesamtreview Runde 5

Bomb R5 Gesamtreview · ChatGPT (Codex), unabhängige Sitzung · 14.12.2026

Geprüft wurde `main` ohne einzelnen Prüf-PR. Base `7039ba9a8a3f864b37c16f8faf226b1ff2dc9336`, Head `e0adeaef02d8b61c0dd7ea37ba0d13020763a03c`.

## 1. Merge-Empfehlung

**Ja für `e0adeaef02d8b61c0dd7ea37ba0d13020763a03c`.** In den untersuchten Übergängen wurde kein Produktfehler nachgewiesen.
Die Originalproben stützen die Tonbefehle und die Korrektur der Fernaufrufe. Der Prüflauf mit Originaldaten deckt die ausgewählten
Bild- und Tonvergleiche ab. Die beiden P3-Befunde betreffen die Testabdeckung und die Einrichtung der Referenzdaten.

## 2. Befunde

- **P3 · Testlücke: Desktop-Weitergabe von Flying.** Im separaten Worktree `FlySound: options.FlySound` in
  `GameFlow.Flow` durch `FlySound: false` ersetzt. Der Prüflauf aus §3 blieb bei 3103 bestanden, 0 fehlgeschlagen,
  0 übersprungen. Diese Änderung würde den Flugton im Desktop trotz aktivierter Option unterdrücken, auch nach Laden
  eines Spielstands. Die Core- und WAV-Tests decken den Flugton ab. Der Desktop-Test speist einen Tonausgang ein,
  prüft aber diesen Übergang aus Menü bzw. Spielstand bis zu den ausgegebenen Befehlen nicht.
  [GameFlow.cs](https://github.com/kaaasi/bomb-redone/blob/e0adeaef02d8b61c0dd7ea37ba0d13020763a03c/src/BombRedone.Desktop/GameFlow.cs#L264-L272)
  · [FlowRun.cs](https://github.com/kaaasi/bomb-redone/blob/e0adeaef02d8b61c0dd7ea37ba0d13020763a03c/tests/BombRedone.Desktop.Tests/FlowRun.cs#L18-L29)
- **P3 · Testinfrastruktur: WAV-Suchpfad weicht vom dokumentierten Pfad ab.** Bei einem externen Referenz-Checkout mit
  korrekt aufgelöstem `gamedata`-Symlink und gesetztem `REFERENZ` liefert `env -u BOMB_TON bash tools/pruefen.sh --schnell`
  11 Fehler in `PlayfieldSoundS7SessionTests` (3092 bestanden), wenn die Aufnahmen außerhalb von `~/referenz` liegen.
  Mit explizitem `BOMB_TON` auf denselben Referenzbestand besteht der Lauf. Die Suchroutine berücksichtigt nur diesen
  Parameter und den Pfad im Home-Verzeichnis. Ihr Kommentar nennt zusätzlich den zum aufgelösten `gamedata` gehörenden Pfad.
  [SoundS7Recording.cs](https://github.com/kaaasi/bomb-redone/blob/e0adeaef02d8b61c0dd7ea37ba0d13020763a03c/tests/BombRedone.UI.Tests/Screens/SoundS7Recording.cs#L43-L58)

## 3. Ausgeführte Prüfungen

`git rev-parse HEAD` = `e0adeaef02d8b61c0dd7ea37ba0d13020763a03c`, `git status --porcelain` leer, SDK 10.0.402.
Referenz-Checkout `kaaasi/bomb-referenz` auf `1b58469`, `sha256sum -c SHA256SUMS` in `original/` vollständig grün.
`gamedata` zeigte auf `$REFERENZ/original/gamedata`. Prüflauf `BOMB_TON="$REFERENZ/ton/runde-1" bash tools/pruefen.sh --schnell`,
mit exportiertem `REFERENZ`. Release-Build mit Warnungen als Fehler bestanden.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3103 | 0 | 0 |

- **R5-D1/D2, Ton und Zufall:** `python3 -I tools/reverse-engineering/ton.py befunde` mit `ndisasm` bestätigt 10/10,
  darunter Effect für alle 108 Aufrufe und zusätzlich Flying an zwei Aufrufstellen. `ton.py --font "$REFERENZ/schriften/dosbox-0.74-3-vga-8x8.bin" --out <tmp> folgen --only 0 1 4 18 25 26 27 30 33 34 47`
  gegen `SoundProbeData.cs`: Befehlszahl, SHA-256 der Befehlsfolge und End-`RandSeed` übereinstimmend.
  Flying ändert für Lead Ball (0/18) und MIRV (26/27) die Tonfolge bei gleichem End-`RandSeed`.
  Effect steuert bereits im Original auch Zufallsaufrufe, sichtbar bei Baby Missile (1/34: `78E86653`/`DD9548FA`).
  Die Ausgabe selbst zieht keinen Zufall. Die WAV-Gegenprobe lief im Schnelllauf mit den zehn Aufnahmen aus Block A.
- **Ausgabe:** Projektreferenzen geprüft. Desktop verweist auf Audio, Audio auf Core, Core und UI verweisen auf kein Audio.
  Die Desktop-Ausgabe mit MonoGame 3.8.6 und OpenAL-WAV-Treiber separat angesprochen. Nach leerem Start `Sound(440), Delay(220), NoSound`,
  bis zum Leerlauf gepumpt, dann dieselbe Folge mit 880 Hz. Im WAV erschienen beide Abschnitte mit 44 bzw. 88 steigenden Nulldurchgängen
  je vollem 100-ms-Fenster. Der Prüflauf umfasst außerdem die PCM-Tests von `SpeakerSynth`.
- **#328, Desktop-Ablauf:** Verschobenen Block aus `git show 2726c61^1:src/BombRedone.Desktop/DesktopGame.cs` mit
  `GameFlow.cs` verglichen. Nach Auflösen der ausgelagerten Abhängigkeiten, des Instanzzustands und der unverändert statischen
  Hilfsmethoden bleibt ein Kommentarunterschied. Die Desktop-Aufrufer reichen die bisherigen Umgebungswerte weiter.
  `GameFlowTests` liefen mit temporärem Spielstandordner für Speichern, Beenden, Laden und Fortsetzen, Ladefehler sowie F10/Esc.
- **R5-D3/D4, #310/#321:** Original-TWS für die Vorläufe B–E über `S7Saves` und unabhängige Feldsaaten aus den Sternen im
  Vergleichsaufbau geprüft. Die Wiederholungen mit Originalbildern und -videos decken Schild, Lenkung, Maus und Blitz ab.
  Im Block E stimmen die Endfelder der fünf Videos in Reihenfolge, die Wertung und die Bolzenpfade beider Blitze (3 und 1).
  Die Auswahl des Lead Ball ist an der Originalpalette und dem passenden Folgeverlauf nachvollziehbar.
  [Bildvergleich §5](../analyse/bildvergleich-s7.md#5-block-e--blitz-s7_110s7_119)
- **#327, Fernaufrufe:** `python3 -I tools/reverse-engineering/bombre.py befunde` 40/40. Über alle `Game.code_blocks()` die alte
  Suche aus `01826dc`, `far_calls` am Head und die Befehlsgrenzen von `ndisasm -b16` verglichen.
  Sound 105→108, Random 140→141, 11DC 238→248. Das Listing bestätigt die neuen Summen und alle 14 zusätzlichen Fundstellen.
- **Abdeckung:** `python3 tools/reverse-engineering/abdeckung_grafik.py gamedata --textprobe docs/analyse/abdeckung-grafik docs/analyse/restliste-v1*`
  fand in fünf Dateien bei 7652 Läufen und 352 Pascal-Texten ab acht Zeichen null unbegründete Treffer.
  `python3 .github/scripts/originalschutz_pruefen.py .` grün. Karte auf dem dokumentierten Quellstand `f1b025a` mit
  `abdeckung_grafik.py <gamedata> --out <tmp> --stand f1b025a` erzeugt: HTML und CSV bytegleich, 514 Funktionen/Blöcke und 204.655 Byte.
  Neuaufbau am Review-Head hat dieselben Farb- und Bytesummen. Im CSV entfallen drei Fundstellen aus der archivierten Paketübersicht.

**Erwartet offen, bestätigt:** [#312](https://github.com/kaaasi/bomb-redone/issues/312) Spiel 3 und zufällige Tonanteile,
[#318 Nr. 2](https://github.com/kaaasi/bomb-redone/issues/318) Vorlauf- und Optionsbilder und [#331](https://github.com/kaaasi/bomb-redone/issues/331)
Rundung in `ton.md` §10.1 und Test des Rundenabschlusses bei Boss-Taste. Die Übernahmen nach Runde 6 sind im Archiv dokumentiert.
[Runde 5](../archiv/runde-5.md)

**Akzeptierte `[APPROX]`:** Rechteckwelle als Klangmodell, Dauer aus Delay und Ausgabe mit eigenem zeitlichem Ablauf.
[Ton §§6–9](../analyse/ton.md#6-synthese-teil-3)

**Prüfgrenzen:** Keine manuelle Prüfung mit physischem Audiogerät oder Live-DOSBox. Keine vollständige Rückführung aller
Bildzustände, Tonfolgen und Marker. Die Videovergleiche arbeiten mit den archivierten Abläufen und den im Test rekonstruierten Eingaben.
