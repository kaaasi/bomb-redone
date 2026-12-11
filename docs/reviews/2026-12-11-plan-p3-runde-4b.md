# Review: Plan Runde 4 – Spur `p3-runde-4b`, AGENTS §4 (R4-B3), Namensregel (PR #286)

Geprüft: Base `2a338b5e74efe4b0eb358341c555891ec8d9d8ff`, Head `4d9bf1a5da8ac95d5c11775d1af43ecd6086fdd6` (`git rev-parse HEAD` = Head,
`git status --porcelain` leer). Reviewer: Claude Sonnet 5.5, unbeaufsichtigt, neue Sitzung ohne Implementierungskontext.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Reiner Doku-PR, kein P0–P2. Vier P3 (kein Merge-Hindernis), die Leitstelle kann sie vor dem Start der
Spur in `arbeitspakete.md` nachziehen. **Nur Codelesen**: kein .NET-SDK in dieser Sitzung, kein Build, keine Tests; bei reiner Doku
ohne Code-Änderung entfällt das (§6 Nr. 3/4 „entfällt, nur Doku“).

## 2. Befunde

| ID | Stufe | Befund und Beleg |
|---|---|---|
| PL-1 | P3 | **Dateigrenze reicht für #285 nicht.** Die Spur soll in `docs/arbeitspakete.md` den Status `bilder-s5` korrigieren (Inhalt, #285). „Dateien“ nennt die Datei nicht und schließt „Prozessdateien“ aus; „Zuständigkeit für gemeinsame Dateien (Runde 4)“ erlaubt je Spur nur den **eigenen** Statusabschnitt (`arbeitspakete.md`, vorletzter Listenpunkt). `### Status bilder-s5` gehört der Spur `bilder-s5`. Beleg: `git show 4d9bf1a:docs/arbeitspakete.md \| grep -n "Dateien:\|Zuständigkeit\|Status bilder-s5"`. Fix im Plan: `docs/arbeitspakete.md` (nur Abschnitt `Status bilder-s5`) in „Dateien“ aufnehmen oder #285 der Leitstelle zuweisen. Zeile 314 (`Teil 3 begonnen` vor `Fortsetzung`-Folge) ist im Head unverändert vorhanden (`grep -n "Teil 3 begonnen" docs/arbeitspakete.md` → 314).  |
| PL-2 | P3 | **Abnahme für #278 ist in den Dateigrenzen nicht erfüllbar.** Verlangt ist je Befund „roter Test oder Mutation vor dem Fix“. Es gibt kein Desktop-Testprojekt (`ls tests` → Audio, Core, Formats, UI; `grep -n Desktop BombRedone.slnx` → nur `src/BombRedone.Desktop`); die Review-Datei `2026-12-11-speichern.md` sagt zu SP-R3 selbst „ohne Desktop-Testprojekt nicht ausführbar belegt“. Ein neues Projekt braucht `BombRedone.slnx` (gemeinsam, nur „minimal“ erlaubt, im Plan nicht genannt). Code bestätigt den Verdacht beim Lesen: `DesktopGame.cs` Z. 265 fängt nur `SavedGameException`; `FolderSaveStorage.cs` Z. 29 wirft `FileNotFoundException`, `SaveSession.cs` Z. 40 ebenso. Vorschlag: Plan ergänzen „Test über `Core`/`UI` (Auswahl → Lesefehler als Meldung) oder Begründung, warum keiner möglich ist; `[APPROX]`/Beleg nach AGENTS §2.7“. Fragt das Original nicht eindeutig, gilt §2.10 (Teil blockieren, Frage mit Optionen). |
| PL-3 | P3 | **`AGENTS.md` §4 (#282): Wortlaut enger als der Vorschlag und an einer Stelle zu stark.** (a) „Ein Core-Lauf ohne UI hat keine Pixel außerhalb des Felds“ ist wörtlich falsch: der Puffer ist 320 × 200; die Probe in `2026-12-11-bilder-s5.md` P3-1 (`changed=4001 inField=0`) zeigt, dass die UI 4001 Pixel außerhalb ändert, ohne UI bleiben sie Grundwert. Gemeint ist „keine gezeichneten (BGI-)Pixel“ – so stand es im Vorschlag. (b) Aufzählung unvollständig gegenüber `PlayfieldScreen.cs` Z. 98 und Z. 211 ff. (Wandbeschriftung `WallLabel`, letzter Name werden in den Puffer gezeichnet); der Vorschlag nannte „Wandbeschriftung“. (c) „Fenster stellen beim Schließen … wieder her“ fehlt. Kein Widerspruch zum Code: `PlayfieldScreen` zeichnet in `field.Screen.Pixels` (Z. 79); `PlayfieldRoundScreen.cs` Z. 81 `Restore`, Z. 107 `Overlay`; Hintergrundpuffer bleibt unberührt (Z. 17), Zufall wird nur an Core durchgereicht (`PlayfieldTurnScreen.cs` Z. 101; kein Zufallsaufruf der UI: `grep -n "\.Next(" src/BombRedone.UI/Screens/Playfield*Screen.cs` → nur `TurnOrder.Next`). Vorschlag: (a) auf „keine BGI-Pixel“ ändern, (b)/(c) übernehmen. |
| PL-4 | P3 | **Kleinigkeiten im Plan.** (1) `Fixes #285` schließt auch P3-5 (PR-Text „gemeinsame Dateien“); der ist nach dem Merge von #272 nicht mehr behebbar – im Plan „P3-5 begründet erledigt (PR gemergt)“ festhalten. (2) „Abnahme“ nennt keine Originaldaten-Pflicht (`zusammenarbeit.md` §2: „Testanforderungen (Originaldaten)“); Teil 1 (Probe) und Teil 3 (Computerbilder) brauchen sie: `--schnell` mit `BOMB_REQUIRE_GAMEDATA=1`. (3) #236: beide Wege tragen `[APPROX]` (`2026-11-30-computer-sicht.md` P3-1); „ohne neue `[APPROX]`“ ist deshalb eng, die Ausstiegsklausel „sonst begründet schließen“ deckt es ab – nur zur Kenntnis. |

## 3. Zu den besonders zu prüfenden Punkten

- **Reiner Doku-PR:** `git diff --stat 2a338b5..4d9bf1a` → 6 Dateien (`AGENTS.md`, `CLAUDE.md`, `docs/arbeitspakete.md`,
  `docs/vorlagen/{dosbox-aufnahme,leitstelle-start,review-anfrage}.md`), 39+/6−, kein Pfad außerhalb `*.md`;
  `build.yml` `paths-ignore: ['docs/**', '**/*.md']` → CI startet nicht, „entfällt, nur Doku“ **bestätigt**. `git diff --check` leer.
  PR-Beschreibung „Nur Doku“ stimmt. Base ist aktueller `main` (`git rev-parse origin/main` = Base).
- **Spur `p3-runde-4b` nach `zusammenarbeit.md` §2:** Ziel/Befundnummern ✓ (#236, #277, #278, #283–#285; alle sechs Issues offen,
  Titel und Inhalt passen zu `2026-12-11-speichern.md` SP-R2/SP-R3, `2026-12-11-bilder-s5.md` P3-2…P3-5,
  `2026-11-30-computer-sicht.md` P3-1); Abnahme ✓; Branch/Base ✓ (wie die übrigen Spuren: „von `main` nach Merge“); Teile ✓;
  Modell ✓; Stand ✓ (Statusabschnitt neu, Gesamtstatus 11.12.). Dateigrenzen reichen für #277 (`speichern.py`,
  `tests/…/Save/*Probe*`, `Battle/*Probe*`, `analyse/speichern.md`), #283/#284 (`PlayfieldRoundScreen`-Tests), #236 (Core/Computer,
  `PlayfieldRoundScreen`/`PlayfieldTurnView`) – **nicht** für #285 (PL-1) und nur mit Lücke für #278 (PL-2). Fehlt: Originaldaten-Angabe
  (PL-4). Übernahmefähig nach Nachziehen von PL-1/PL-2; Draft-Sperre und Bearbeiter legt der Lauf an.
- **#282 erledigt:** Ausnahme R4-B3 steht in §4, deckt sich mit Vorschlag und Code (PL-3 nur Wortlaut). Widerspruchsfrei zu
  „Bildschirme verändern keinen Spielzustand“: Grundsatz bleibt, Ausnahme klar begrenzt.
- **#259 erledigt:** alle vier P3 aus `2026-12-10-laufnamen.md` behoben: (1) `CLAUDE.md`: Leerzeile weg, Punkt unter „Umgebung einrichten“
  (`git diff` zeigt Verschiebung); (2) `<name>` definiert (`<spur> – <Art>` nach `anhang.md` F, sonst kurzer Aufgabenname), deckt
  `anhang.md` Z. 94 und `spur-start.md` Z. 73; (3) Hinweis in den drei Kurzaufruf-Vorlagen; (4) `<runde>` = aktuelle Runde, auch für
  Prozess-PRs. Widerspruchsfrei: `grep -rn "Bomb R" AGENTS.md CLAUDE.md docs/prozess docs/vorlagen` → nur diese Formen, Beispiel
  `Bomb R4 DOSBox Sitzung 5` fällt unter „sonst“. Hinweis steht außerhalb des kopierten Kurzaufruf-Blocks; das genügt, weil der Ablauf
  verlinkt ist.

## 4. Ausgeführte Prüfungen und Annahmen

Befehle: `git rev-parse HEAD`, `git status --porcelain`, `git diff --stat/--check 2a338b5..4d9bf1a`, `gh api …/issues/<nr>` für
#236, #259, #277, #278, #282–#285, `grep` in `src/BombRedone.UI`, `src/BombRedone.Desktop`, `src/BombRedone.Core/Save`, `ls tests`.
`tools/pruefen.sh` **nicht ausgeführt** (Doku; kein SDK; Netz für NuGet gesperrt). Keine `[APPROX]` berührt. Annahme: Inhalt der
vier genannten Review-Dateien gilt wie dort ausgewiesen; Originalbelege (`BOMB.EXE`/`BOMB.OVR`) nicht neu geprüft.
