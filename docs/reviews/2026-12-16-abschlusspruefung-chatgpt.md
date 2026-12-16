# Bomb R6 Abschlussprüfung – ChatGPT

## 1. Merge-Empfehlung und Freigabe

**Nein** für `ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe` (main, kein Prüf-PR).
Die Spielzahl aus dem Menü geht beim Start verloren. Damit ist das Abnahmespiel über den Desktop mit
Standardkonfiguration nicht wie aufgenommen spielbar. Auch Laden, Boss-Sicherung und Ton haben reproduzierbare Fehler.
Gesamte Fassung geprüft, Vergleichsbasis Runde 5 `b16b90b5228167c0068c1720a895aad2a1c183dd`.
Unabhängige Sitzung ohne Implementierungsbeteiligung. Kein P0 nachgewiesen.

## 2. Befunde

**C1 · P1 · Die Partie ignoriert „Games“.** [GameFlow.cs:204–234](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/src/BombRedone.Desktop/GameFlow.cs#L204-L234)
liest beim Neustart einer Partie `cfg.GamesToPlay` statt `menu.Games`. Wertung, Einkauf und Schluss richten sich
nach diesem Wert. Probe MenuGames unten erreicht im Menü 3, in der ersten Runde steht im Spielstand **10**.
Im Original ändert Links direkt DS:E8A6 (O2:25C3), der Vergleich vor dem Einkauf liest dieselbe Variable (O3:79A8).
**Testlücke** zwischen `MenuScreensS9Tests` und [S9Battle.cs:33](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/tests/BombRedone.UI.Tests/Screens/S9Battle.cs#L33).
Der Treiber setzt 3 fest. `GameFlowEndS9Tests` lädt erst s9-2. Einen durchgehenden Start mit geänderter Zahl absichern.

**C2 · P2 · F10/Esc verliert zusätzliche Spiele.** [GameFlow.cs:369](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/src/BombRedone.Desktop/GameFlow.cs#L369)
aktualisiert nur Game. [BattleSequence.cs:148–152](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/src/BombRedone.Core/Battle/BattleSequence.cs#L148-L152)
erhöht Games, das Speicherabbild folgt erst bei Wertung oder regulärem Speicherdialog. AddBoss ergibt **10 statt 12**.
Die Verlängerung geht beim Laden verloren. ST9 addiert sofort auf DS:E8A6, SP13 sichert den aktuellen Speicher.
Beide Werte beim Boss-Sichern übernehmen. **Testlücke** zwischen Add und der nächsten Aktualisierung des Abbilds.

**C3 · P2 · Zu kurze TWS beendet das Programm entgegen R4-B4.** [GameFlow.cs:255–263](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/src/BombRedone.Desktop/GameFlow.cs#L255-L263)
beendet bei jeder SavedGameException, auch [TooShort](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/src/BombRedone.Formats/SavedGame.cs#L140).
Ein Byte der Teamtabelle fehlt, der Kopf stimmt. Zeile 350 der Probe ergibt IsRunning **false statt true**.
R4-B4 verlangt Meldung und Menü. Den falschen Kopf gesondert behandeln. **Testlücke** zwischen Formatprüfung und
Desktop-Test für eine verschwundene Datei. Unter 30 Byte prüft der Leser bereits auf InvalidHeader (Z. 79).

**C4 · P2 · Kein Abschaltbefehl beim Boss-Bildschirm.** [KeyHelpKeyScreen.cs:113–117](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/src/BombRedone.UI/Screens/KeyHelpKeyScreen.cs#L113-L117)
reicht F10 direkt weiter. Probe im laufenden Spiel öffnet Boss, Befehlszahl bleibt **14 statt 15**.
`git grep -nE 'NoSound|_speaker' -- 'src/*/Screens/Boss*.cs'` ohne Treffer. Original UC02:013D ruft Crt.NoSound.
Beim Öffnen stummschalten. Beim Desktop auch bereits gepufferte Samples berücksichtigen (SpeakerOutput.Pump).
Der Befund betrifft das fehlende Kommando unabhängig von der akzeptierten Pufferung A111. Hörbare Dauer nicht gemessen.

**C5 · P1 · Sichtbarkeit weicht von [E7](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/docs/entscheidungen.md#L16) ab.** GitHub `get_repo` für
`kaaasi/bomb-redone` wiederholt `visibility=public`, Referenz-Repo privat. Gegenprobe für die Leitstelle
`gh api repos/kaaasi/bomb-redone --jq .visibility`. Einstellung gegen die Entscheidung prüfen. Kein Nachweis
einer Veröffentlichung von Originaldateien. Sichtbarkeit ist ein Live-Befund außerhalb des Git-Baums.

**C6 · P3 · Veraltete Befundtexte.** [runde_befunde.py:1013–1026](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/tools/reverse-engineering/runde_befunde.py#L1013-L1026)
gibt bei `python3 -I tools/reverse-engineering/runde.py befunde | tail -3` trotz „81 von 81“ C8 als Twanger und
C9 als Wind Master aus. R4-D7, runde.md §6.5 und die Klassen ordnen 1B60 Wind Master und 2200 Twanger zu.
Auch [GameFlow.cs:225](https://github.com/kaaasi/bomb-redone/blob/ec34d8d3e7067bb056d6e1ee47d5f4bd8c70effe/src/BombRedone.Desktop/GameFlow.cs#L225) verspricht noch die Rückkehr zum Menü.
`git grep -n 'back to' -- src/BombRedone.Desktop/GameFlow.cs` gegen Z. 340–341 und GameFlowEndS9Tests.

## 3. Ausgeführte Prüfungen

`git rev-parse HEAD` = oben = origin/main, `git status --porcelain` leer, SDK 10.0.402. Referenz
`b2b5fe78e64749b9d47ab394d81fbb01e54b7ec9`, original/SHA256SUMS geprüft. Erster lokaler Datenbestand
unvollständig, danach gamedata auf vollständige Referenz verlinkt. `REFERENZ=/tmp/ref6 tools/pruefen.sh` bestanden.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3347 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2784 | 0 | 251 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2784 | 563 | 0 |

Gegenproben C1–C4 in temporärer Head-Kopie, gamedata ohne CFG wie im Referenz-Repo. Aus dem Repo-Stamm
mit gesetztem REFERENZ ausführen. Die Änderungen betreffen nur die Kopie. Alle vier rot. Mit lokalen
Kontrolländerungen an den vier genannten Stellen grün (F10 danach zusätzlich auf NoSound geprüft).

```bash
d=$(mktemp -d)
git archive HEAD src tests Directory.Build.props global.json BombRedone.slnx | tar -xC "$d"
ln -s "$(realpath gamedata)" "$d/gamedata"
cd "$d"
p=tests/BombRedone.Desktop.Tests
sed -i 's/new ScreenHost(Flow.BossKey)/new ScreenHost(Flow.KeyHelp)/' "$p/FlowRun.cs"
sed -i '346c\        File.WriteAllBytes(FileIn("GAME.TWS"), File.ReadAllBytes(FileIn("GAME.TWS"))[..^1]);' "$p/GameFlowTests.cs"
sed -i '66i\        Press(host, BossKeyScreen.F10); Assert.NotNull(run.Flow.BossKey.Boss); Assert.Equal(sound + 1, run.Sound.Commands.Count); Assert.Equal(SoundCommand.NoSound, run.Sound.Commands[^1]); Press(host, BiosKey.Space); sound = run.Sound.Commands.Count;' "$p/GameFlowKeyHelpTests.cs"
sed -i '$d' "$p/GameFlowTests.cs"
cat >>"$p/GameFlowTests.cs" <<'CS'
    [GameDataFact] public void MenuGames() {
        var run = new FlowRun(_folder, withData: true);
        var menu = run.Until<MenuScreen>(pressing: true);
        for (int i=0;i<3;i++) run.Press(BiosKey.Down);
        for (int i=0;i<7;i++) run.Press(BiosKey.Left);
        Assert.Equal(3,menu.Games);
        run.Press(BiosKey.Down); run.Press(BiosKey.Enter);
        run.Until<PlayerSelectScreen>(); run.Type("s"); run.UntilRound(); run.BossKeyAndEsc();
        Assert.Equal(3,(int)BitConverter.ToInt16(File.ReadAllBytes(FileIn("BOSS.TWS")),54));
    }
    [GameDataFact] public void AddBoss() {
        Put("s5-1-grundfall", "GAME");
        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME"); run.Type("a2"); run.Press(BiosKey.Enter); run.Until<ScoreScreen>(); run.BossKeyAndEsc();
        int Count(string name) => BitConverter.ToInt16(File.ReadAllBytes(FileIn(name)),54);
        Assert.Equal(Count("GAME.TWS")+2,Count("BOSS.TWS"));
    }
}
CS
BOMB_REQUIRE_GAMEDATA=1 dotnet test "$p" -c Release --filter 'FullyQualifiedName~MenuGames|FullyQualifiedName~AddBoss|FullyQualifiedName~In_a_round_F1_shows|FullyQualifiedName~A_file_gone'
```

Originalproben aus dem Projektstamm (jeweils Treffer, Spielzahl im TWS bei Byte 54 gemäß T7d).

```bash
ndisasm -b16 -e 0x2b6b -o0x2583 gamedata/BOMB.OVR | grep '^000025C3'
ndisasm -b16 -e 0xe1a3 -o0x5717 gamedata/BOMB.OVR | grep -E '^0000(5A3[369]|79A8)'
ndisasm -b16 -e 0xc5e0 -o0x3b54 gamedata/BOMB.OVR | grep '^00003DCB'
ndisasm -b16 -e 0xd77c -o0xbc gamedata/BOMB.EXE | grep '^0000013D'
ndisasm -b16 -e 0x1b80 -o0x4e0 gamedata/BOMB.EXE | grep '^0000052C'
for f in runde folge computer computer_wurf computer_sicht speichern statistik tastenhilfe ton; do
  python3 -I tools/reverse-engineering/$f.py befunde
done
```

Alle neun Proben erfolgreich. Bereichsprüfsummen sichern den Codebereich, die Interpretation bleibt prüfbedürftig (C6).
`python3 tools/reverse-engineering/abdeckung_grafik.py gamedata --out /tmp/ab6 --stand $(git rev-parse HEAD)`
ergab 514 Funktionen, 204655 Byte, rot 0/0. `python3 tools/reverse-engineering/markerliste.py` ergab 124 Marker,
17 entfallen, 0 unklassifiziert. Abdeckung belegt keine korrekte Verbindung zwischen Funktionen (C1–C4).

**Entscheidungsabgleich** (historische Arbeitsaufträge nach Ergebnis, keine Prüfung jeder früheren Freigabe).

| Entscheidungen | Nachweis oder Grenze |
|---|---|
| E1–E2, E6 | DesktopGL, Surface mit 320 × 200 und Palette, Presentation.Fit, F12. |
| E3–E5, R1-D1 | DOSBox 0.74-3, fixed 3000 in der Referenz, Bildtests und Ereignisproben. E3 wegen C1–C4 verfehlt. E7 siehe C5. |
| R1-D2/D4, frühe Videos, Release, schrift-1 | Listings re-grundlagen in der Referenz, 3.2, Video als Näherung, BitmapFontSource mit DOSBox-Schrift und Ersatz. |
| R1-D3, GR1-1, D5/D6 | SavedGame und SaveImage lösen die Etappengrenze ab. GameConfig 75/None, export geschützt. |
| R2-D1/D2/D7–9 | Spielfeld, Real48, Lead Ball und Baby Missile, Proben und nachgeholte Feldvergleiche. |
| R2-D3–6 | Saat aus Bild, Satztausch in folge, Listings re-runde, Leser mit Originalständen. |
| R3-D1–3 | Zug, Waffen, Tod, Wertung und Shop über Core/UI, S4-Feld und Folgeaufnahmen. Übergang Menü siehe C1. |
| R3-D4 | PaletteRotation mit Timer und Retrace, PV-Frequenz angenähert. |
| R4-D1–4/D6/D7 | ComputerProbeTests, Helfer, Wurf und Sicht, TWS und Folgeaufnahmen, Benennung siehe C6. |
| R4-D5, B1–4 | Einkauf mit Abbruch bei wirkungslosem Plus, F10/F12, BossFont s5_13, gemeinsamer Feldpuffer s5_80. C2–C4 bleiben. |
| R5-D1–4 | Tonprobe 108 Sound-Stellen, davon zwei mit Flying, S7-WAV, Vorlaufstände, Maus, Lenkung, Blitz und Tod. |
| R6-D1–3/B1 | Statistik, Add, Hilfe, Abbruch, S8, GREY mit DEBUG 0431:0241. |
| R6-D4/D5, P-0912 | S9 und diese unabhängige Prüfung, Fixlauf ausstehend. D5 laut Entscheidung durch #321 erledigt. Aufnahme-Merge ist Prozessvorgabe. |

**Sollwerte und Testlücken.** 247 Testmethoden mit GameDataFact/Theory per Quelltextsuche. Das Attribut steuert Datenzugang.
LoadResumePictureTests liest s5_04–32 und s6_08/21, ShopS8Tests s8_61–63 einschließlich Kauf.
StatisticS8Tests prüft Add s8_16–26. S9 prüft Menüindizes außer Zeiger, Sterne, beide TWS, Wertungen und Endtext s9_105.
Einkaufsentscheidungen aus s9-1 sind Eingaben, keine unabhängige Bestätigung der Initialisierung. 0000:052C beendet das Programm.
**Testlücke** bei eigenem Sollwert als einzigem Beleg. GraphTextOriginalTests.cs:112–126 fixiert ausdrücklich fünf eigene
Prüfsummen. AcceptanceS9Tests.cs:33 ff. übernimmt MinMatches aus dem ersten Lauf. Nur Regression, tatsächliche
Bildpartner liefern externe Evidenz. MenuScreensS9Tests.cs:24 verwirft die Palette. Keine vollständige Einzelherleitung
jedes Sollwerts, keine neue DOSBox-Aufnahme, keine Prüfung des Audioausgangs oder aller Desktop-Plattformen.

**Akzeptierte Grenzen.** D 14, E 44, K 66 laut Klassenliste, darunter A084/A111 und Schlussblende. #372, #360 und
#365 offen bestätigt. S9 §8 ohne Aufnahme für Anfang Spiel 2 und ersten Twanger-Schuss, menschlichen Einkauf,
Schwarz- und Titelbild. DEBUG gemäß R6-B1 ausgelassen. Keine dieser Grenzen als neuer Befund gewertet.
