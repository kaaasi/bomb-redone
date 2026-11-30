# Review: PR #240 – Plan Runde 4, Spur `p3-runde-4a`

- **PR:** #240 · **Base:** `c77edf2aed47a54c895236a9c42c3e281be1cb66` · **Head:** `ba0d6d7b0f66d8cda9c763a824c2114814db0ec7`
- **Prüfstand:** Checkout genau auf dem Head (`git rev-parse HEAD` gleich Head-SHA, `git status --porcelain` leer; Base ist Vorfahre des
  Heads, `origin/main` unverändert auf der Base). Nur Doku, kein SDK, kein `tools/pruefen.sh`. Reviewer: frische Sitzung (Claude,
  geplanter Lauf), keine Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja** (für diesen Head)

Reiner Doku-PR, keine P0–P2. Die Spur `p3-runde-4a` ist nach `zusammenarbeit.md` §2 übernahmefähig, die Befunde stimmen mit den Issues
und Review-Dateien überein, #210 und #214 sind erledigt. Ein P3-Hinweis zu `AGENTS.md` §2.8 (unten), kein Blocker.

## 2. Befunde

**P3-1 Hinweis – `AGENTS.md` §2.8 nennt Nachprüfungen und Reviews nicht freigegebener Spuren nicht.**
[`AGENTS.md` Z. 38–41](https://github.com/kaaasi/bomb-redone/blob/ba0d6d7b0f66d8cda9c763a824c2114814db0ec7/AGENTS.md#L38-L41): „Reviews,
Fortsetzungen und Fixläufe **freigegebener Spuren** legt sie ohne neues Go an“. `zusammenarbeit.md` §1 nennt zusätzlich
**Nachprüfungen**, `anhang.md` F legt Reviews und Nachprüfungen ohne Spurbezug frei („alle geplanten Aufgaben, die eine Runde braucht“).
Reviews von Plan- und Prozess-PRs (wie dieses hier) sind keine „Reviews freigegebener Spuren“; der Satz „startet nichts ohne Go“
davor lässt sie dem Wortlaut nach offen. Kein Widerspruch, der zu falschem Handeln zwingt (`anhang.md` F stellt es klar, Bestand
widerspricht §2.8 nicht), nur nicht deckungsgleich. Beleg: `grep -n "Nachprüfung" AGENTS.md` leer, `grep -n "Nachprüfung"
docs/prozess/zusammenarbeit.md` Treffer in §1. Vorschlag: „Reviews, Nachprüfungen, Fortsetzungen und Fixläufe“ und „(Spuren: nur nach Go)“.
Kein Issue nötig, bei der nächsten Prozessänderung mitnehmen.

## 3. Geprüftes

**Umfang.** `git diff --stat c77edf2 ba0d6d7`: `AGENTS.md`, `docs/arbeitspakete.md`, `docs/archiv/runde-3.md`, 31 Einfügungen, 1 Löschung;
nur Markdown. `check-runs` am Head: 0 (`build.yml` hat `paths-ignore: ['docs/**', '**/*.md']`) – CI entfällt wie erwartet.
`python3 -I .github/scripts/originalschutz_pruefen.py`: „Keine Originaldateien eingecheckt.“ Kein Code, keine Tests, keine
`[APPROX]`/`[ORIGINAL]`-Änderung.

**Spur übernahmefähig (`zusammenarbeit.md` §2).** Ziel und Befundnummern, Abnahme (roter Test bzw. Mutation vor dem Fix,
Probe-Daten bytegleich), Branch/Base („von `main` nach Merge dieses Plans“, wie bei `computer-wurf`/`-sicht`; der Base-SHA entsteht beim Start),
Dateigrenzen, Teile, Modell, Status („geplant“) stehen. Abhängigkeiten: keine. Originaldaten: Probe-Läufe laufen mit
`BOMB_REQUIRE_GAMEDATA=1` nach `AGENTS.md` §5 (nicht eigens genannt, Standard).

**Befunde gegen Issues und Reviews.** Alle zwölf offenen `befund`-Issues (`gh api …/issues?state=open&labels=befund`) sind erfasst:
#182, #203, #229, #232–#234, #236–#239 in der Spur, #210 und #214 bei der Leitstelle; keine offenen Befund-Issues fehlen. Zuordnung
zu den Review-Dateien stimmt: #182 ↔ `2026-11-16-p3-runde-3.md` P3-1; #203 ↔ `2026-11-29-p3-runde-3b.md` P3-1 (`RowSplitMatcher`
liegt in `tests/BombRedone.UI.Tests/Screens/PlayfieldShotWallSessionTests.cs`, also eigene Testdatei); #229 ↔ `2026-11-30-r4-d7.md` P3-2
(`runde.md` §6.5 existiert, Z. 443); #232–#234 ↔ `2026-11-30-computer-wurf.md` P3-1…3; #236–#239 ↔ `2026-11-30-computer-sicht.md` P3-1…4.
Inhaltsangaben (Mutationen M9/M12/M20, `0129:28CF` bei #237, Wand 4 bei #238, `PlanWithHelper` bei #239) stimmen mit den Reviews überein;
#236 enthält die Rückfalloption „nur dokumentieren, Issue offen“ gemäß dem Review-Vorschlag („für eine spätere Runde“). Genannte Dateien
existieren: `GraphText.cs`, `PlayfieldTurnView.cs`, `Twanger.cs`, `ComputerContext.cs`, `Intelligence.cs`, `computer_wurf.py`,
`computer_sicht.py`. Dateigrenzen („von den Befunden genannten Dateien … keine Prozessdateien“) decken alle zwölf Befunde; `TurnSession.cs`
(#233) und `PlayfieldRoundScreen.cs`/`ISightLines` (#236) werden von den Reviews genannt. Teile 1–3 verteilen alle zehn Befunde je einmal.

**#214 – `AGENTS.md` §2.8.** Neuer Wortlaut deckt sich mit `zusammenarbeit.md` §1 („Fortsetzungen, Fixläufe und Nachprüfungen einer
freigegebenen Spur brauchen kein neues Go“) und `anhang.md` F (Go für Spuren bleibt unberührt). Kein Widerspruch; Rest siehe P3-1.
Der Zeilenumbruch mitten im Satz („… (Nutzer 30.11.2026,“ / „`docs/prozess/anhang.md` F)“) ist unschön, aber folgenlos.

**#210 – `docs/archiv/runde-3.md`.** Eingefügter Absatz nennt die Daten der alten Base-Überschrift („R3-D1/D2 15.11., Go Welle 1 15.11.,
Welle 1 gemergt 16.11., Folgespuren geplant 29.11., R3-D3/D4 29.11.“) wörtlich wie in
`2026-11-30-rundenende-runde-3.md` P3-1 und kennzeichnet die nachträgliche Statuszeile (P3-2) unter `p3-runde-3b`; Gegenprobe: Z. 9–11
und 34/48 des Archivs tragen dieselben Daten. Titelzeile unverändert. Beide P3 erledigt.

**#102.** Geschlossen (30.11.2026, `completed`) mit Kommentar der Leitstelle; die Spur nennt es korrekt als erledigt.

**Statuszeilen.** `arbeitspakete.md`: Eintrag „`computer-wurf` (#225) und `computer-sicht` (#226) gemergt; … P3-Lauf vorgezogen“ passt zu
`git log` (Merges #225/#226/#235 auf `main`); Abschnitt „Status p3-runde-4a“ steht vor „Status computer-wurf“ wie die übrigen.

## 4. Annahmen und `[APPROX]`

- Keine `[APPROX]` berührt. Die Nutzerfreigabe „P3 jetzt schon“ (30.11.2026) steht nur im PR-Text und in den Statuszeilen; im Repo nicht
  anderweitig belegbar (Annahme, wie in früheren Plan-Reviews).
- Kein SDK/Build nötig und keiner ausgeführt; Aussage gilt nur für den Doku-Inhalt am genannten Head.
