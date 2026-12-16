# Bomb R6 Abschlussprüfung – Nachprüfung

Sitzung `Bomb R6 Abschlussprüfung – Nachprüfung` (geplanter Lauf, unbeaufsichtigt), Modell Claude Opus 5.5, ohne Beteiligung an
PR #378. Geprüft: PR #378, Head `8287060401098f0fc914e4334204f03ca927a1d1`, Delta `617d46f..8287060` (bisher geprüfter Head
`ec34d8d`), Befunde aus `2026-12-16-abschlusspruefung-chatgpt.md` (C1–C4, C6) und `2026-12-16-abschlusspruefung-claude.md`
(P1-1, P2-2, P2-3, P3 1–8) sowie #360, #365, #372. Checkout nachgewiesen: `git rev-parse HEAD` = Head, `git status --porcelain`
leer, SDK 10.0.402, Referenz `kaaasi/bomb-referenz` `b2b5fe7` (original, schriften, bilder, ton; Prüfsummen stimmen).

## 1. Merge-Empfehlung: **ja** für `8287060`

Alle genannten Befunde sind behoben und je mit einem Test abgesichert, der bei Rücknahme des Fixes rot wird (§3). Die
Jederzeit-Tasten folgen der else-Kette des Hakens `UC02:0349`. Strg+R zieht seine neun `Random(64)` aus dem Spielgenerator wie das
Original. Die neuen `[APPROX]` A142–A148 sind begründet. Die Abnahme s9/s8 ist unverändert grün. Offen bleiben nur P3-Testlücken
und eine Klassenfrage (§2); keine davon steht dem Merge entgegen.

## 2. Befunde

Links: `https://github.com/kaaasi/bomb-redone/blob/8287060/<pfad>#L<zeile>`.

**Bestätigt behoben** (Gegenprobe = Fix in temporärer Kopie zurückgenommen → Test rot, sonst grün):
C1 (`GameFlow.cs:273` `menu.Games`), C2 (`GameFlow.cs:435` `GamesToPlay`), C3 = P2-2 (`GameFlow.cs:298` TooShort → Menü, A147
nach R4-B4), C4 (`BossKeyScreen.cs:66` NoSound; 2 Tests rot), P1-1 (Strg+S, Strg+P, Strg+R, F3 je rot), P2-3 (Fabrik
`UI/Screens/BattleOptions.cs`, von `GameFlow` und `S9Battle` genutzt), P3-7 (`BattleOptionsTests`), P3-5 (`SampleQueueTests`).
C6: `runde.py befunde` 81/81, C8 = Wind Master 1B60, C9 = Twanger 2200. P3-1 bis P3-4 und P3-8 im Diff nachgelesen, erledigt.
P3-6 bleibt bekannt (`[APPROX]`). #360: Selbsttest `testname-abbruch` → bestanden, `teilabsturz-runinfo` → abgelehnt. #365: A148 und
`wertung-einkauf.md` §7. #372: A119 entfallen (`markerliste.py`), `ResumeRotation` entfernt.

**else-Kette und Freigabe gegen `UC02:0349`** (`ndisasm -b16 -e 0xDA09 -o 0x349 gamedata/BOMB.EXE`): F10 vor `DS:4766`, dann
`0431:0000`, F1 → F3 → F4 → (Strg links/rechts) S → M → Q → P → R, am Ende `0431:0006`. Das stimmt mit `KeyHelpKeyScreen.cs:194–234`
überein; M liegt weiter in `PlayfieldRoundScreen`. Freigabe `on = Enabled && !_queryOpen()`. Während Übersicht, Abfrage oder
Statusfenster wirkt nur F10, wie mit `DS:4766` = 0 im Original. Einzige Feinheit: An der Grenze springt das Original weiter in die
Kette. F3 bei `DS:E8C2` ≥ 100 springt per `jnc 0x3A8` zur F4-Prüfung, F4 bei 0 zu Strg. Das Remake beendet die Kette dort
(`KeyHelpKeyScreen.cs:203–206`). Wirkung nur bei mehreren Tasten im selben Bild, gedeckt durch A144. `tastenhilfe.py hook`: F3,
F4, Strg+S/P/R wie in `tastenhilfe.md` §2.

**Strg+R und Zufall:** `U431:000C` (`BOMB.EXE 0x059BC`) ruft neunmal `12CE:1675` mit 64 (System.Random, gemeinsamer RandSeed).
Danach schreibt es je Eintrag `DS:DFA6 + 3·k` und `+ 3·(k+30)` sowie den DAC über `[DS:E8F6]`. Das ist dieselbe Routine, die
`Backgrounds.GradientPalette` schon für die Hintergründe nachbaut. `GameFlow.cs:385` übergibt den Generator der Partie
(`random` aus `CreateMenu`). `Ctrl_R_draws_new_background_colours_with_nine_random_numbers` prüft den Seed nach genau neun Zügen,
DAC und doppelten Puffer. Die Position der Rotation bleibt (`current with { Buffer = … }`). Mutation „eigener Generator“ → rot.
**Ja, Strg+R verbraucht Zufall aus dem Spielgenerator wie im Original.** Ausnahme beim Abspielen: siehe A143 und P3-3.

**P3-1 – Testlücke Strg+S: nur das Ausschalten ist abgesichert.** `GameFlowAnyTimeKeysTests.cs:78` (`if (before)`): Bei
s5-1-grundfall ist der Ton an, daher läuft nur der Zweig „aus“. Mutation `GameFlow.cs:92` `effect.Set(true)` → `Set(false)`
(Einschalten wirkungslos): Desktop-Tests `Passed: 133`. Ebenso ungeprüft ist die Übernahme in die nächste Runde. Mutation
`GameFlow.cs:354` `effect` → `options.SoundEffects`: `Passed: 133`. Vorschlag: zweimal Strg+S, Runde beenden, in der Folgerunde
`RoundSettings.Sound` prüfen.

**P3-2 – Testlücke F3/F4-Grenzen.** Mutation `GameFlow.cs:77` `< 100` → `< 99`: `Passed: 133`. Untere Grenze 0 analog
ungeprüft. Vorschlag: synthetischer Test mit `PaletteSpeed` 100 bzw. 0.

**P3-3 – A143 als K eingestuft, hat aber Spielwirkung.** `restliste-v1-klassen.csv:144`: Strg+R während des Abspielens zieht die
neun Zahlen nach denen des schon berechneten Schusses. Im Original liegen sie mitten im Flug, danach weicht der Zufallsverlauf
der Partie ab. Das ist dieselbe Ursache wie bei A142 (Klasse E). Vorschlag: A143 teilen oder als E führen.

**P3-4 – Rest von P2-3: Aufrufe in `GameFlow.PlayRound` ungebunden.** Mutationen in der Fabrik werden jetzt rot (Crumble/Fall der
Runde, Wind des Felds: je `Failed: 5` in `AcceptanceS9Tests`/`BattleOptionsTests`). Was `GameFlow` übergibt, prüft aber kein
Test. Mutation `GameFlow.cs:355` `options.Turn(cfg, effect)` → `new TurnSettings(Sound: effect)` (ohne Delay und TeamPlay):
Desktop-Tests `Passed: 133`. Klein, weil die Fabrik die Werte bündelt. Ein durchgehender s9-Lauf über `FlowRun` bleibt der
vollständige Beleg.

**Erwartet offen, bestätigt:** P2-1 → R6-D6 = C (`docs/entscheidungen.md` Z. 79). C5 → E7 geändert (#375,
`entscheidungen.md` Z. 16; `anhang.md` B nachgeführt). Titelbild am Programmende → `bildschirme.md` Z. 110, offen bis zur
Aufnahme. Abdeckungskarte → nicht neu erzeugt, macht die Leitstelle.

## 3. Ausgeführte Prüfungen

```
tools/pruefen.sh   (ohne Option, Head 8287060, mit bilder und ton)
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3363 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`)   | 2793 | 0 | 258 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2793 | 570 | 0 |
Ergebnis: bestanden
tools/pruefen-selbsttest.sh   → Rückgabe 0, 9/9 ok
```

Weitere Proben am Head: `runde.py befunde` (81/81), `tastenhilfe.py befunde` (ok) und `tastenhilfe.py hook` (F3 51, F4 49, Strg+S
`E8B3`=0 mit NoSound, Strg+P/R je ein Aufruf). `markerliste.py`: Rückgabe 0, 0 unklassifiziert. `originalschutz_pruefen.py`:
keine Originaldateien. Disassembly `UC02:0349` (s. o.) und `U431:000C` (`ndisasm -b16 -e 0x59BC -o 0xC`).

**Gegenbeispiele und Mutationen** (Worktree außerhalb des Repos, `gamedata` verlinkt, je
`BOMB_REQUIRE_GAMEDATA=1 dotnet test tests/BombRedone.Desktop.Tests -c Release`, Basis `Passed: 133`). Die C1–C4-Proben aus dem
ChatGPT-Review §3 sind jetzt die Tests `The_games_set_in_the_menu…`, `Games_added_on_the_status_screen…`,
`A_file_that_ends_early…` und `In_a_round_F1_shows…`. Die P1-1-Probe (Strg+P/Strg+S im Zug über `FlowRun`) ist jetzt
`GameFlowAnyTimeKeysTests`. Je Fix zurückgenommen:

| Mutation | Ergebnis |
|---|---|
| C1 `menu.Games` → `cfg.GamesToPlay` | Failed 1 |
| C2 `GamesToPlay = …Games` entfernt | Failed 1 |
| C3 `when (… != TooShort)` entfernt | Failed 1 |
| C4 `_noSound?.Invoke()` im Boss entfernt | Failed 2 |
| Strg+S aus wirkungslos / Strg+P ohne Daten / Strg+R eigener Generator / F3 ohne Wirkung | je Failed 1 |
| P2-3 Crumble 0 + Fall aus in `BattleOptions.Round` | UI (Filter `S9\|BattleOptions`) Failed 5; Desktop Passed 133 |
| P2-3 Wind 0 in `BattleOptions.Playfield` | UI Failed 5; Desktop Passed 133 |
| `From(SaveGlobals)` Games + 2 (P3-7) | UI `BattleOptions` Failed 1 |
| `SampleQueue` Blockgröße / Obergrenze | je Failed 1 |
| Strg+S einschalten wirkungslos; Effect der Folgerunde; F3-Grenze 99; `Turn` in GameFlow | je Passed 133 (P3-1, P3-2, P3-4) |

**Akzeptierte `[APPROX]`:** A142 (Strg+S ab dem nächsten von Core berechneten Schritt; NoSound sofort), A143 (Strg+R außerhalb der
Runde ohne Wirkung, beim Abspielen nach dem Schuss; Klasse s. P3-3), A144 (F3/F4 als Tastenwörter, Strg-Paare beim Drücken,
auch die Grenzfälle der Kette), A145 (Strg+P nur in der Runde), A146 (Samples warten bei angehaltenem Spiel, Folge A111), A147
(R4-B4 für zu kurze Datei), A148 (Blende der Teamwertung nicht animiert, wie A134). Abnahme s9/s8: `AcceptanceS9Tests`,
`GameFlowEndS9Tests` und `ShopS8Tests` im vollen Lauf grün; `S9Battle` nutzt jetzt dieselbe Fabrik wie das Spiel.

**Annahmen, nicht geprüft:** Pixelbild des Statusfensters über `KeyHelpKeyScreen`; der Test prüft nur Öffnen, Stillstand und
Schließen, das Fenster selbst ist durch frühere Bildtests belegt. Hörbares Verhalten von A146 nicht gemessen. Keine neue
DOSBox-Aufnahme.
