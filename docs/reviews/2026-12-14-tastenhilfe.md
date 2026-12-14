# Erstreview Spur `tastenhilfe` (PR #341)

- **Reviewer:** Claude Code (Opus 5.5), geplanter Lauf „Bomb R6 tastenhilfe – Erstreview“, ohne Implementierungskontext
- **Base:** `87e01475820d1b9b1bf2b050661984868bd20186` (`main`) · **Head:** `409d6787526c70a72b0044153b414c15fe9120bc`
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402

## 1. Merge-Empfehlung

**Nein** für genau diesen Head – ein P2 (T-1): Während die Mass-Kill-Abfrage (Strg+M) offen ist, öffnen F1 und Strg+Q im Remake
die Tastenübersicht bzw. die Abfrage Beenden; im Original sind die Jederzeit-Tasten dann gesperrt (der Haken löscht `DS:4766`
vor dem Aufruf der Abfrage, eigene Analyse §2 „keine Verschachtelung“). Das verfehlt die Abnahme „Taste wirkt in denselben
Zuständen wie im Original“. Sonst ist der Stand gut: alle vier Bilder der Übersicht und das Bild der Abfrage sind bitgleich zur
neu erzeugten Probe, Strg+Q → Y → „  Game Aborted......“ mit Rückgabewert 1, N zurück; 13 von 15 Mutationen werden rot.

## 2. Befunde

### T-1 (P2): F1 und Strg+Q wirken bei offener Mass-Kill-Abfrage

- **Stelle:** [`KeyHelpKeyScreen.cs` Z. 115 und 123](https://github.com/kaaasi/bomb-redone/blob/409d6787526c70a72b0044153b414c15fe9120bc/src/BombRedone.UI/Screens/KeyHelpKeyScreen.cs#L115-L123)
  prüft nur `Enabled`; [`GameFlow.cs` Z. 313](https://github.com/kaaasi/bomb-redone/blob/409d6787526c70a72b0044153b414c15fe9120bc/src/BombRedone.Desktop/GameFlow.cs#L313)
  hält `Enabled` die ganze Runde auf `true`, auch während `PlayfieldRoundScreen.MassKillQuery()` die Abfrage zeigt.
- **Original (Probe):** `python3 -I tools/reverse-engineering/tastenhilfe.py hook` →
  `Strg+M  aktiv=1  Aufrufe=off,mass kill query,on` (der Haken ruft `0431:0000` vor `0431:0A6F`, `DS:4766` = 0 während der
  Abfrage) und `F1 inaktiv  aktiv=0  Aufrufe=-` bzw. `Strg+Q inaktiv  aktiv=0  Aufrufe=-` (bei `DS:4766` = 0 keine Wirkung).
- **Remake (roter Test):** Testdatei im Desktop-Testprojekt (temporäre Kopie; `FlowRun` um ein öffentliches `Held`-Feld als
  Tastentabelle ergänzt): Spielstand `s5-1-grundfall.TWS` laden, Runde bis nach der Wiedergabe, Strg+M halten → loslassen
  (`_view.MassKillOpen` = true), dann F1 bzw. Strg+Q:

  ```
  Any_time_keys_are_off_while_the_mass_kill_query_is_open(f1: True)  [FAIL]  Assert.Null() – Actual: KeyHelpScreen { Control = Keyboard … }
  Any_time_keys_are_off_while_the_mass_kill_query_is_open(f1: False) [FAIL]  Assert.Null() – Actual: KeyHelpQuitScreen { … }
  ```
- **Folge:** Übersicht bzw. Abfrage Beenden über der Mass-Kill-Box; Strg+Q → Y beendet das Programm aus der Mass-Kill-Abfrage
  heraus, was im Original nicht geht.
- **Vorschlag:** Freigabe für F1/Strg+Q zusätzlich an „keine Jederzeit-Abfrage offen“ binden (z. B. `PlayfieldRoundScreen`
  meldet die offene Mass-Kill-Abfrage, `_controlOnTurn`-ähnlicher Rückruf in `GameFlow`), roter Regressionstest wie oben.

### T-2 (P3): Freigabe-Wechsel in `GameFlow` ohne Test

Zwei Mutationen in [`GameFlow.cs` Z. 301 und 314](https://github.com/kaaasi/bomb-redone/blob/409d6787526c70a72b0044153b414c15fe9120bc/src/BombRedone.Desktop/GameFlow.cs#L301-L314)
bleiben über alle UI- und Desktop-Tests grün (Befehl in §3):
M7 `KeyHelp.Enabled = false;` am Rundenende entfernt (`[ORIGINAL] O4:4E6B`: F1 im Laden/Status danach müsste aus sein);
M14 `round.PlayingBack ||` entfernt (Steuerart während der Wiedergabe). Verhalten im Code stimmt mit der Analyse überein; es
fehlt nur der Regressionstest (z. B. Runde zu Ende spielen, F1 in der Wertung → keine Übersicht).

### T-3 (P3): Status und PR-Text nicht auf R6-B1 = C nachgezogen

`docs/arbeitspakete.md` („Status tastenhilfe“) führt die Startabfrage `DEBUG` noch als „blockiert – Entscheidung Nutzer“, die
PR-Beschreibung nennt Head `626a148` und Teil 3 als offen. Nach dem Leitstellen-Kommentar (R6-B1 = C) beim nächsten Push
nachziehen.

### Erwartet offen – bestätigt

- Startabfrage `DEBUG` (`0431:0241`) nicht nachgebaut: `grep -rn '"DEBUG"\|0431:0241' src` findet nur den Kommentar in
  `GameConfig.cs`; R6-B1 = C, Beleg und Grau übernimmt `marker-abschluss`.
- Bildvergleich mit DOSBox nach Sitzung 8: in `abgleich-s8` (`bildschirme.md` B4a verweist darauf).

## 3. Ausgeführte Prüfungen

**`tools/pruefen.sh`** (alle drei Läufe, Head `409d678`, nach `fetch-reference.sh bilder` und `ton`; ohne diese Daten scheitern
fremde Bild-/Tontests – Umgebung, kein Befund):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3171 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2694 | 0 | 201 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2694 | 477 | 0 |

Ergebnis: bestanden. CI auf dem Head: `build` success.

**Probe neu erzeugt:** `tastenhilfe.py befunde` – alle 10 Coderegionen `ok`; `tastenhilfe.py cases` → `analyse/tastenhilfe/cases.json`.
SHA-256 der Bilder gleich den Testdaten: Tastatur `1d7baeb1…`, Maus `9275518a…`, Computer `14679784…`, Steuerart 0 `0e352d7d…`
(`KeyHelpScreenOriginalTests`), Abfrage `7392f96b…` (`KeyHelpQuitScreenTests`). Probe bestätigt außerdem: Rotation 1/0/1 und
`0C79:001E`/`0027` um die Übersicht, Maus aus/an nur mit Maus, Schließen mit Esc/Enter/Leertaste/Maustasten, Bild zurück;
Y → Halt 1, Modus 3, Text `'  Game Aborted......'`; N → Modus 13h, kein Halt; Haken: F1 vor Strg+Q, F10 auch bei `DS:4766` = 0
und danach `aktiv=1`.

**Mutationen** (temporäre Kopie, `dotnet test` UI + Desktop, Filter `KeyHelp`; M7/M14 ohne Filter):

| Nr. | Mutation | Ergebnis |
|---|---|---|
| M1 | `ExitCode` beim Abbruch nicht gesetzt (Anbindung laut PR) | rot `Ctrl_Q_and_Y_end_the_program…` |
| M2 | kein zeichenweiser Beschnitt (Maus-„#“, laut PR) | rot `Overview_is_equal_to_the_probe(Mouse)` |
| M3 | F1 ohne `Enabled` | rot (2 Tests) |
| M4 | keine Freigabe nach Boss-Rückkehr | rot (3 Tests) |
| M5 | N vor Y geprüft | rot `Y_is_tested_before_N` |
| M6 | Schließen ohne Loslassen | rot (4 Tests) |
| M7 | Sperre am Rundenende entfernt | **grün** → T-2 |
| M8 | kein `NoSound` bei F1 | rot (2 Tests) |
| M9 | rechte Strg fehlt | rot (2 Tests) |
| M10 | F10 in der Übersicht ignoriert | rot `Boss_key_works_inside_the_overview…` |
| M11 | Runde läuft unter der Übersicht weiter | rot `F1_in_a_round_opens_the_overview_and_freezes_the_game` |
| M12 | Strg+Q ohne Flanke | rot `N_closes_the_quit_query_and_holding_Ctrl_Q…` |
| M13 | Meldung ohne Einrückung | rot (2 Tests) |
| M14 | Steuerart auch während der Wiedergabe | **grün** → T-2 |
| M15 | Maustasten schließen nicht | rot (4 Tests) |

**Anbindung und Dateigrenzen:** Diff `87e0147..409d678` berührt nur die laut Plan erlaubten Dateien (`KeyHelp*`, Tests,
`tastenhilfe.py`, `tastenhilfe.md`, eigene Zeile in `docs/analyse/README.md`, Abschnitte B4a/B4b in `bildschirme.md`, eigener
Status, `GameFlow.cs`/`DesktopGame.cs` minimal). `KeyHelpKeyScreen` reicht ohne offene Übersicht/Abfrage alles unverändert an
`BossKeyScreen` durch (der nur `this`/`null` liefert); `DesktopGame`: Wurzel `_flow.KeyHelp`, F1 und Q in den Tabellen,
`Environment.ExitCode` vor `Exit()`, `Program.cs` gibt `Results` wie bisher aus. Konflikt mit `statistik` (#340): `GameFlow.cs`
behält `ScoreResults.Build` unverändert, `docs/analyse/README.md` beide Zeilen – sauber.

**Akzeptierte `[APPROX]`:** Schrift des Moments nicht verfolgt (F1 zwischen `O4:44AE`–`44C2`, Wandbeschriftung); Tasten im selben
Update wie F1 entfallen; Strg+Q öffnet beim Übergang auf „gehalten“; Mauszeiger aus/an ohne Gegenstück (Remake zeichnet keinen
Zeiger); Palettenrotation steht während der Abfrage Beenden (Original läuft weiter, Probe: keine `0C79:001E`-Aufrufe) – sichtbar,
aber begründet und klein; Farbe 8 der Meldung (TextAttr nach dem Start laut Probe).

**Annahmen (nicht geprüft):** Pixelgleichheit mit DOSBox-Bildern (folgt in `abgleich-s8`); die Probe nutzt die Referenzschrift
DOSBox 0.74-3.

## Nachprüfung

- **Reviewer:** Claude Code (Opus 5.5), geplanter Lauf „Bomb R6 tastenhilfe – Nachprüfung“, ohne Implementierungskontext
- **Bisher geprüft:** `409d678` · **Head:** `8176cc2418a578c04a46ef65989816a77e814c3e` · **Delta:** `409d678..05591e7` (drei
  Commits); `8176cc2` ist ein konfliktfreier Merge von `main` (`2b744e9`, `git show --cc` leer), nicht geprüft
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402

### Merge-Empfehlung

**Ja** für genau diesen Head. T-1 ist behoben und durch rote Tests belegt, T-2 hat Tests, die bei M7/M14 rot werden, T-3 ist
nachgezogen. Keine neuen Befunde im geänderten Teil.

### Befunde

- **T-1 behoben.** `KeyHelpKeyScreen` sperrt F1 und Strg+Q zusätzlich über `queryOpen`
  ([Z. 122](https://github.com/kaaasi/bomb-redone/blob/8176cc2418a578c04a46ef65989816a77e814c3e/src/BombRedone.UI/Screens/KeyHelpKeyScreen.cs#L122)),
  `GameFlow` meldet `view.MassKillOpen` je Runde
  ([Z. 318](https://github.com/kaaasi/bomb-redone/blob/8176cc2418a578c04a46ef65989816a77e814c3e/src/BombRedone.Desktop/GameFlow.cs#L318)).
  F10 bleibt unberührt (läuft vor der Sperre). Das passt zur neu ausgeführten Probe `tastenhilfe.py hook`:
  `Strg+M aktiv=1 Aufrufe=off,mass kill query,on`, `F1 inaktiv … Aufrufe=-`, `Strg+Q inaktiv … Aufrufe=-`,
  `F10 inaktiv … Aufrufe=off,boss,on`.
  **Commitfolge:** Auf `06b1153` (nur Tests) mit Originaldaten
  `Any_time_keys_are_off_while_the_mass_kill_query_is_open(f1: True)` und `(f1: False)` **rot** (2 von 8 in
  `GameFlowKeyHelpTests`), die T-2-Tests dort grün (Verhalten war schon richtig); auf dem Head grün.
- **T-2 behoben.** Neue Tests `After_the_round_end_F1_does_nothing_on_the_status_screen` und
  `During_the_play_back_F1_keeps_the_control_of_the_shooter` werden bei M7 bzw. M14 rot (Tabelle unten).
- **T-3 behoben.** Status in `docs/arbeitspakete.md` und PR-Text nennen R6-B1 = C, Head `8176cc2`, Teil 3 erledigt;
  `docs/analyse/tastenhilfe.md` §6 entsprechend.
- **Neu:** keine. `_massKillOpen = null` am Rundenende (MH unten) ist nicht beobachtbar, weil `Enabled` dann ohnehin `false` ist
  und der nächste Rundenstart neu setzt – rein defensiv, kein Befund.

### Ausgeführte Prüfungen

**`tools/pruefen.sh --schnell`** (Head `8176cc2`, nach `fetch-reference.sh`, `bilder`, `ton`):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3177 | 0 | 0 |

Ergebnis: bestanden. CI auf dem Head: `build` success.

**Mutationen** (temporäre Kopie des Heads, `dotnet test` Desktop vollständig + UI Filter `KeyHelp`, mit Originaldaten):

| Nr. | Mutation | Ergebnis |
|---|---|---|
| M7 | `KeyHelp.Enabled = false;` am Rundenende entfernt | rot `After_the_round_end_F1_does_nothing_on_the_status_screen` |
| M14 | `round.PlayingBack ||` entfernt | rot `During_the_play_back_F1_keeps_the_control_of_the_shooter` |
| MF | `var on = Enabled;` (ohne `!_queryOpen()`) | rot `Any_time_keys_…(f1: True/False)`, `F1_and_Ctrl_Q_do_nothing_while_another_query_is_open` |
| MG | `_massKillOpen = () => view.MassKillOpen;` entfernt | rot `Any_time_keys_…(f1: True/False)` |
| MH | `_massKillOpen = null;` entfernt | grün (nicht beobachtbar, s. o.) |

**Dateigrenzen:** Delta berührt nur `GameFlow.cs` (minimal), `KeyHelpKeyScreen.cs`, Tests, `FlowRun.cs` (Testhilfe außerhalb
`Support/`, öffentliche Tastentabelle `Held`), eigene Analyse und eigenen Status.

**Akzeptierte `[APPROX]`:** unverändert gegenüber dem Erstreview; keine neuen.
