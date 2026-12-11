# Nachprüfung: Plan Runde 4 – Spur `p3-runde-4b` (PR #286)

Nachprüfung des Reviews `docs/reviews/2026-12-11-plan-p3-runde-4b.md`. Geprüft: Base `2a338b5e74efe4b0eb358341c555891ec8d9d8ff`, Head
`152fcca05b0450aa5eb33eaf2cc722aae172fd58` (`git rev-parse pr286` = Head; PR-API: Head/Base wie genannt), Delta
`4d9bf1a5da8ac95d5c11775d1af43ecd6086fdd6..152fcca` (1 Commit). Reviewer: Claude Sonnet 5.5, unbeaufsichtigt, neue Sitzung ohne
Implementierungskontext.

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Reiner Doku-PR, PL-1 bis PL-3 und PL-4 (1)/(2) behoben, kein neuer Befund über P3. **Nur Codelesen**:
kein .NET-SDK in dieser Sitzung, kein Build, keine Tests; bei reiner Doku entfällt das (`zusammenarbeit.md` §6 Nr. 3/4 „entfällt, nur Doku“).

## 2. Befunde

| ID | Stand | Beleg |
|---|---|---|
| PL-1 | **behoben** | `git show pr286:docs/arbeitspakete.md`: „Dateien“ der Spur (Z. 281–283) nennt jetzt „in `docs/arbeitspakete.md` nur die Abschnitte ‚Status p3-runde-4b‘ und (für #285) ‚Status bilder-s5‘“; Inhalt #285 (Z. 275) nennt den Abschnitt und die Reihenfolge „Teil 3 begonnen“ (im Abschnitt Z. 326 ff., Zeile 341 vorhanden). Passt zu „Zuständigkeit für gemeinsame Dateien“ (Z. 292) als ausdrückliche Ausnahme. |
| PL-2 | **behoben** | Plan (Z. 277–279): „ohne Desktop-Testprojekt Test über `Core`/`UI` – Auswahl → Lesefehler als Meldung – oder Begründung im PR …; lässt das Original den Weg offen, `AGENTS.md` §2.10“; Abnahme: „#278 ggf. begründet“. Gegenprobe der Voraussetzungen: `ls tests` → Audio, Core, Formats, UI (kein Desktop); `grep -n Desktop BombRedone.slnx` → nur `src/…Desktop`; `DesktopGame.cs` Z. 265 `catch (SavedGameException`; `FolderSaveStorage.cs` Z. 29 und `SaveSession.cs` Z. 40 werfen `FileNotFoundException` – Befund unverändert, Plan trägt ihn jetzt. `BombRedone.slnx` bleibt unberührt, nicht nötig. |
| PL-3 | **behoben** | `AGENTS.md` §4 neu: „BGI-Ausgaben (Kopfzeile, Waffenleiste, Wandbeschriftung, Fenster, Sichtlinien, Abfragen)“, „Fenster stellen beim Schließen … den gesicherten Bildschirm wieder her“, „außerhalb des Felds keine BGI-Pixel“ – (a), (b), (c) übernommen. Gegen Code: `PlayfieldScreen.cs` Z. 79 `new Surface(field.Screen.Pixels)`, Z. 194/211 ff. `WallLabel`; `PlayfieldRoundScreen.cs` Z. 81 `Restore`, Z. 107 `Overlay`; `PlayfieldTurnView.cs` Z. 11 „Windows save the screen and restore it when they close“; `PlayfieldMassKillQuery.cs` Z. 8 „copies the saved screen back“; `grep -n "\.Next(" src/BombRedone.UI/Screens/Playfield*Screen.cs` → nur `TurnOrder.Next` (kein Zufall in der UI). Wortlaut widerspricht dem Code nicht. |
| PL-4 (1) | **behoben** | Plan Z. 276: P3-5 „nach dem Merge nicht mehr behebbar und gilt als begründet erledigt“. |
| PL-4 (2) | **behoben** | Abnahme Z. 285: „`tools/pruefen.sh --schnell` mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`)“. |
| PL-4 (3) | **offen, nur zur Kenntnis** | Beide Wege in #236 tragen `[APPROX]`; Ausstiegsklausel „sonst begründet schließen“ deckt es ab. Unverändert, wie erwartet. |
| PL-5 | P3 nit (neu, optional) | Die Aufzählung in `AGENTS.md` §4 nennt den letzten Namen nicht (`PlayfieldScreen.cs` Z. 98 „wall label and the last name“, Teil von `AfterSetup`). Wortlaut „BGI-Ausgaben (…)“ ist erkennbar nicht abschließend; kein Merge-Hindernis. |

## 3. Zu den besonders zu prüfenden Punkten

- **Reiner Doku-PR:** `git diff --stat 2a338b5..152fcca` → 6 Dateien (`AGENTS.md`, `CLAUDE.md`, `docs/arbeitspakete.md`,
  `docs/vorlagen/{dosbox-aufnahme,leitstelle-start,review-anfrage}.md`), 44+/6−; `git diff --name-only … | grep -vc '\.md$'` → 0.
  `build.yml` `paths-ignore: ['docs/**', '**/*.md']` (Push und PR) → CI startet nicht, „entfällt, nur Doku“ **bestätigt**.
  `git diff --check` leer. Delta `4d9bf1a..152fcca`: nur `AGENTS.md` (+4/−3) und `docs/arbeitspakete.md` (+9/−5). Base = `git merge-base`
  mit `origin/main` = `2a338b5`, also aktuell.
- **Neuer Wortlaut `AGENTS.md` §4** gegen `PlayfieldScreen`/`PlayfieldRoundScreen`: siehe PL-3, deckungsgleich; Grundsatz „Bildschirme verändern
  keinen Spielzustand durch bloßes Zeichnen (`Draw` liest nur)“ bleibt, Ausnahme R4-B3 ist auf Bildschirmspeicher und Wiederherstellen
  begrenzt.

## 4. Ausgeführte Prüfungen und Annahmen

Befehle: `git fetch`, `git rev-parse pr286 origin/main`, `git merge-base`, `git diff --stat/--check/--name-only`, `git show pr286:docs/arbeitspakete.md | grep`,
`ls tests`, `grep` in `src/BombRedone.UI`, `src/BombRedone.Desktop`, `src/BombRedone.Core/Save`, `gh api repos/kaaasi/bomb-redone/pulls/286`.
`tools/pruefen.sh` **nicht ausgeführt** (Doku; kein SDK; Netz für NuGet gesperrt). Keine `[APPROX]` berührt. Annahme: Aussagen aus den
verlinkten Review-Dateien wie im Erstreview; Originalbelege (`BOMB.EXE`/`BOMB.OVR`) nicht neu geprüft.
