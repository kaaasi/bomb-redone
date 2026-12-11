# Review Rundenende 4 – PR #292 (`prozess/rundenende-4`)

Sitzung: „Bomb R4 Rundenende – Review“ (frische Sitzung, kein Implementierungskontext). Geprüft: Head `1f896a876e35ceeb3191db796fb85ddb2463d66e`
(`git rev-parse HEAD` gleich, `git status --porcelain` leer), Base `23c4fbe`, Merge-Base mit `main` `23c4fbe`; `main` steht inzwischen auf
`ddeb58c` (nach #289/#290). Nur Doku (4 Dateien); kein .NET-SDK in dieser Sitzung, `tools/pruefen.sh` nicht ausgeführt – bei reinem
Doku-Diff ohne Codeänderung ohne Aussagekraft (Prüfumfang unten).

## 1. Merge-Empfehlung

**Nein** für genau diesen Head. #292 ist nicht mergebar und das Archiv ist gegen den heutigen `main` unvollständig (A-1). Der Rest ist
gut; nach Rebase und Nachtrag der #289-Zeilen (A-1) sowie Klärung von A-2/A-3 wäre eine Nachprüfung des Deltas genug.

## 2. Befunde

| ID | Stufe | Befund |
|---|---|---|
| A-1 | **P1** | **Konflikt mit `main`; Archiv ohne die Änderungen aus #289.** `gh api repos/kaaasi/bomb-redone/pulls/292 --jq .mergeable_state` → `dirty`; `git merge-tree --write-tree origin/main 1f896a8` → `CONFLICT (content): Merge conflict in docs/arbeitspakete.md`. #289 hat nach der Base den alten Runde-4-Abschnitt geändert (`git diff 23c4fbe origin/main -- docs/arbeitspakete.md`): (a) vier Statuszeilen unter „Status p3-runde-4b“ (Teil 1 begonnen, #277/#278/SP15, Teil 2/#236, Fortsetzung 1 R4-B4), (b) Commit-Hash des roten Mass-Kill-Tests `2caa710` → `3cb2c3a` (#285) und die umgestellte Reihenfolge der „Teil 3 begonnen“-Zeile im Status `bilder-s5`. Das Archiv hat noch den Stand der Base: `grep -n '2caa710\|3cb2c3a' docs/archiv/runde-4.md` → Z. 346 `2caa710`; der Abschnitt `p3-runde-4b` endet bei „geplant (P3-Lauf zum Rundenende)“. Wird der Konflikt „zugunsten von #292“ gelöst, gehen die #289-Zeilen verloren; das Archiv ist dann nicht „vollständig“ (Prüfpunkt 1) und nennt den falschen Hash. Fix: `git rebase origin/main`, den Archivtext erneut aus `main` ableiten (Prüfung unten, Punkt 1 wiederholen). |
| A-2 | **P2** | **Entwurf Runde 5 trägt #291 nicht, obwohl das Archiv es dorthin übernimmt.** `docs/archiv/runde-4.md` Z. 15: „In Runde 5 übernommen: #291 (P3)“; `grep -n '291' docs/arbeitspakete.md` → keine Treffer. #291 ist offen (`gh api repos/kaaasi/bomb-redone/issues/291` → `open`, Label `befund,P3`). Ebenso fehlt im Entwurf, wie mit den offenen Issues „DOSBox-Aufnahme … abgelegt“ (#89, #120, #121, #184, #250, #252, #260) und dem offenen PR #183 (`prozess/abdeckung-grafik`) verfahren wird (`gh api 'repos/kaaasi/bomb-redone/issues?state=open'`). #183 ist kein Runde-4-Thema, aber ungeklärt; die Aufnahme-Issues sind vermutlich abgearbeitet und nur nicht geschlossen (Verdacht, P3). Fix: #291 als Paket/P3-Spur in den Entwurf, übrige Punkte mit einem Satz („schließen“ / „bleibt“). |
| A-3 | **P2** | **R5-D2: Machbarkeitsannahmen nicht belegt.** (a) Option A/„Probe kann jede Folge von `Sound(Hz)`, `NoSound`, `Delay(ms)` mitschreiben“: in `tools/reverse-engineering/` kommt `Crt.Sound`/`NoSound` nur als Namenstabelle und statische Prüfung vor (`bombre.py` Z. 72–73, 417–419, 501–506); `computer.py`/`zug.py` schalten nur `opt.Sound` (`DS:E8B3`) und lassen `Delay(10)` laufen (`grep -n -i 'sound' tools/reverse-engineering/*.py`). Dass eine Probe Frequenz und Dauer je Ereignis ausgibt, ist Annahme, kein Befund; sie gehört als „zu prüfen in Teil 1“ in den Text. (b) Option B (WAV aus DOSBox): `docs/vorlagen/dosbox-aufnahme.md` Schritt 3 kennt nur Bild (Strg+F5) und Video (Strg+Alt+F5); Schritt 4: „Ton … kann der Agent nicht wahrnehmen“. Weder Audioaufnahme noch ein Prüfverfahren für Frequenzen sind vorgesehen; „Frequenzen und Längen zusätzlich am Klang belegt“ stimmt nur nach Änderung der Vorlage und mit einem Auswerter. Beide Punkte als Nachteil/Voraussetzung ergänzen; die Empfehlung A bleibt richtig. |
| A-4 | **P3** | **R5-D3: Option A nennt die Ursache der Lücken nicht.** `s5_60`: unbekannte Reste von Schild/Repulser aus Runde 1 (`docs/analyse/bildvergleich-s5.md` §2, „Schild 601..808“); Blitz: Vorgeschichte mit mehr als 20 nicht aufgenommenen Schüssen, 11 Videos nicht abgelegt (§6, Z. 193–194). Eine neue Aufnahme hilft nur mit bekanntem Ausgangsbestand und vollständig abgelegter Vorgeschichte. Das gehört in Option A (Vorteil/Voraussetzung), sonst setzt Sitzung 7 dieselbe Lücke fort. Außerdem steht der Blitz im Entwurf ohne Begründung („nicht nachstellbar“). |
| A-5 | **P3** | **R5-D1 Problemtext widersprüchlich:** „fehlt dem Original nur noch der Ton“, im selben Satz folgen die Restlücken. Besser: „fehlen Ton und die Restlücken …“. |
| A-6 | **P3** | **R4-B4 (`docs/entscheidungen.md` Z. 73) missverständlich.** „erscheint wie beim falschen Dateikopf „Save File is not valid!“, danach zurück ins Hauptmenü“ liest sich, als gelte das Hauptmenü auch für den falschen Kopf. Im Code endet das Programm bei falschem Kopf (`DesktopGame.Load`, `catch (SavedGameException)` → `return null`, `origin/main` Z. 267–271), nur `SaveReadException` führt ins Menü (Z. 272–276). Die Meldung geht an die Konsole, nicht auf den Schirm (Z. 255). Vorschlag: „Meldung wie beim falschen Kopf (Konsole); anders als dort kein Programmende, sondern zurück ins Hauptmenü“. Sachlich stimmt der Eintrag sonst mit #278/#289 überein (siehe unten). Die Optionen A/C stehen nirgends; die Zeile nennt nur die gewählte (wie R4-B1–B3, daher nur Hinweis). |
| A-7 | **P3** | **Ergebnistabelle Archiv, Zeile „Speichern/Laden“:** „`tws-abgleich` #264; Welle 3 … gemergt 11.12.2026“ – #264 wurde am 10.12.2026 gemergt (`gh api …/issues/264 --jq .pull_request.merged_at` → `2026-12-10T23:31:40Z`). Kosmetik. |

## 3. Zu den besonders zu prüfenden Punkten

1. **Archiv** – bis auf A-1 in Ordnung. `diff` des alten Abschnitts (`git show 23c4fbe:docs/arbeitspakete.md`, ab Z. 12) gegen den Archivkörper
   (ab „## Plan und Status“): geändert sind nur 9 Zeilen mit relativen Links (`archiv/runde-3.md` → `runde-3.md`, `analyse/…`,
   `formate/…` → `../…`) und eine neu eingefügte Statuszeile (Z. 300 „`p3-runde-4b` gemergt (#289, Review #290) …“); sonst Zeichen für Zeichen
   gleich. Links: Skript über beide Dateien → `docs/archiv/runde-4.md` 11 Links, `docs/arbeitspakete.md` 7 Links, **keiner defekt**.
   Ergebnistabelle gegen `gh api`: #215, #217, #220, #225, #226, #243, #264, #272, #273, #289, #290 existieren und sind gemergt (30.11.–11.12.2026,
   Daten stimmen bis auf A-7); `bomb-referenz` #16–#22 alle gemergt (#19 = Schrift 8×16, #20 = Gegenprobe, #21/#22 README). Spur-Zuordnung
   (`p3-runde-4a` #243, `p3-runde-4b` #289) stimmt.
2. **R4-B4** – stimmt mit #278/#289 überein: `SaveReadException` (`src/BombRedone.Core/Save/SaveReadException.cs`, `[APPROX]` mit Verweis auf
   R4-B4 und SP15), Meldung „Save File is not valid!“, Rückkehr ins Hauptmenü (`DesktopGame.cs` Z. 272–276), SP15 in
   `docs/analyse/speichern.md` Z. 91 (`O3:3FE4`, `Reset` unter `{$I-}`, `BOMB.OVR 0x0CABB`) und `vanish` (Z. 160–165). Befund nur A-6.
3. **`AGENTS.md` §4** – „letzter Name“ ergänzt (Diff: eine Zeile). Beleg PL-5 in `docs/reviews/2026-12-11-plan-p3-runde-4b-nachpruefung.md`
   Z. 23 und `PlayfieldScreen.cs` Z. 98 („wall label and the last name“) vorhanden. Kein Befund; Zeile bleibt unter dem Umbruchmaß der Datei
   unverändert gebrochen (keine Folgeänderung nötig).
4. **Entwurf Runde 5** – Optionen mit Vor-/Nachteilen und Empfehlung je Entscheidung vorhanden (`AGENTS.md` §2.9: 3–5 Optionen, erfüllt: D1 4,
   D2 3, D3 3). Fakten belegt: 105 Aufrufe `Crt.Sound`, „fast alle in O4–O7“, PIT-Kanal 2 (`docs/analyse/re-grundlagen.md` §5 Z. 118–119);
   E5 „eigene Synthese aus belegten Tonfolgen“ (`docs/entscheidungen.md` Z. 14); `s5_60` (`bildvergleich-s5.md` §2, §7); Zielwahl per Maus und
   Todesexplosionen „offen“ (#260, Text des Issues). Lücken: A-2, A-3, A-4, A-5. Aus den Statusabschnitten des Archivs ist sonst nichts offen
   geblieben (Kopfzeilenpixel `s5_80` durch R4-B3 erledigt, Mass-Kill-Tasten in Fortsetzung 3, #236 begründet geschlossen, #277/#278/#283–#285
   geschlossen; `gh api` je Nummer).

## 4. Ausgeführte Prüfungen und Annahmen

- `git rev-parse HEAD`, `git status --porcelain`, `git diff --stat origin/main...HEAD` (4 Dateien: `AGENTS.md`, `docs/arbeitspakete.md`,
  `docs/archiv/runde-4.md`, `docs/entscheidungen.md`), `git diff --check` leer, `git merge-tree --write-tree` (Konflikt), `diff` Archiv gegen
  Base-Abschnitt, Link-Skript, `gh api` für PR-/Issue-Nummern und `mergeable_state`, `git grep` auf `origin/main` für R4-B4.
- Nicht ausgeführt: `tools/pruefen.sh` (kein SDK, Netz für Pakete gesperrt; reiner Doku-PR, keine Codeänderung, daher kein Testnachweis nach
  `zusammenarbeit.md` §6 Nr. 4 – Empfehlung **nur Codelesen/Doku-Diff**). Für #292 liefen keine CI-Check-Runs (`…/check-runs` leer) – bei reiner
  Doku erwartbar, aber nach dem Rebase prüfen. Originaldaten nicht berührt.
- Akzeptierte `[APPROX]`: nur das bereits gemergte R4-B4/`SaveReadException` (Review #290). Dieser PR führt keine neuen ein.
- Annahmen: Dass die „DOSBox-Aufnahme … abgelegt“-Issues erledigt sind und die Nutzerentscheidung zu R4-B4 vom 11.12.2026 so gefallen ist
  (PR-Text „Nutzer 11.12.2026“, im Repo nur über #289/#290 belegt), ist nicht selbst geprüft.
