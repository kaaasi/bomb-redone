# Erstreview: Spur `einstellungen` (PR #482, Runde 9, E3)

- **Base:** `25fd0f56bd1d8b7b79989d2b1e01ead82eab8eeb` · **Head:** `5a894de17cc13b3a50b652a4df0d91d43657527e` (Checkout nachgewiesen, Arbeitsbaum sauber)
- **Maßstab:** Abschnitt „Spur `einstellungen`“ in `docs/arbeitspakete.md` auf `main` (`67d9c63`, nach #480), R9-D2 bis R9-D4
- **Reviewer:** Claude Code (`claude-opus-5-6`), frische Sitzung ohne Implementierungskontext

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Kein P0–P2, ein P3. Ohne `settings.json` lief das Spiel in allen Vergleichsläufen bitgleich zur Base (bis auf das
Knopfrechteck), Aufzeichnungen mit Besuchen der Einstellungen lassen sich ohne und mit fremder `settings.json` wiedergeben, und die Tastenbelegung
sperrte in der Zufallsprobe keine Aktion aus. Vor dem Merge steht noch der angekündigte Fixlauf aus (siehe „Erwartet offen“).

## 2. Befunde

### P3-1: Gehaltene Buchstaben, die das Spiel nicht als Scancode liest, wirken nach dem Schließen sofort im Hauptmenü

[`SettingsPage.cs` Z. 127 ff. (`HeldBack`)](https://github.com/kaaasi/bomb-redone/blob/5a894de17cc13b3a50b652a4df0d91d43657527e/src/BombRedone.Desktop/SettingsPage.cs#L127) merkt sich die gehaltenen Tasten nur über die
Tabelle `DS:452A`. Tasten ohne Scancode in `DesktopInput.ToScancode` (z. B. L) stehen dort nicht; ihre Tastenwiederholung kommt als getipptes Zeichen
durch. Der Plan verlangt: „noch gehaltene Tasten wirken erst nach dem Loslassen“.

- **Probe** (temporärer Test über `ReplayRig`, `keyboard` = gehaltene Tasten): Hauptmenü → `s` → L halten (Zeichen `l` wiederholt sich) → Esc →
  nächstes Update mit `l`. Erwartet `MenuScreen`, **Ergebnis `LoadDialog`** (rot). Dieselbe Probe mit S statt L ist grün.
- **Folge:** gering, der Ladedialog lässt sich mit Esc verlassen; der Ablauf bleibt aufgezeichnet und wiederholbar.
- **Vorschlag:** `HeldBack` zusätzlich mit `ProgramInputs.PressedKeys` füttern: solange eine beim Schließen gedrückte Taste unten ist, getippte
  Zeichen verwerfen. Der Fixlauf kann das mitnehmen.

### Erwartet offen (bestätigt)

- **Richtungstaste in F1:** `KeyHelpScreen` enthält keine Zeile „Change Direction“ und wertet `TurnKey.Direction` nicht aus (Codesuche nach
  `Direction` in `KeyHelpScreen.cs` ohne Treffer). Im Fixlauf ergänzen; dazu gehören das Abnahmebild „nur geänderte Richtung“ und der jetzt
  falsche Satz in `docs/analyse/tastenhilfe.md` §3.2 („bekommt auch hier keine“).
- **Rebase und Restliste:** #481 ist noch offen; gegen den heutigen `main` ist #482 konfliktfrei (`git merge-tree`).

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, `bilder` und `ton` geladen), Ergebnis „bestanden“, SDK 10.0.402:

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 4037 | 0 | 1 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3395 | 0 | 316 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3395 | 642 | 1 |

CI auf dem Head: `build` erfolgreich.

Eigene Proben (temporäre Tests in getrennten Worktrees, nicht eingecheckt):

- **(1) Base gegen Head ohne `settings.json`:** derselbe Testcode in beiden Ständen, 12 Läufe, zusammen 84.294 Updates je Stand; verglichen `RandSeed`, Bild,
  Palette, Tonbefehle und Bildschirmtyp jedes Updates. Vier Partien (zwei mit drei Computern, zwei mit Tastatur, je mit Boss-Taste) und
  acht Läufe mit zufälligen Tasten und Mausklicks im Hauptmenü und seinen Fenstern. **Alle Dateien gleich**; ausgenommen war das Rechteck
  (18,163)–(82,177), und nur in Hauptmenü und Optionsfenstern. Taste S und Klicks auf den Knopf kamen hier nicht vor.
- **Lautstärke:** Codelesen (wirkt nur über `ISampleDevice.SetVolume`) und Mutation „bei 0 % keine Töne in die Warteschlange“ → zwei rote `VolumeTests`,
  darunter die Computerpartie.
- **(2) Aufzeichnung und Wiedergabe:** sechs Zufallsläufe (2 bis 36 Besuche der Einstellungen über s, S und Knopf, zufällige Änderungen dort,
  danach Partie, F1 zwischendurch). Jede Aufzeichnung zweimal wiedergegeben, ohne und mit anderer `settings.json` (andere Tasten, Lautstärke, gemerkte
  Optionen): regulär beendet, Prüfpunkte stimmen, Tonprüfsumme gleich, Datenträger unverändert. Format 1: „The recording has format 1, this version
  reads format 2.“, Rückgabe 1.
- **(3) Tasten:** 3.000 Zufallsfolgen zu je 40 Belegungen: jede Aktion bleibt erreichbar, keine Taste doppelt, Speichern und Laden ergibt dieselbe Belegung,
  Enter und Esc wirken immer, mit Strg links oder rechts gilt für jede Taste die Originaltabelle, Umschalt mit „Waffe vor“ geht zurück. Längste Zeile der
  Übersicht 32 von 34 Zeichen. Alle wählbaren Tasten kommen in der Tastentabelle von MonoGame vor.
- **MIRV-Dialog, Zielwahl, Cheat, Abfragen:** alle Zugriffe auf `DS:452A` in Core und UI gelesen. Der MIRV-Dialog nutzt Kraft- und Schusstasten der
  Tabelle, die Zielwahl leert den Tastaturpuffer und liest getippte Zeichen; wie im Plan. Nicht eigens gespielt.
- **Datei:** nicht beschreibbare Ordner (`/sys/kernel`, `/proc/1/none`): Meldung statt Abbruch, im Fehlerprotokoll ohne Ordnernamen. Beschädigte und zu
  große Dateien: vorhandene Tests und Mutation. `BOMB.CFG`: keine Schreibstelle im Code, `ToBytes` geht nur in `GameFlow` und Aufzeichnung.
- **Echtes Fenster (Xvfb, simulierte Tastatur):** Settings mit S, Fire auf F, Esc beim Schließen 1,5 s gehalten → Menü bleibt stehen; F1 zeigt „F or Enter“;
  Enter und F schießen, Leertaste nicht; `settings.json` enthält nur die geänderte Taste.

**Mutationen** (je eine Änderung, betroffene Tests mit Originaldaten): 27 von 27 rot – `HeldBack` (Maus, Zeichen, Tabelle),
`ResetElapsedTime`, Speichern bei START und beim Schließen des Fensters, Optionen erst nach der Aufzeichnung überlagert, Belegungssatz fehlt, Einstellungen
aufgezeichnet, Wiedergabe speichert, Größengrenze, Doppelbelegung (zwei Stellen), Originaltaste wirkt weiter, Strg rechts, Buchstabe nach Strg, Lautstärke
(zwei), S groß, Knopfrand, Knopfbreite, Tippen nach S, F1 (drei), neue Taste bewegt die Auswahl, `ToBytes`.

**Akzeptierte `[APPROX]`:** A174 (Übersicht), A175 (Knopf), A176 (Bildschirm), A177 (Tastennamen), alle „nur Remake“ nach R9-D2 bis R9-D4.

**Annahmen, nicht geprüft:** Windows, echtes Tongerät, Vollbild mit Fensterverwaltung, deutsche Tastatur, Schreibschutzattribut unter Windows
(Prüfliste für den Nutzer steht in der Übergabe von #482).
