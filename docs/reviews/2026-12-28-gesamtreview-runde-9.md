# Gesamtreview Runde 9

- **Sitzung:** Bomb R9 Gesamtreview · Codex (GPT-6) · unabhängig von der Umsetzung
- **Prüfstand:** `main`, Base `80b923332277be6f98ba6a584925d7b6ab599f39`, Head `4d290a8fd8b77e53faac5ccae803fe9faea29e86`
- `git rev-parse HEAD` und leerer `git status --porcelain` vor den Läufen geprüft. Die Base ist Vorfahr des Heads.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Die fünf Gegenbeispiele sind auf dem Head grün. Der verbleibende P3 betrifft die Anzeige der Tasten in der Zielwahl, die sich zuverlässig mit A abschließen lässt.

## 2. Befunde

### P3 – F1 zeigt in der Zielwahl die Knöpfe des normalen Zugs

[F1 verwendet die Belegung des Zugs auch im Dialog](https://github.com/kaaasi/bomb-redone/blob/4d290a8fd8b77e53faac5ccae803fe9faea29e86/src/BombRedone.UI/Screens/KeyHelpKeyScreen.cs#L226-L239).
[Die Zielwahl nimmt feste Knöpfe](https://github.com/kaaasi/bomb-redone/blob/4d290a8fd8b77e53faac5ccae803fe9faea29e86/src/BombRedone.UI/Screens/PlayfieldTurnDriver.cs#L244-L251).
So kann F1 „Help: A“ und „Fire: Back“ anzeigen, obwohl A in diesem Bildschirm die Zielwahl bestätigt und Back sie offen lässt.

- **Probe:** „Control List“ auf A legen (tauscht mit „Fire“), Gamepad-Spieler mit H-Lenkung, Y und dann Back drücken. In der Zielwahl F1 drücken,
  die Hilfe mit X schließen und Back probieren. Back lässt die Auswahl offen, A beendet den Zug.
- Simulierter Lauf im separaten Checkout, `dotnet test tests/BombRedone.UI.Tests -c Release --filter FullyQualifiedName~R9_F1_in_target_selection`.
  Die Tastenbeschriftungen für Hilfe und Schuss sind vor und in der Zielwahl pixelgleich (1 Probe bestanden). Beim Öffnen ohne Gamepad zeigt F1 die geänderte Tastaturbelegung (Fire auf K).

**Erwartet offen:** [#496](https://github.com/kaaasi/bomb-redone/issues/496) ist offen. Echtes Gamepad und Windows bleiben bei der Nutzerprüfung.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh --schnell` auf dem sauberen Head unter Linux, .NET SDK 10.0.402. Originaldaten, Spielstände, Schriften, Bilder und Tonreferenzen aus dem Referenzrepo (`5dd8fdd`).
Restore aus dem lokalen NuGet-Cache mit `NuGetAudit=false`. Build ohne Warnungen.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 4346 | 0 | 0 |

**Gegenbeispiele** (`BOMB_REQUIRE_GAMEDATA=1 dotnet test tests/BombRedone.<Projekt>.Tests -c Release --no-build --filter FullyQualifiedName~<Name>`).
Die Filter wurden je Projekt mit `|` kombiniert.

| Fall | Projekt und Filter | Ergebnis auf dem Head |
|---|---|---|
| #472 | Core · `TurnWithoutWeaponTests` | Leerer Bestand und Laserrest bis 100 ergeben genau eine Baby Missile. Laserrest und brauchbarer Bestand bleiben erhalten. |
| #484 | Core · `ComputerWeaponChoiceTests` | Rifleman und Twanger mit Laserrest, Lobber und Lob & Shoot mit knappem Vorrat schießen mit einer vorhandenen brauchbaren Waffe. Beide Core-Filter zusammen 140 grün. |
| #478 | Desktop · `After_a_failed_load_the_menu_stays_open` | Bei gekürzter TWS bleibt das Menü nach dem Fehler offen und bedienbar. Laden per Tastatur sowie per Maus mit gehaltenem OK erneut ausgeführt. |
| #493 | UI · `PlayfieldTurnOverlapTests` | I, zwei Leerbilder, I, I+Tab, Tab (TS 20, 240 Hz) ergibt zwei Richtungswechsel und einen Waffenwechsel, mit und ohne Ton. Weitere Ketten mit geänderten Tasten und Gamepad grün. |
| Gamepad P2-1 | UI · `PadTurnTests` | Hilfe oder Status auf A blockieren Zielwahl und MIRV nicht. MIRV auch mit Hilfe auf A und Status auf X geprüft. Beide UI-Filter zusammen 18 grün. |

**Gezielte Gegenprobe im separaten Checkout:** Treiber aus `e80c292` eingesetzt und die Maske `& ~dialog` in `KeyHelpKeyScreen` entfernt.
`dotnet test tests/BombRedone.UI.Tests -c Release` mit den Filtern `A_key_pressed_before_the_last_one_is_let_go_is_not_lost`,
`A_window_on_a_button_of_the_target_selection_does_not_open_there` und `Windows_on_the_buttons_of_the_MIRV_dialog_do_not_open_there`.
Neun Fälle rot: #493 liefert Richtung −1 und Waffe 1 statt 1 und 11 (mit und ohne Ton), alle sieben P2-1-Varianten öffnen wieder störende Fenster.

**Entscheidungen** gegen [R9-D1 bis R9-D10](https://github.com/kaaasi/bomb-redone/blob/4d290a8fd8b77e53faac5ccae803fe9faea29e86/docs/entscheidungen.md#L98-L107) abgeglichen.

- **D1, D7:** Getrennte Regeln für den Zugbeginn ohne brauchbare Waffe und die Computer-Ersatzwahl. Grenzfälle und ursprüngliche Laser-Planwahl in den Core-Proben.
- **D2, D3:** Einstellungen im Hauptmenü. `SettingsRunTests` prüft Zugang, Speichern, Wiederladen, Überlagerung der Spieloptionen und unveränderte `BOMB.CFG`.
- **D4, D5, D6:** Ersetzte Tasten und Wiedergabe der F1-Hilfe aus der Aufzeichnung in `SettingsRunTests`. `GamepadGameTests` prüft
  Spiel vom Titel bis zum Ende samt Namen, Menüs, Einkauf und Aufzeichnung, ausgeschaltete Abfrage und gespeicherte Knopfbelegung.
  Steuerart 4 und Tastaturrückfall in Zug und Hilfe geprüft. Die drei Desktop-Filter zusammen 27 grün. Zur Anzeige im Dialog siehe P3.
- **D8, D9:** `PadMenuTests` prüft G als Start und die Wahl per Klick oder LB/RB. `FromPad` erzeugt keine Ziffern für Panzerdaten.
- **D10:** Wiederholte und überlappende Drücke im selben Zug geprüft. Die in #496 beschriebenen Sonderfälle bleiben offen.

**Akzeptierte `[APPROX]`:** A169 mit R8-D3 und R9-D1, A191/A192 mit der dokumentierten Grenze A087/A089 (R9-D7), A174–A185 für
Einstellungen, F1 und Gamepad (R9-D2 bis D6, D8/D9), A167 für den bildgetakteten Eingabepuffer (R9-D10).

**Grenzen:** Originalvergleich über die vorhandenen Datenproben. Kein eigener DOSBox-Lauf für den Hänger aus #472. Bitgleichheit ganzer Partien zur Base wurde in diesem Review nicht erneut vermessen.
